# Runs Install-SambaAD.ps1 into throwaway directories and checks what it leaves:
# a standalone SambaAD folder that a fresh pwsh imports and whose own backend
# answers, with no package, no execute bit and no server to reach. It also checks
# that the installer is idempotent, installs from a staged folder, refuses what
# it must not replace, and removes what it installed. It runs unprivileged, on
# Windows as on Linux, wherever PowerShell and Python are.
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$installer = Join-Path $repoRoot 'Install-SambaAD.ps1'
$pwsh = (Get-Process -Id $PID).Path
$work = Join-Path ([System.IO.Path]::GetTempPath()) ('sambaad-install-' + [guid]::NewGuid().ToString('N'))
$first = Join-Path $work 'first'
$second = Join-Path $work 'second'

# Runs the installer in a fresh pwsh and returns its exit code and output.
function Invoke-Installer {
    param([string[]]$Arguments)
    $output = & $pwsh -NoProfile -NonInteractive -File $installer @Arguments 2>&1
    return @{ ExitCode = $LASTEXITCODE; Output = ($output -join "`n") }
}

# Fails the test unless the installer succeeded.
function Assert-Installed {
    param([hashtable]$Run, [string]$What)
    if ($Run.ExitCode -ne 0) {
        throw "$What failed with exit $($Run.ExitCode): $($Run.Output)"
    }
}

# What a fresh session must find in an installed folder: the module imports from
# there, its cmdlets resolve, and the bundled backend gives the first refusal.
$check = @'
param([string]$Module)
$ErrorActionPreference = 'Stop'
Remove-Item Env:SAMBA_POWERSHELL_BACKEND, Env:SAMBA_AD_SERVER -ErrorAction Ignore
Import-Module $Module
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

try {
    $null = New-Item -ItemType Directory -Force -Path $work
    $checkScript = Join-Path $work 'check.ps1'
    Set-Content -LiteralPath $checkScript -Value $check

    Assert-Installed (Invoke-Installer '-Destination', $first) 'The first installation'
    Assert-Installed (Invoke-Installer '-Destination', $first) 'The second installation over the first'
    $module = Join-Path $first 'SambaAD'
    foreach ($file in 'SambaAD.psd1', 'SambaAD.psm1', 'SambaAD.Format.ps1xml',
            'backend/samba_ad_backend.py', 'backend/samba_powershell/cli.py') {
        if (-not (Test-Path -LiteralPath (Join-Path $module $file) -PathType Leaf)) {
            throw "The installed module lacks $file."
        }
    }
    if (Get-ChildItem -LiteralPath $module -Recurse -Force -Filter '__pycache__') {
        throw 'The installed module holds byte-compiled Python.'
    }
    if (Test-Path -LiteralPath (Join-Path $first '.SambaAD.new')) {
        throw 'The installer left its staging folder behind.'
    }
    if (-not $IsWindows) {
        $psm1 = [System.IO.File]::GetUnixFileMode((Join-Path $module 'SambaAD.psm1'))
        $folder = [System.IO.File]::GetUnixFileMode((Join-Path $module 'backend'))
        if ([int]$psm1 -ne 0x1A4 -or [int]$folder -ne 0x1ED) {
            throw "Modes are $psm1 and $folder, not 0644 and 0755."
        }
    }
    & $pwsh -NoProfile -NonInteractive -File $checkScript -Module $module
    if ($LASTEXITCODE -ne 0) { throw 'The installed module failed its check.' }

    Assert-Installed (Invoke-Installer '-Destination', $second, '-Source', $module) 'Installing from a staged folder'
    & $pwsh -NoProfile -NonInteractive -File $checkScript -Module (Join-Path $second 'SambaAD')
    if ($LASTEXITCODE -ne 0) { throw 'The module installed from a staged folder failed its check.' }

    $foreign = Join-Path $work 'foreign'
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $foreign 'SambaAD')
    Set-Content -LiteralPath (Join-Path $foreign 'SambaAD/keep.txt') -Value 'not a module'
    foreach ($arguments in @('-Destination', $foreign), @('-Destination', $foreign, '-Uninstall')) {
        $refused = Invoke-Installer $arguments
        if ($refused.ExitCode -eq 0 -or $refused.Output -notmatch 'is not a SambaAD module') {
            throw "The installer did not refuse a foreign folder: $($refused.Output)"
        }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $foreign 'SambaAD/keep.txt'))) {
        throw 'The installer touched a folder that is not a SambaAD module.'
    }
    $bad = Invoke-Installer '-Destination', (Join-Path $work 'third'), '-Source', $foreign
    if ($bad.ExitCode -eq 0 -or $bad.Output -notmatch 'not a standalone SambaAD module') {
        throw "The installer accepted a source that is not a module: $($bad.Output)"
    }

    Assert-Installed (Invoke-Installer '-Destination', $first, '-Uninstall') 'The removal'
    if (Test-Path -LiteralPath $module) { throw 'The removal left the module.' }
    Assert-Installed (Invoke-Installer '-Destination', $first, '-Uninstall') 'A second removal'
    Write-Output 'Installer tests passed.'
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Ignore
}
