param(
    [Parameter(Mandatory)]
    [string]$ModuleBase,

    [Parameter(Mandatory)]
    [string]$ExpectedErrorId
)

# Run in a fresh pwsh, with no Import-Module: the cmdlets must complete their
# parameter names before anything loaded the module, resolve from the installed
# module alone, be listed where the installation put them, show their help, and
# reach the module, whose read with no server stops before contacting anything.
$ErrorActionPreference = 'Stop'

if (Get-Module -Name SambaAD) {
    throw 'SambaAD was already imported; the session is not fresh.'
}
$completion = TabExpansion2 -inputScript 'Get-ADUser -' -cursorColumn 12
$offered = @($completion.CompletionMatches.CompletionText)
foreach ($name in '-Identity', '-Server', '-Properties') {
    if ($offered -notcontains $name) {
        throw "Get-ADUser -<Tab> does not offer $name."
    }
}
$command = Get-Command -Name Get-ADUser
if ($command.Source -ne 'SambaAD') {
    throw "Get-ADUser resolved to '$($command.Source)', not to SambaAD."
}
$listed = @(Get-Module -ListAvailable -Name SambaAD)
if ($listed.Count -ne 1 -or $listed[0].ModuleBase -ne $ModuleBase) {
    throw "Get-Module -ListAvailable SambaAD lists '$($listed.ModuleBase -join "', '")', not '$ModuleBase'."
}
$help = Get-Help -Name Set-ADGroup -Examples
if ($help -isnot [System.Management.Automation.PSObject] -or -not $help.PSObject.Properties['examples'] -or
    -not @($help.examples.example).Count) {
    throw 'Get-Help Set-ADGroup -Examples shows no example: the help of the module is not found.'
}
if (-not (Test-Path -LiteralPath (Join-Path $ModuleBase 'NOTICE') -PathType Leaf)) {
    throw "The module at $ModuleBase has no NOTICE."
}
$failure = $null
try {
    Get-ADUser -Identity 'CN=Nobody,DC=example,DC=com'
} catch {
    $failure = $_
}
if (-not $failure -or $failure.FullyQualifiedErrorId -notlike "$ExpectedErrorId*") {
    throw "The module answered '$($failure.FullyQualifiedErrorId)', not $ExpectedErrorId."
}
Write-Output "SambaAD at ${ModuleBase}: completion, autoload, listing, help and first refusal checked."
