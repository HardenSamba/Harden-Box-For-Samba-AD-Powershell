# Runs Install-SambaAD.ps1 into throwaway directories and checks what it leaves:
# a standalone SambaAD folder that a fresh pwsh imports and whose own backend
# answers, with no package, no execute bit and no server to reach. It checks
# that the installer is idempotent, installs from a staged folder, keeps a
# working module when the new one does not import, refuses what it must not
# replace or cannot name safely, installs for one user, and removes what it
# installed. It also checks how the module finds its interpreter. It runs
# unprivileged wherever PowerShell and Python are, and is written for Windows as
# for Linux; the cases that need a POSIX file system or a redirected home are
# skipped on Windows.
$ErrorActionPreference = 'Stop'
# What child processes print is read back as text, so on Windows the console is
# set to UTF-8, which they inherit: its default code page cannot carry every
# character of the folder names used below.
if ($IsWindows) {
    [System.Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
}
$repoRoot = Split-Path -Parent $PSScriptRoot
$installer = Join-Path $repoRoot 'Install-SambaAD.ps1'
$pwsh = (Get-Process -Id $PID).Path
# A runner's own temporary directory where there is one: the system's can be an
# 8.3 short path on Windows, which no later path comparison would match.
$base = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [System.IO.Path]::GetTempPath() }
$work = Join-Path $base ('sambaad-install-' + [guid]::NewGuid().ToString('N'))
$first = Join-Path $work 'first'
$second = Join-Path $work 'second'

# Sets one environment variable of this process, or removes it for $null.
function Set-Variable-Environment {
    param([string]$Name, [object]$Value)

    Remove-Item -LiteralPath "Env:$Name" -ErrorAction Ignore
    if ($null -ne $Value) {
        Set-Item -LiteralPath "Env:$Name" -Value $Value
    }
}

# Runs a fresh pwsh with the arguments given and returns its exit code and
# output, under environment variables set for that one run; a $null value
# removes the variable. The output is plain text: colour codes are dropped and
# the lines an error view wraps are joined, so a message can be matched whatever
# the width it was rendered at.
function Invoke-Pwsh {
    param([string[]]$Arguments, [hashtable]$Environment = @{})

    $saved = @{}
    foreach ($name in $Environment.Keys) {
        $saved[$name] = [System.Environment]::GetEnvironmentVariable($name)
        Set-Variable-Environment -Name $name -Value $Environment[$name]
    }
    try {
        $output = & $pwsh -NoProfile -NonInteractive @Arguments 2>&1
        $text = ($output -join "`n") -replace '\x1b\[[0-9;]*m', '' -replace '\s*\n\s*\|\s*', ' '
        return @{ ExitCode = $LASTEXITCODE; Output = $text }
    } finally {
        foreach ($name in $saved.Keys) {
            Set-Variable-Environment -Name $name -Value $saved[$name]
        }
    }
}

# Runs the installer in a fresh pwsh and returns its exit code and output.
function Invoke-Installer {
    param([string[]]$Arguments, [hashtable]$Environment = @{})

    return Invoke-Pwsh -Arguments (@('-File', $installer) + $Arguments) -Environment $Environment
}

