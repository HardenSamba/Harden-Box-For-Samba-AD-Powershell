#!/usr/bin/env pwsh
#Requires -Version 7.4

<#
.SYNOPSIS
Installs Harden Box for Samba AD, the SambaAD PowerShell module, on Windows or
Linux, as one standalone folder, and removes it again with -Uninstall.

.DESCRIPTION
Assembles the standalone module, the SambaAD folder holding the cmdlets and
their Python backend, and copies it into a PowerShell module path:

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

Run it from a checkout, or name with -Source a SambaAD folder staged earlier.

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

$ModuleName = 'SambaAD'
$ModuleFiles = 'SambaAD.psd1', 'SambaAD.psm1', 'SambaAD.Format.ps1xml'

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
        return Join-Path (Join-Path ([System.Environment]::GetFolderPath('MyDocuments')) 'PowerShell') 'Modules'
    }
    $data = if ($env:XDG_DATA_HOME) { $env:XDG_DATA_HOME } else { Join-Path $HOME '.local/share' }
    return Join-Path $data 'powershell/Modules'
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

# Copies one directory tree without the byte-compiled Python a test run leaves.
function Copy-Tree {
    param([string]$From, [string]$To)

    $null = New-Item -ItemType Directory -Force -Path $To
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

# Writes the standalone module into the given folder, from a staged folder or
# from the checkout this script sits in.
function New-StandaloneModule {
    param([string]$Target, [string]$Source)

    if ($Source) {
        if (-not (Test-StandaloneModule -Path $Source)) {
            throw "'$Source' is not a standalone SambaAD module folder."
        }
        Copy-Tree -From $Source -To $Target
        return
    }
    $module = Join-Path $PSScriptRoot 'powershell/SambaAD'
    $backend = Join-Path $PSScriptRoot 'src/samba_powershell'
    $launcher = Join-Path $PSScriptRoot 'tools/gallery/samba_ad_backend.py'
    foreach ($needed in $module, $backend, $launcher) {
        if (-not (Test-Path -LiteralPath $needed)) {
            throw "Run Install-SambaAD.ps1 from a checkout, or give -Source: '$needed' is missing."
        }
    }
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $Target 'backend')
    foreach ($file in $ModuleFiles) {
        Copy-Item -LiteralPath (Join-Path $module $file) -Destination (Join-Path $Target $file)
    }
    $license = Join-Path $PSScriptRoot 'LICENSE'
    if (Test-Path -LiteralPath $license) {
        Copy-Item -LiteralPath $license -Destination (Join-Path $Target 'LICENSE')
    }
    Copy-Item -LiteralPath $launcher -Destination (Join-Path $Target 'backend/samba_ad_backend.py')
    Copy-Tree -From $backend -To (Join-Path $Target 'backend/samba_powershell')
}

# Makes the installed folder readable by every user whatever the umask was:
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

