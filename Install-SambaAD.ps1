#!/usr/bin/env pwsh
#Requires -Version 7.4

<#
.SYNOPSIS
Installs Harden Box for Samba AD, the SambaAD PowerShell module, on Windows or
Linux, as one standalone folder, and removes it again with -Uninstall.

.DESCRIPTION
Assembles the standalone module, the SambaAD folder holding the cmdlets and
their Python backend, and puts it in a PowerShell module path:

  AllUsers     /usr/local/share/powershell/Modules       on Linux and macOS
               $env:ProgramFiles\PowerShell\Modules      on Windows
  CurrentUser  the user's own PowerShell module directory

Every pwsh searches those, so Import-Module SambaAD then works with no path.
-Destination names another parent directory instead, which is also how the
standalone folder is staged for deployment by hand:

  pwsh ./Install-SambaAD.ps1 -Destination ./dist

The installation contacts no server. It needs no domain controller, no ADWS
service and no Kerberos ticket: those matter only when a cmdlet runs. A missing
Python interpreter or python-ldap is reported as a warning, not a failure.

The module is assembled beside its final place, imported there in a fresh pwsh,
and only then given the module's name: an installation that fails leaves the
previous one as it was.

Run it from a checkout, or name with -Source a SambaAD folder staged earlier.

.PARAMETER Scope
AllUsers, the default, installs for every user of the machine and needs an
administrator. CurrentUser installs for the calling user only.

.PARAMETER Destination
The directory that will hold the SambaAD folder, instead of the module path of
-Scope. It is created when missing.

.PARAMETER Source
A standalone SambaAD folder staged earlier with -Destination, to install
instead of the checkout this script sits in.

.PARAMETER Uninstall
Removes the SambaAD folder this script installed, and the module directories
that removal leaves empty.

.EXAMPLE
sudo pwsh ./Install-SambaAD.ps1

.EXAMPLE
pwsh ./Install-SambaAD.ps1 -Scope CurrentUser

.EXAMPLE
sudo pwsh ./Install-SambaAD.ps1 -Uninstall
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter()]
    [ValidateSet('AllUsers', 'CurrentUser')]
    [string]$Scope = 'AllUsers',

    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [string]$Destination,

    [Parameter()]
    [ValidateNotNullOrEmpty()]
    [string]$Source,

    [Parameter()]
    [switch]$Uninstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
# The child pwsh is judged by its exit code here, whatever the caller prefers.
$PSNativeCommandUseErrorActionPreference = $false

$ModuleName = 'SambaAD'
$ModuleFiles = 'SambaAD.psd1', 'SambaAD.psm1', 'SambaAD.Format.ps1xml'
$PackageModule = '/usr/share/samba-powershell/Modules/SambaAD'

# The parent directory PowerShell searches for modules in the given scope.
function Get-ModuleParent {
    param([string]$Scope)

    if ($Scope -eq 'AllUsers') {
        if ($IsWindows) {
            return Join-Path (Join-Path $env:ProgramFiles 'PowerShell') 'Modules'
        }
        return '/usr/local/share/powershell/Modules'
    }
    if ($IsWindows) {
        $documents = [System.Environment]::GetFolderPath('MyDocuments')
        if (-not $documents) {
            throw ('This account has no Documents folder, so PowerShell has no per-user ' +
                'module directory for it; use -Scope AllUsers or -Destination.')
        }
        return Join-Path (Join-Path $documents 'PowerShell') 'Modules'
    }
    $data = if ($env:XDG_DATA_HOME) { $env:XDG_DATA_HOME } else { Join-Path $HOME '.local/share' }
    return Join-Path $data 'powershell/Modules'
}

# Refuses a path holding '*' or '?'. PowerShell's file system cmdlets can read
# such a name as a pattern even where it is given as a literal path, and would
# then copy from, or delete, a sibling directory the pattern matches.
function Assert-PlainPath {
    param([string]$Path, [string]$What)

    if (($Path -replace '^\\\\\?\\', '') -match '[*?]') {
        throw ("$What '$Path' holds '*' or '?', which PowerShell may read as a pattern; " +
            'use a path without them.')
    }
}