# Runs a script text in a fresh pwsh, whatever characters it holds.
function Invoke-Script {
    param([string]$Script, [hashtable]$Environment = @{})

    $encoded = [System.Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($Script))
    return Invoke-Pwsh -Arguments '-OutputFormat', 'Text', '-EncodedCommand', $encoded `
        -Environment $Environment
}

# Fails the test unless the installer succeeded.
function Assert-Installed {
    param([hashtable]$Run, [string]$What)

    if ($Run.ExitCode -ne 0) {
        throw "$What failed with exit $($Run.ExitCode): $($Run.Output)"
    }
}

# Fails the test unless the installer refused, with the reason expected.
function Assert-Refused {
    param([hashtable]$Run, [string]$Reason, [string]$What)

    if ($Run.ExitCode -eq 0 -or $Run.Output -notmatch $Reason) {
        throw "$What was not refused with '$Reason': exit $($Run.ExitCode): $($Run.Output)"
    }
}

# Fails the test when the installer left one of its working folders behind.
function Assert-NoLeftover {
    param([string]$Parent)

    foreach ($name in '.SambaAD.new', '.SambaAD.old') {
        if (Test-Path -LiteralPath (Join-Path $Parent $name)) {
            throw "The installer left $name in '$Parent'."
        }
    }
}

# Fails the test unless a fresh session finds a working module in the folder.
function Assert-Works {
    param([string]$Module, [string]$What)

    $run = Invoke-Pwsh -Arguments '-File', $checkScript, '-Module', $Module
    if ($run.ExitCode -ne 0) {
        throw "$What failed its check: $($run.Output)"
    }
    if (Get-ChildItem -LiteralPath $Module -Recurse -Force -Filter '__pycache__') {
        throw "$What holds byte-compiled Python after a cmdlet ran."
    }
}

# What a fresh session must find in an installed folder: the module imports from
# there, its cmdlets resolve, and the bundled backend gives the first refusal.
$check = @'
param([string]$Module)
$ErrorActionPreference = 'Stop'
Remove-Item Env:SAMBA_POWERSHELL_BACKEND, Env:SAMBA_AD_SERVER -ErrorAction Ignore
Import-Module (Join-Path $Module 'SambaAD.psd1')
$loaded = Get-Module SambaAD
if ($loaded.ModuleBase -ne $Module) { throw "Imported from $($loaded.ModuleBase)" }
if ($loaded.Description -notlike 'Harden Box for Samba AD*') { throw 'The description does not name Harden Box for Samba AD' }
foreach ($name in 'Get-ADUser', 'Get-ADComputer', 'Get-ADGroup', 'Get-ADObject') {
    if ((Get-Command $name).Source -ne 'SambaAD') { throw "$name is not from SambaAD" }
}
try {
    Get-ADUser someone -ErrorAction Stop
    throw 'A read with no server did not fail'
} catch {
    if ($_.FullyQualifiedErrorId -notmatch '^SambaAD\.(ServerRequired|ClientUnavailable)') {
        throw "Unexpected: $($_.FullyQualifiedErrorId) $_"
    }
}
'@

# What the module must do where Windows would look for its interpreter, with
# stand-ins for python.exe and the py launcher first on PATH: it prints the
# interpreter it chose and the identifier of the first refusal.
$search = @'
$ErrorActionPreference = 'Stop'
Remove-Item Env:SAMBA_POWERSHELL_BACKEND, Env:SAMBA_AD_SERVER -ErrorAction Ignore
Import-Module $env:SAMBAAD_TEST_MANIFEST
$module = Get-Module SambaAD
& $module { $script:FindPython = $true }
$refusal = @()
Get-ADUser someone -Server '' -ErrorAction SilentlyContinue -ErrorVariable refusal
& $module { "$script:BackendCommand $($script:BackendArguments[0])" }
"$($refusal[0].FullyQualifiedErrorId) $($refusal[0])"
"records: $($refusal.Count)"
'@

try {
    $null = New-Item -ItemType Directory -Force -Path $work
    $checkScript = Join-Path $work 'check.ps1'
    Set-Content -LiteralPath $checkScript -Value $check

    Assert-Installed (Invoke-Installer '-Destination', $first) 'The first installation'
    $module = Join-Path $first 'SambaAD'
    Set-Content -LiteralPath (Join-Path $module 'stale.txt') -Value 'from the first installation'
    Assert-Installed (Invoke-Installer '-Destination', $first) 'The second installation over the first'
    if (Test-Path -LiteralPath (Join-Path $module 'stale.txt')) {
        throw 'The second installation kept a file of the first.'
    }
    foreach ($file in 'SambaAD.psd1', 'SambaAD.psm1', 'SambaAD.Format.ps1xml',
            'backend/samba_ad_backend.py', 'backend/samba_powershell/cli.py') {
        if (-not (Test-Path -LiteralPath (Join-Path $module $file) -PathType Leaf)) {
            throw "The installed module lacks $file."
        }
    }
    if (Get-ChildItem -LiteralPath $module -Recurse -Force -Filter '__pycache__') {
        throw 'The installed module holds byte-compiled Python.'
    }
    Assert-NoLeftover $first
    if (-not $IsWindows) {
        $psm1 = [System.IO.File]::GetUnixFileMode((Join-Path $module 'SambaAD.psm1'))
        $folder = [System.IO.File]::GetUnixFileMode((Join-Path $module 'backend'))
        if ([int]$psm1 -ne 0x1A4 -or [int]$folder -ne 0x1ED) {
            throw "Modes are $psm1 and $folder, not 0644 and 0755."
        }
    }
    Assert-Works $module 'The installed module'

    Assert-Installed (Invoke-Installer '-Destination', $second, '-Source', $module) 'Installing from a staged folder'
    $staged = Join-Path $second 'SambaAD'
    Assert-Works $staged 'The module installed from a staged folder'

    # Where PowerShell searches the destination, the module is imported by
    # name; a second copy on PSModulePath is named, and the destination listed
    # twice is not a second copy.
    $both = "$first$([System.IO.Path]::PathSeparator)$second"
    $listed = Invoke-Installer '-Destination', $first -Environment @{ PSModulePath = $both }
    Assert-Installed $listed 'An installation where PSModulePath lists the destination'
    if ($listed.Output -notmatch 'Open a new pwsh and run: Import-Module SambaAD' -or
            $listed.Output -notmatch "also at .*$([regex]::Escape("'$staged'"))") {
        throw "The installer did not say how to import, or missed the second copy: $($listed.Output)"
    }
    $twice = "$first$([System.IO.Path]::PathSeparator)$first$([System.IO.Path]::DirectorySeparatorChar)"
    $alone = Invoke-Installer '-Destination', $first -Environment @{ PSModulePath = $twice }
    $named = if ($alone.Output -match 'also at (.*?)\. A new session') { $Matches[1] } else { '' }
    if ($alone.ExitCode -ne 0 -or $named -eq "''" -or $named.Contains("'$module'")) {
        throw "The installer named its own destination as a second copy: $($alone.Output)"
    }

    # The installer leaves the caller's environment as it found it.
    $names = 'SAMBA_POWERSHELL_BACKEND', 'PSExecutionPolicyPreference', 'SAMBAAD_ASSEMBLED_MANIFEST'
    $kept = Invoke-Script ("`$null = & '$installer' -Destination '$first'; " +
        "('$($names -join "','")' | ForEach-Object { Test-Path -LiteralPath `"Env:`$_`" }) -join ' '") `
        -Environment @{ SAMBA_POWERSHELL_BACKEND = $null; PSExecutionPolicyPreference = $null }
    if ($kept.ExitCode -ne 0 -or $kept.Output.Trim() -notmatch 'False False False$') {
        throw "The installer left environment variables behind: $($kept.Output)"
    }

    # A module that does not import never takes the place of one that does.
    $broken = Join-Path $work 'broken'
    Copy-Item -LiteralPath $staged -Destination $broken -Recurse
    Set-Content -LiteralPath (Join-Path $broken 'SambaAD.psm1') -Value 'function {'
    Set-Content -LiteralPath (Join-Path $staged 'marker.txt') -Value 'the working installation'
    Assert-Refused (Invoke-Installer '-Destination', $second, '-Source', $broken) 'does not import' 'A module that does not import'
    if (-not (Test-Path -LiteralPath (Join-Path $staged 'marker.txt'))) {
        throw 'A module that does not import replaced the working one.'
    }
    Assert-NoLeftover $second
    Assert-Works $staged 'The module kept after a failed installation'

    # A run stopped between the two renames leaves the previous module set
    # aside and nothing under its name. The next run puts it back before
    # anything else, so a failure of that run still leaves it.
    Rename-Item -LiteralPath $staged -NewName '.SambaAD.old'
    Assert-Refused (Invoke-Installer '-Destination', $second, '-Source', $broken) 'does not import' 'A module that does not import, after an interrupted run'
    Assert-NoLeftover $second
    Assert-Works $staged 'The module an interrupted run had set aside'

    # -WhatIf changes nothing, in either direction.
    $whatIf = Join-Path $work 'whatif/deep'
    Assert-Installed (Invoke-Installer '-Destination', $whatIf, '-WhatIf') 'An installation under -WhatIf'
    if (Test-Path -LiteralPath (Join-Path $work 'whatif')) {
        throw '-WhatIf created the destination.'
    }
    Assert-Installed (Invoke-Installer '-Destination', $second, '-Uninstall', '-WhatIf') 'A removal under -WhatIf'
    Assert-Works $staged 'The module after a removal under -WhatIf'

    # What the installer must not replace, remove or read is refused and left.
    $foreign = Join-Path $work 'foreign'
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $foreign 'SambaAD')
    Set-Content -LiteralPath (Join-Path $foreign 'SambaAD/keep.txt') -Value 'not a module'
    foreach ($arguments in @('-Destination', $foreign), @('-Destination', $foreign, '-Uninstall')) {
        Assert-Refused (Invoke-Installer $arguments) 'is not a SambaAD module' 'A foreign folder'
    }
    if (-not (Test-Path -LiteralPath (Join-Path $foreign 'SambaAD/keep.txt'))) {
        throw 'The installer touched a folder that is not a SambaAD module.'
    }
    $third = Join-Path $work 'third'
    Assert-Refused (Invoke-Installer '-Destination', $third, '-Source', $foreign) 'not a standalone SambaAD module' 'A source that is not a module'
    if (Test-Path -LiteralPath $third) {
        throw 'A refused installation created its destination.'
    }
    $manual = Join-Path $work 'manual'
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $manual 'SambaAD')
    foreach ($file in 'SambaAD.psd1', 'SambaAD.psm1', 'SambaAD.Format.ps1xml') {
        Copy-Item -LiteralPath (Join-Path $module $file) -Destination (Join-Path $manual 'SambaAD')
    }
    foreach ($arguments in @('-Destination', $manual), @('-Destination', $manual, '-Uninstall')) {
        Assert-Refused (Invoke-Installer $arguments) 'without its backend' 'A module install.sh would leave'
    }
    $gallery = Join-Path $work 'gallery'
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $gallery 'SambaAD')
    Copy-Item -LiteralPath $module -Destination (Join-Path $gallery 'SambaAD/0.2.0') -Recurse
    Assert-Refused (Invoke-Installer '-Destination', $gallery) 'version folder' 'A module the gallery tools installed'
    Assert-Refused (Invoke-Installer '-Destination', $module, '-Source', $module) 'is inside -Source' 'A destination inside the source'
    Assert-NoLeftover $module
    foreach ($pattern in (Join-Path $work 'wild?'), (Join-Path $work 'wild*')) {
        foreach ($arguments in @('-Destination', $pattern), @('-Destination', $pattern, '-Uninstall'),
                @('-Destination', $third, '-Source', (Join-Path $pattern 'SambaAD'))) {
            Assert-Refused (Invoke-Installer $arguments) 'read as a pattern' 'A path holding a wildcard character'
        }
    }
    if (-not $IsWindows) {
        $linked = Join-Path $work 'linked'
        $null = New-Item -ItemType Directory -Force -Path $linked
        $null = New-Item -ItemType SymbolicLink -Path (Join-Path $linked 'SambaAD') -Target $module
        foreach ($arguments in @('-Destination', $linked), @('-Destination', $linked, '-Uninstall')) {
            Assert-Refused (Invoke-Installer $arguments) 'is a link' 'A link where the module goes'
        }
        Assert-Works $module 'The module a refused link points at'
    }

    # Destinations whose names need care: the module installs, loads, and the
    # command the installer prints to import it runs as printed.
    foreach ($name in "it's here", "l$([char]0x2019)$([char]0xE9)quipe", 'br[ack]et') {
        $console = [System.Console]::OutputEncoding
        if ($console.GetString($console.GetBytes($name)) -ne $name) {
            continue
        }
        $awkward = Join-Path $work $name
        $run = Invoke-Installer '-Destination', $awkward
        Assert-Installed $run "Installing into '$name'"
        Assert-Works (Join-Path $awkward 'SambaAD') "The module installed into '$name'"
        if ($run.Output -notmatch "(?m)Import it with: (Import-Module '.*')\s*$") {
            throw "Installing into '$name' printed no import command: $($run.Output)"
        }
        $hinted = Invoke-Script "$($Matches[1]); if (-not (Get-Module SambaAD)) { exit 1 }"
        if ($hinted.ExitCode -ne 0) {
            throw "The import command printed for '$name' does not run: $($hinted.Output)"
        }
    }

    # For one user, with the home directory redirected: installed where that
    # user's pwsh looks, loaded by name, and removed with the directories it made.
    if (-not $IsWindows) {
        $userHome = Join-Path $work 'home'
        $null = New-Item -ItemType Directory -Force -Path $userHome
        $own = @{ HOME = $userHome; XDG_DATA_HOME = $null; PSModulePath = $null }
        Assert-Installed (Invoke-Installer '-Scope', 'CurrentUser' -Environment $own) 'The installation for one user'
        $personal = Join-Path $userHome '.local/share/powershell/Modules/SambaAD'
        if (-not (Test-Path -LiteralPath (Join-Path $personal 'backend/samba_ad_backend.py'))) {
            throw 'The installation for one user is not in the user module directory.'
        }
        $byName = Invoke-Script 'Import-Module SambaAD; (Get-Module SambaAD).ModuleBase' -Environment $own
        if ($byName.ExitCode -ne 0 -or $byName.Output.Trim() -ne $personal) {
            throw "Import-Module SambaAD did not load the user's copy: $($byName.Output)"
        }
        Assert-Installed (Invoke-Installer '-Scope', 'CurrentUser', '-Uninstall' -Environment $own) 'The removal for one user'
        if (Test-Path -LiteralPath (Join-Path $userHome '.local/share/powershell')) {
            throw 'The removal for one user left the module directories it made.'
        }
    }

    # A standalone folder whose backend cannot be read says so by name.
    $hollow = Join-Path $work 'hollow'
    Copy-Item -LiteralPath $module -Destination $hollow -Recurse
    Remove-Item -LiteralPath (Join-Path $hollow 'backend/samba_ad_backend.py')
    $unread = Invoke-Script ("Import-Module '$hollow/SambaAD.psd1'; " +
        "Get-ADUser someone -Server '' -ErrorAction SilentlyContinue -ErrorVariable refusal; " +
        '"$($refusal.Count) $($refusal[0].FullyQualifiedErrorId) $($refusal[0])"')
    if ($unread.Output -notmatch '^1 SambaAD\.BackendUnavailable.*is missing or cannot be read') {
        throw "A folder without its launcher answered: $($unread.Output)"
    }

    # Modes a module can be left with never stand in the way: a module made
    # read-only is replaced and removed like any other, with nothing left, and
    # a backend the caller cannot read is named.
    if (-not $IsWindows) {
        $locked = Join-Path $work 'locked'
        Assert-Installed (Invoke-Installer '-Destination', $locked) 'The installation to be made read-only'
        & chmod -R a-w (Join-Path $locked 'SambaAD')
        $again = Invoke-Installer '-Destination', $locked
        Assert-Installed $again 'The installation over a read-only module'
        if ($again.Output -match 'could not be removed') {
            throw "A read-only module was not removed: $($again.Output)"
        }
        Assert-NoLeftover $locked
        & chmod -R a-w (Join-Path $locked 'SambaAD')
        Assert-Installed (Invoke-Installer '-Destination', $locked, '-Uninstall') 'The removal of a read-only module'
        if (Get-ChildItem -LiteralPath $locked -Force) {
            throw 'The removal of a read-only module left something behind.'
        }
        if (-not [System.Environment]::IsPrivilegedProcess) {
            & chmod 000 (Join-Path $hollow 'backend/samba_powershell/cli.py')
            Copy-Item -LiteralPath (Join-Path $module 'backend/samba_ad_backend.py') -Destination (Join-Path $hollow 'backend')
            $closed = Invoke-Script ("Import-Module '$hollow/SambaAD.psd1'; " +
                "Get-ADUser someone -Server '' -ErrorAction SilentlyContinue -ErrorVariable refusal; " +
                '"$($refusal.Count) $($refusal[0].FullyQualifiedErrorId) $($refusal[0])"')
            & chmod 644 (Join-Path $hollow 'backend/samba_powershell/cli.py')
            if ($closed.Output -notmatch '^1 SambaAD\.BackendUnavailable.*cli\.py.*is missing or cannot be read') {
                throw "A backend the caller cannot read answered: $($closed.Output)"
            }
        }
    }

    # The interpreter search Windows needs, exercised here with stand-ins: a
    # python.exe that runs nothing, as the Microsoft Store's does, is passed
    # over for the launcher, and when nothing runs the module says so.
    if (-not $IsWindows) {
        $store = Join-Path $work 'store'
        $launcher = Join-Path $work 'launcher'
        $null = New-Item -ItemType Directory -Force -Path $store, $launcher
        Set-Content -LiteralPath (Join-Path $store 'python.exe') -Value "#!/bin/sh`necho 'Python was not found' >&2`nexit 9"
        Set-Content -LiteralPath (Join-Path $launcher 'py.exe') -Value "#!/bin/sh`n[ `"`$1`" = -3 ] && shift`nexec /usr/bin/python3 `"`$@`""
        foreach ($file in (Join-Path $store 'python.exe'), (Join-Path $launcher 'py.exe')) {
            [System.IO.File]::SetUnixFileMode($file, [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute')
        }
        $dead = Join-Path $work 'dead'
        $null = New-Item -ItemType Directory -Force -Path $dead
        Set-Content -LiteralPath (Join-Path $dead 'python.exe') -Value "#!/nonexistent/interpreter`n"
        [System.IO.File]::SetUnixFileMode((Join-Path $dead 'python.exe'), [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute')
        $manifest = Join-Path $module 'SambaAD.psd1'
        $separator = [System.IO.Path]::PathSeparator
        $found = Invoke-Script $search -Environment @{
            SAMBAAD_TEST_MANIFEST = $manifest
            PATH = "$dead$separator$store$separator$launcher"
        }
        $lines = @($found.Output -split "`n")
        if ($lines[0] -ne "$(Join-Path $launcher 'py.exe') -3" -or
                $lines[1] -notmatch '^SambaAD\.(ServerRequired|ClientUnavailable)' -or
                $lines[2] -ne 'records: 1') {
            throw "The interpreter search did not pass over a python.exe that runs nothing: $($found.Output)"
        }
        $none = Invoke-Script $search -Environment @{
            SAMBAAD_TEST_MANIFEST = $manifest
            PATH = "$dead$separator$store"
        }
        if ($none.Output -notmatch 'SambaAD\.BackendUnavailable.*No Python 3\.11 or later was found' -or
                $none.Output -notmatch 'records: 1') {
            throw "The interpreter search found no Python and answered: $($none.Output)"
        }
        $real = Join-Path $work 'real'
        $null = New-Item -ItemType Directory -Force -Path $real
        Set-Content -LiteralPath (Join-Path $real 'python.exe') -Value "#!/bin/sh`nexec /usr/bin/python3 `"`$@`""
        [System.IO.File]::SetUnixFileMode((Join-Path $real 'python.exe'), [System.IO.UnixFileMode]'UserRead, UserWrite, UserExecute')
        $plain = Invoke-Script $search -Environment @{
            SAMBAAD_TEST_MANIFEST = $manifest
            PATH = "$store$([System.IO.Path]::PathSeparator)$real$([System.IO.Path]::PathSeparator)$launcher"
        }
        $lines = @($plain.Output -split "`n")
        if ($lines[0] -ne "$(Join-Path $real 'python.exe') -B" -or
                $lines[1] -notmatch '^SambaAD\.(ServerRequired|ClientUnavailable)') {
            throw "The interpreter search did not take the first python.exe that runs: $($plain.Output)"
        }
    }

    Assert-Installed (Invoke-Installer '-Destination', $first, '-Uninstall') 'The removal'
    if (Test-Path -LiteralPath $module) { throw 'The removal left the module.' }
    Assert-Installed (Invoke-Installer '-Destination', $first, '-Uninstall') 'A second removal'
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $first '.SambaAD.new')
    Assert-Installed (Invoke-Installer '-Destination', $first, '-Uninstall') 'The removal of what an interrupted installation left'
    Assert-NoLeftover $first
    Write-Output 'Installer tests passed.'
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Ignore
}