# Creates a directory and the ones leading to it that are missing, each 0755
# whatever the umask, so a module installed for every user under a strict umask
# is not behind a directory only root can enter. Existing ones are left alone.
function New-ReadableDirectory {
    param([string]$Path)

    $missing = [System.Collections.Generic.Stack[string]]::new()
    $current = $Path
    while ($current -and -not (Test-Path -LiteralPath $current)) {
        $missing.Push($current)
        $current = Split-Path -Parent $current
    }
    foreach ($directory in $missing) {
        $null = New-Item -ItemType Directory -Path $directory
        if (-not $IsWindows) {
            [System.IO.File]::SetUnixFileMode($directory,
                [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute, GroupRead, GroupExecute, OtherRead, OtherExecute')
        }
    }
}

# Refuses a target this script must not replace: a link, which on Debian is the
# package's, or a folder that holds something other than this module.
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
    if (-not (Test-Path -LiteralPath (Join-Path $Target 'SambaAD.psd1'))) {
        throw "'$Target' exists and is not a SambaAD module; it was left as it is."
    }
}

# Imports the installed folder in a fresh pwsh and returns the version it
# reports, so success is what a new session will see, not what this one holds.
function Test-Installation {
    param([string]$Target)

    $pwsh = (Get-Process -Id $PID).Path
    $manifest = Join-Path $Target 'SambaAD.psd1'
    $script = "`$ErrorActionPreference = 'Stop'; " +
        "Import-Module -Name '$($manifest -replace "'", "''")'; " +
        "if ((Get-Command Get-ADUser).Source -ne 'SambaAD') { exit 3 }; " +
        "(Get-Module SambaAD).Version.ToString()"
    $version = & $pwsh -NoProfile -NonInteractive -Command $script
    if ($LASTEXITCODE -ne 0 -or -not $version) {
        throw "The module installed at '$Target' does not import."
    }
    return [string]$version
}

# Warns about what the cmdlets will need at run time and the installation does
# not: a Python interpreter and python-ldap. Nothing here reaches the network.
function Write-RuntimeWarning {
    $python = if ($IsWindows) {
        Get-Command -Name 'python.exe', 'py.exe' -CommandType Application -ErrorAction Ignore |
            Select-Object -First 1 -ExpandProperty Source
    } elseif (Test-Path -LiteralPath '/usr/bin/python3') {
        '/usr/bin/python3'
    }
    if (-not $python) {
        Write-Warning ('Python 3.11 or later was not found; the cmdlets need it, with ' +
            'python-ldap. On Debian: apt install python3-ldap libsasl2-modules-gssapi-mit.')
        return
    }
    & $python -c 'import ldap, ldap.sasl' 2>$null
    if ($LASTEXITCODE -ne 0) {
        Write-Warning ('python-ldap was not found; the cmdlets need it. On Debian: ' +
            'apt install python3-ldap libsasl2-modules-gssapi-mit.')
    }
}

$parent = if ($Destination) {
    $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
} else {
    Get-ModuleParent -Scope $Scope
}
$target = Join-Path $parent $ModuleName
$denied = "Writing to '$parent' was refused. Run this as an administrator" +
    $(if (-not $IsWindows) { ', with sudo' }) + ', or use -Scope CurrentUser.'

if ($Uninstall) {
    Assert-Replaceable -Target $target
    if (-not (Test-Path -LiteralPath $target)) {
        Write-Output "SambaAD is not installed at '$target'."
        return
    }
    if ($PSCmdlet.ShouldProcess($target, 'Remove the SambaAD module')) {
        try {
            Remove-Item -LiteralPath $target -Recurse -Force
        } catch [System.UnauthorizedAccessException] {
            throw $denied
        }
        # The directories an all-users or per-user installation made to hold the
        # module go with it once nothing else is in them; a -Destination is the
        # caller's own and stays.
        if (-not $Destination) {
            foreach ($made in $parent, (Split-Path -Parent $parent)) {
                if (Get-ChildItem -LiteralPath $made -Force | Select-Object -First 1) {
                    break
                }
                Remove-Item -LiteralPath $made -Force -ErrorAction Ignore
            }
        }
        Write-Output "SambaAD was removed from '$target'."
    }
    return
}

Assert-Replaceable -Target $target
if (-not $PSCmdlet.ShouldProcess($target, 'Install the SambaAD module')) {
    return
}
# The module is assembled beside its final place and moved over the old one, so
# a failure half way leaves the previous installation in place.
$staging = Join-Path $parent ".$ModuleName.new"
try {
    New-ReadableDirectory -Path $parent
    if (Test-Path -LiteralPath $staging) {
        Remove-Item -LiteralPath $staging -Recurse -Force
    }
    New-StandaloneModule -Target $staging -Source $Source
    Set-WorldReadable -Path $staging
    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
    Move-Item -LiteralPath $staging -Destination $target
} catch [System.UnauthorizedAccessException] {
    throw $denied
} finally {
    if (Test-Path -LiteralPath $staging) {
        Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction Ignore
    }
}

$version = Test-Installation -Target $target
Write-RuntimeWarning
Write-Output "Harden Box for Samba AD: SambaAD $version installed at '$target'."
$searched = $env:PSModulePath -split [System.IO.Path]::PathSeparator |
    ForEach-Object { $_.TrimEnd('/', '\') }
if ($searched -contains $parent.TrimEnd('/', '\')) {
    Write-Output 'Open a new pwsh and run: Import-Module SambaAD'
} else {
    Write-Output "This folder is not on PSModulePath. Import it with: Import-Module '$target'"
}
