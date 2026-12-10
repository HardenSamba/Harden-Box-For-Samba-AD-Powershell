# Publishes the module to a throwaway local repository and installs it from
# there the two ways the gallery is used, Install-PSResource and Install-Module,
# in a throwaway home, so what is proved is what an installation from the gallery
# leaves: a folder that imports and answers with no package. Run it where
# PowerShell is, from a checkout where tools/build_module.sh built the module.
[CmdletBinding()]
param(
    [Parameter()]
    [string]$Server,

    [Parameter()]
    [string]$SamAccountName
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$work = Join-Path ([System.IO.Path]::GetTempPath()) ('sambaad-gallery-' + [guid]::NewGuid().ToString('N'))
$feed = Join-Path $work 'feed'
$stage = Join-Path $work 'stage/SambaAD'
$null = New-Item -ItemType Directory -Force -Path $feed

# Runs a script in a fresh pwsh with its own home, so its module path is empty.
function Invoke-InHome {
    param([string]$HomeName, [string]$Script)
    $homeDirectory = Join-Path $work $HomeName
    $null = New-Item -ItemType Directory -Force -Path $homeDirectory
    $savedHome = $env:HOME
    try {
        $env:HOME = $homeDirectory
        Remove-Item Env:XDG_DATA_HOME, Env:XDG_CONFIG_HOME, Env:XDG_CACHE_HOME -ErrorAction Ignore
        $output = & pwsh -NoProfile -NonInteractive -Command $Script 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "In $HomeName, exit $LASTEXITCODE`: $($output -join "`n")"
        }
        return $output
    } finally {
        $env:HOME = $savedHome
    }
}

# What every installation must then do, whichever command installed it: find the
# module under the home and give the first refusal of a read with no server,
# or a real read when a domain was named.
$check = @"
`$ErrorActionPreference = 'Stop'
Remove-Item Env:SAMBA_AD_SERVER -ErrorAction Ignore
Import-Module SambaAD
`$module = Get-Module SambaAD
if (-not `$module.ModuleBase.StartsWith(`$HOME)) { throw "Imported from `$(`$module.ModuleBase)" }
if (-not (Test-Path (Join-Path `$module.ModuleBase 'SambaAD.dll'))) { throw 'No compiled cmdlets inside the module' }
if ((Get-Command Get-ADUser).Source -ne 'SambaAD') { throw 'Get-ADUser is not from SambaAD' }
if (-not @((Get-Help Set-ADGroup -Examples).examples.example).Count) { throw 'Get-Help Set-ADGroup -Examples shows no example' }
if (-not (Test-Path (Join-Path `$module.ModuleBase 'NOTICE'))) { throw 'No NOTICE inside the module' }
try {
    Get-ADUser someone -ErrorAction Stop
    throw 'A read with no server did not fail'
} catch {
    if (`$_.FullyQualifiedErrorId -notlike 'ActiveDirectoryCmdlet:SambaAD.ServerRequired*') { throw "Unexpected: `$(`$_.FullyQualifiedErrorId) `$_" }
}
if ('$Server') {
    `$user = Get-ADUser '$SamAccountName' -Server '$Server'
    if (`$user.SamAccountName -ne '$SamAccountName') { throw 'The live read returned the wrong object' }
}
Write-Output "ok `$(`$module.ModuleBase)"
"@

try {
    & sh (Join-Path $repoRoot 'tools/build_gallery_module.sh') $stage | Out-Null
    Register-PSResourceRepository -Name SambaADFeed -Uri $feed -Trusted -ErrorAction Stop
    Publish-PSResource -Path $stage -Repository SambaADFeed -ErrorAction Stop
    if (-not (Get-ChildItem -LiteralPath $feed -Filter 'SambaAD.*.nupkg')) {
        throw 'Publishing left no package in the feed.'
    }
    Invoke-InHome 'psresource' @"
Register-PSResourceRepository -Name SambaADFeed -Uri '$feed' -Trusted -ErrorAction Stop
Install-PSResource -Name SambaAD -Repository SambaADFeed -Scope CurrentUser -TrustRepository -ErrorAction Stop
$check
"@
    Invoke-InHome 'installmodule' @"
Register-PSRepository -Name SambaADFeed -SourceLocation '$feed' -InstallationPolicy Trusted -ErrorAction Stop
Install-Module -Name SambaAD -Repository SambaADFeed -Scope CurrentUser -Force -ErrorAction Stop
$check
"@
    Write-Output 'Gallery installation tests passed.'
} finally {
    Unregister-PSResourceRepository -Name SambaADFeed -ErrorAction Ignore
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Ignore
}