# Whether one path is another or lies under it.
function Test-Inside {
    param([string]$Path, [string]$Root)

    $comparison = if ($IsWindows) {
        [System.StringComparison]::OrdinalIgnoreCase
    } else {
        [System.StringComparison]::Ordinal
    }
    $base = $Root.TrimEnd('/', '\')
    return $Path.TrimEnd('/', '\').Equals($base, $comparison) -or
        $Path.StartsWith($base + [System.IO.Path]::DirectorySeparatorChar, $comparison)
}

# The message of a failure without the wrapping PowerShell adds around a .NET
# call, so it names the path the system refused and nothing else.
function Get-Reason {
    param([System.Management.Automation.ErrorRecord]$Failure)

    $reason = $Failure.Exception
    while ($reason -is [System.Management.Automation.MethodInvocationException] -and
            $reason.InnerException) {
        $reason = $reason.InnerException
    }
    return $reason.Message
}

# Whether the folder is a standalone SambaAD module: the three module files and
# the backend with its launcher.
function Test-StandaloneModule {
    param([string]$Path)

    foreach ($file in $ModuleFiles + 'backend/samba_ad_backend.py' +
            'backend/samba_powershell/cli.py') {
        if (-not (Test-Path -LiteralPath (Join-Path $Path $file) -PathType Leaf)) {
            return $false
        }
    }
    return $true
}

# Names what the module is assembled from, a staged folder or the checkout this
# script sits in, once it is known to be all there: nothing is created for a
# source that cannot be installed.
function Get-ModuleSource {
    param([string]$Source)

    if ($Source) {
        $staged = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Source)
        Assert-PlainPath -Path $staged -What '-Source'
        if (-not (Test-StandaloneModule -Path $staged)) {
            throw "'$Source' is not a standalone SambaAD module folder."
        }
        return @{ Staged = $staged }
    }
    Assert-PlainPath -Path $PSScriptRoot -What 'The checkout'
    $from = @{
        Module = Join-Path $PSScriptRoot 'powershell/SambaAD'
        Backend = Join-Path $PSScriptRoot 'src/samba_powershell'
        Launcher = Join-Path $PSScriptRoot 'tools/gallery/samba_ad_backend.py'
    }
    foreach ($needed in $from.Values) {
        if (-not (Test-Path -LiteralPath $needed)) {
            throw "Run Install-SambaAD.ps1 from a checkout, or give -Source: '$needed' is missing."
        }
    }
    return $from
}

# Copies one directory tree without the byte-compiled Python a test run leaves.
function Copy-Tree {
    param([string]$From, [string]$To)

    $null = [System.IO.Directory]::CreateDirectory($To)
    foreach ($item in Get-ChildItem -LiteralPath $From -Force) {
        if ($item.PSIsContainer) {
            if ($item.Name -ne '__pycache__') {
                Copy-Tree -From $item.FullName -To (Join-Path $To $item.Name)
            }
        } elseif ($item.Extension -notin '.pyc', '.pyo') {
            Copy-Item -LiteralPath $item.FullName -Destination (Join-Path $To $item.Name)
        }
    }
}

# Writes the standalone module into the given folder, from what Get-ModuleSource
# named.
function New-StandaloneModule {
    param([string]$Target, [hashtable]$From)

    if ($From.ContainsKey('Staged')) {
        Copy-Tree -From $From.Staged -To $Target
        return
    }
    $null = [System.IO.Directory]::CreateDirectory((Join-Path $Target 'backend'))
    foreach ($file in $ModuleFiles) {
        Copy-Item -LiteralPath (Join-Path $From.Module $file) -Destination (Join-Path $Target $file)
    }
    $license = Join-Path $PSScriptRoot 'LICENSE'
    if (Test-Path -LiteralPath $license) {
        Copy-Item -LiteralPath $license -Destination (Join-Path $Target 'LICENSE')
    }
    Copy-Item -LiteralPath $From.Launcher -Destination (Join-Path $Target 'backend/samba_ad_backend.py')
    Copy-Tree -From $From.Backend -To (Join-Path $Target 'backend/samba_powershell')
}

# Makes the module folder readable by every user whatever the umask was:
# directories 0755 and files 0644. Windows inherits the parent's access rules.
function Set-WorldReadable {
    param([string]$Path)

    if ($IsWindows) {
        return
    }
    $directory = [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute, GroupRead, GroupExecute, OtherRead, OtherExecute'
    $file = [System.IO.UnixFileMode]'UserRead, UserWrite, GroupRead, OtherRead'
    [System.IO.File]::SetUnixFileMode($Path, $directory)
    foreach ($item in Get-ChildItem -LiteralPath $Path -Recurse -Force) {
        $mode = if ($item.PSIsContainer) { $directory } else { $file }
        [System.IO.File]::SetUnixFileMode($item.FullName, $mode)
    }
}

# Creates a directory and the ones leading to it that are missing, and records
# each in the list given, so a run that fails can take them away again. For
# every user they are 0755 whatever the umask, so the module is not behind a
# directory only root can enter; for one user the umask decides. Existing ones
# are left alone.
function New-ParentDirectory {
    param([string]$Path, [bool]$Shared, [System.Collections.Generic.List[string]]$Made)

    $missing = [System.Collections.Generic.Stack[string]]::new()
    $current = $Path
    while ($current -and -not [System.IO.Directory]::Exists($current)) {
        $missing.Push($current)
        $current = [System.IO.Path]::GetDirectoryName($current)
    }
    foreach ($directory in $missing) {
        $null = [System.IO.Directory]::CreateDirectory($directory)
        $Made.Add($directory)
        if ($Shared -and -not $IsWindows) {
            [System.IO.File]::SetUnixFileMode($directory,
                [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute, GroupRead, GroupExecute, OtherRead, OtherExecute')
        }
    }
}

# Refuses a target this script must not replace or remove: a link, which on
# Debian is the package's, a module another tool installed, or a folder that
# holds something else. A standalone folder, complete or not, is this script's.
function Assert-Replaceable {
    param([string]$Target)

    $item = Get-Item -LiteralPath $Target -Force -ErrorAction Ignore
    if (-not $item) {
        return
    }
    if ($item.LinkType) {
        throw ("'$Target' is a link to '$($item.LinkTarget)'. If the samba-powershell " +
            'package made it, manage the module with apt; otherwise remove the link first.')
    }
    if (Test-Path -LiteralPath (Join-Path $Target 'SambaAD.psd1') -PathType Leaf) {
        if (Test-Path -LiteralPath (Join-Path $Target 'backend') -PathType Container) {
            return
        }
        throw ("'$Target' holds a SambaAD module without its backend, as install.sh leaves " +
            "it. Remove that installation first, with 'sh install.sh --uninstall'.")
    }
    $versions = if ($item.PSIsContainer) { Get-ChildItem -LiteralPath $Target -Directory -Force }
    foreach ($version in $versions) {
        if (Test-Path -LiteralPath (Join-Path $version.FullName 'SambaAD.psd1') -PathType Leaf) {
            throw ("'$Target' holds SambaAD under a version folder, as Install-Module and " +
                'Install-PSResource leave it. Remove it with Uninstall-Module or ' +
                'Uninstall-PSResource first.')
        }
    }
    throw "'$Target' exists and is not a SambaAD module; it was left as it is."
}

# Imports the assembled folder in a fresh pwsh and asks its backend for a read
# with no server, so success is what a new session will see, not what this one
# holds. The path travels in the environment, never in the code, whatever
# characters it has. The child keeps the stored execution policy rather than a
# -ExecutionPolicy given to this run, and the backend the folder carries rather
# than one this session overrides. It returns the version and the refusal.
function Test-AssembledModule {
    param([string]$Path)

    $check = @'
$ErrorActionPreference = 'Stop'
Remove-Item -Path Env:SAMBA_AD_SERVER -ErrorAction Ignore
Import-Module -Name $env:SAMBAAD_ASSEMBLED_MANIFEST
if ((Get-Command -Name Get-ADUser).Source -ne 'SambaAD') { exit 3 }
$refusal = @()
Get-ADUser -Identity 'CN=check,DC=invalid' -Server '' -ErrorAction SilentlyContinue -ErrorVariable refusal
$own = @($refusal | Where-Object { $_.FullyQualifiedErrorId -like 'SambaAD.*' }) + @($refusal) |
    Select-Object -First 1
@{
    version = (Get-Module -Name SambaAD).Version.ToString()
    errorId = if ($own) { [string]$own.FullyQualifiedErrorId } else { '' }
    message = if ($own) { [string]$own } else { '' }
} | ConvertTo-Json -Compress
'@
    $encoded = [System.Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($check))
    $names = 'SAMBAAD_ASSEMBLED_MANIFEST', 'PSExecutionPolicyPreference', 'SAMBA_POWERSHELL_BACKEND'
    $saved = @{}
    foreach ($name in $names) {
        $saved[$name] = [System.Environment]::GetEnvironmentVariable($name)
        Remove-Item -LiteralPath "Env:$name" -ErrorAction Ignore
    }
    try {
        $env:SAMBAAD_ASSEMBLED_MANIFEST = Join-Path $Path 'SambaAD.psd1'
        $answer = & (Get-Process -Id $PID).Path -NoProfile -NonInteractive -OutputFormat Text `
            -EncodedCommand $encoded
        $code = $LASTEXITCODE
    } finally {
        foreach ($name in $names) {
            Remove-Item -LiteralPath "Env:$name" -ErrorAction Ignore
            if ($null -ne $saved[$name]) {
                Set-Item -LiteralPath "Env:$name" -Value $saved[$name]
            }
        }
    }
    if ($code -ne 0 -or -not $answer) {
        throw ("The module assembled at '$Path' does not import; nothing was changed." +
            $(if ($IsWindows) {
                ' Check the execution policy with Get-ExecutionPolicy -List, and unblock ' +
                'files downloaded from the internet with Unblock-File.'
            }))
    }
    return @($answer)[-1] | ConvertFrom-Json
}

# Says what the cmdlets will still need at run time, from the refusal the
# module's own backend gave to a read with no server: it asks for a server when
# all is there, and names Python or python-ldap when one is missing. None of it
# fails the installation.
function Write-RuntimeWarning {
    param([string]$ErrorId, [string]$Message)

    $packages = 'On Debian: apt install python3-ldap libsasl2-modules-gssapi-mit.'
    if ($ErrorId -like 'SambaAD.ServerRequired*') {
        return
    }
    if ($ErrorId -like 'SambaAD.ClientUnavailable*') {
        Write-Warning "python-ldap was not found; the cmdlets need it. $packages"
    } elseif ($ErrorId -like 'SambaAD.BackendUnavailable*') {
        Write-Warning ('Python 3.11 or later was not found; the cmdlets need it, with ' +
            "python-ldap. $packages")
    } else {
        Write-Warning "The backend of the module does not answer as expected ($ErrorId): $Message"
    }
}

# Gives the assembled folder the module's name by renaming, so the module is at
# every moment either the previous one or the new one, never part of each: the
# previous folder is set aside, the assembled one takes its name, and a failure
# of that second step puts the previous one back.
function Switch-Module {
    param([string]$Assembled, [string]$Target, [string]$Retired)

    $previous = [System.IO.Directory]::Exists($Target)
    if ($previous) {
        [System.IO.Directory]::Move($Target, $Retired)
    }
    try {
        [System.IO.Directory]::Move($Assembled, $Target)
    } catch {
        if ($previous) {
            [System.IO.Directory]::Move($Retired, $Target)
        }
        throw
    }
}

# Removes a folder this script made or set aside, whatever modes it was left
# with. On a POSIX system the owner is first given back the right to enter and
# empty each directory, top down and without following a link: a folder made
# read-only could otherwise never be removed, and would stop every later run.
function Remove-Tree {
    param([string]$Path)

    $item = Get-Item -LiteralPath $Path -Force
    if (-not $IsWindows -and $item.PSIsContainer -and -not $item.LinkType) {
        $open = [int][System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute'
        $pending = [System.Collections.Generic.Stack[string]]::new()
        $pending.Push($item.FullName)
        while ($pending.Count) {
            $directory = $pending.Pop()
            $mode = [int][System.IO.File]::GetUnixFileMode($directory)
            [System.IO.File]::SetUnixFileMode($directory, [System.IO.UnixFileMode]($mode -bor $open))
            foreach ($child in [System.IO.Directory]::EnumerateDirectories($directory)) {
                if (-not [System.IO.DirectoryInfo]::new($child).LinkTarget) {
                    $pending.Push($child)
                }
            }
        }
    }
    Remove-Item -LiteralPath $Path -Recurse -Force
}

# Removes the folder a replaced or removed module was set aside in. The module
# is already in its final state by then, so what cannot be removed is reported
# and left, not failed on.
function Remove-Retired {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        return
    }
    try {
        Remove-Tree -Path $Path
    } catch {
        Write-Warning ("The previous copy could not be removed completely and is left at " +
            "'$Path': $(Get-Reason $_)")
    }
}

# Removes the directories given, in the order given, as long as each is empty,
# and stops at the first that holds something or cannot be removed.
function Remove-EmptyDirectory {
    param([string[]]$Path)

    foreach ($directory in $Path) {
        try {
            [System.IO.Directory]::Delete($directory)
        } catch {
            return
        }
    }
}

# How a new session loads the module from the directory it was put in: by name
# when PowerShell searches that directory, by the manifest's path otherwise, or
# where the path holds square brackets, which a module name search cannot cross.
# It also names another copy on PSModulePath, and which of the two wins.
function Write-ImportHint {
    param([string]$Parent, [string]$Target)

    $searched = @($env:PSModulePath -split [System.IO.Path]::PathSeparator |
        Where-Object { $_ } | ForEach-Object { $_.TrimEnd('/', '\') })
    $here = $Parent.TrimEnd('/', '\')
    $listed = if ($IsWindows) { $searched -contains $here } else { $searched -ccontains $here }
    if ($listed -and $Target -notmatch '[\[\]]') {
        Write-Output 'Open a new pwsh and run: Import-Module SambaAD'
    } else {
        $manifest = [System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent(
            (Join-Path $Target 'SambaAD.psd1'))
        $why = if ($listed) { '' } else { 'This folder is not on PSModulePath. ' }
        Write-Output "${why}Import it with: Import-Module '$manifest'"
    }
    $holders = @($searched | Where-Object { Test-Path -LiteralPath (Join-Path $_ $ModuleName) })
    $others = @($holders | Where-Object { -not (Test-Inside -Path $_ -Root $here) } |
        ForEach-Object { Join-Path $_ $ModuleName } | Select-Object -Unique)
    if ($listed -and $others) {
        Write-Warning ("SambaAD is also at '$($others -join "', '")'. A new session loads the " +
            "copy at '$(Join-Path $holders[0] $ModuleName)', the first on PSModulePath.")
    }
}

$shared = -not $Destination -and $Scope -eq 'AllUsers'
$parent = if ($Destination) {
    $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
} else {
    Get-ModuleParent -Scope $Scope
}
Assert-PlainPath -Path $parent -What 'The destination'
if ([System.IO.File]::Exists($parent)) {
    throw "'$parent' is a file, not a directory."
}
$target = Join-Path $parent $ModuleName
$assembled = Join-Path $parent ".$ModuleName.new"
$retired = Join-Path $parent ".$ModuleName.old"
# What a file system refusal gets added when it is the all-users scope that an
# ordinary account tried: the refusal itself names the path.
$advice = if ($shared -and -not [System.Environment]::IsPrivilegedProcess) {
    ' The all-users scope needs an administrator: run this ' +
    $(if ($IsWindows) { 'from an elevated pwsh' } else { 'with sudo' }) +
    $(if ($Uninstall) { '.' } else { ', or use -Scope CurrentUser.' })
} else {
    ''
}

if ($Uninstall) {
    Assert-Replaceable -Target $target
    $installed = [System.IO.Directory]::Exists($target)
    $leftovers = @($assembled, $retired | Where-Object { Test-Path -LiteralPath $_ })
    if (-not $installed -and -not $leftovers) {
        Write-Output "SambaAD is not installed at '$target'."
        return
    }
    if (-not $PSCmdlet.ShouldProcess($target, 'Remove the SambaAD module')) {
        return
    }
    $ConfirmPreference = 'None'
    try {
        # The folder is renamed before it is emptied, so a removal that cannot
        # finish leaves no half-removed module under the module's name.
        foreach ($leftover in $leftovers) {
            Remove-Tree -Path $leftover
        }
        if ($installed) {
            [System.IO.Directory]::Move($target, $retired)
        }
    } catch [System.IO.IOException], [System.UnauthorizedAccessException] {
        throw ((Get-Reason $_) + $advice)
    }
    Remove-Retired -Path $retired
    # The directories an all-users or per-user installation made to hold the
    # module go with it once nothing else is in them; a -Destination is the
    # caller's own and stays.
    if (-not $Destination) {
        Remove-EmptyDirectory -Path $parent, (Split-Path -Parent $parent)
    }
    if ($installed) {
        Write-Output "SambaAD was removed from '$target'."
    } else {
        Write-Output ("SambaAD is not installed at '$target'; what an interrupted " +
            'installation left beside it was removed.')
    }
    if ($shared -and -not $IsWindows -and (Test-Path -LiteralPath $PackageModule)) {
        Write-Output ("The samba-powershell package is installed: run " +
            "'dpkg-reconfigure samba-powershell' to link its module.")
    }
    return
}

Assert-Replaceable -Target $target
$from = Get-ModuleSource -Source $Source
if ($from.ContainsKey('Staged') -and (Test-Inside -Path $parent -Root $from.Staged)) {
    throw ("-Destination '$parent' is inside -Source '$($from.Staged)'; name the directory " +
        'that will hold the SambaAD folder.')
}
if (-not $PSCmdlet.ShouldProcess($target, 'Install the SambaAD module')) {
    return
}
$ConfirmPreference = 'None'
$made = [System.Collections.Generic.List[string]]::new()
$installed = $false
try {
    New-ParentDirectory -Path $parent -Shared $shared -Made $made
    # A run stopped between the two renames left the previous module set aside
    # and nothing under its name: it is put back first, so that a failure of
    # this run leaves it in place like any other previous installation.
    if (-not [System.IO.Directory]::Exists($target) -and
            (Test-Path -LiteralPath (Join-Path $retired 'SambaAD.psd1') -PathType Leaf)) {
        [System.IO.Directory]::Move($retired, $target)
    }
    foreach ($leftover in $assembled, $retired) {
        if (Test-Path -LiteralPath $leftover) {
            Remove-Tree -Path $leftover
        }
    }
    New-StandaloneModule -Target $assembled -From $from
    Set-WorldReadable -Path $assembled
    $answer = Test-AssembledModule -Path $assembled
    Switch-Module -Assembled $assembled -Target $target -Retired $retired
    $installed = $true
} catch [System.IO.IOException], [System.UnauthorizedAccessException] {
    throw ((Get-Reason $_) + $advice)
} finally {
    if (-not $installed) {
        if (Test-Path -LiteralPath $assembled) {
            Remove-Item -LiteralPath $assembled -Recurse -Force -ErrorAction Ignore
        }
        Remove-EmptyDirectory -Path ($made | Sort-Object -Property Length -Descending)
    }
}
Remove-Retired -Path $retired

Write-RuntimeWarning -ErrorId $answer.errorId -Message $answer.message
Write-Output "Harden Box for Samba AD: SambaAD $($answer.version) installed at '$target'."
Write-ImportHint -Parent $parent -Target $target
