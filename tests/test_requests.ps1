# Checks offline the request bodies the module sends for the Recycle Bin: the
# ChangeOptionalFeature request of Enable- and Disable-ADOptionalFeature, the
# Put of Restore-ADObject, the LDAP controls of -IncludeDeletedObjects on a
# Pull and on the Delete of Remove-ADObject; then that those cmdlets ask for a
# server before anything else, that Restore-ADObject leaves isRecycled to the
# directory, and that only enabling a feature asks for confirmation by default.
#
#   pwsh -NoProfile -File tests/test_requests.ps1 [-ModulePath <SambaAD.psd1>]
[CmdletBinding()]
param(
    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath -Force
$failures = [System.Collections.Generic.List[string]]::new()
$checks = 0

$ns = @{
    ca = 'http://schemas.microsoft.com/2008/1/ActiveDirectory/CustomActions'
    da = 'http://schemas.microsoft.com/2006/11/IdentityManagement/DirectoryAccess'
    ad = 'http://schemas.microsoft.com/2008/1/ActiveDirectory'
    wsen = 'http://schemas.xmlsoap.org/ws/2004/09/enumeration'
}
$client = [SambaAD.Transport.DirectoryClient]

# Records a failure unless the two values are the same text.
function Check([string]$What, $Got, $Expected) {
    $script:checks++
    if ([string]$Got -cne [string]$Expected) { $failures.Add("${What}: got '$Got', expected '$Expected'") }
}

# Parses a body built by the client as an XML document.
function Read-Body($Element) {
    $document = [System.Xml.XmlDocument]::new()
    $document.LoadXml($Element.ToString())
    $manager = [System.Xml.XmlNamespaceManager]::new($document.NameTable)
    foreach ($pair in $ns.GetEnumerator()) { $manager.AddNamespace($pair.Key, $pair.Value) }
    [pscustomobject]@{ Root = $document.DocumentElement; Ns = $manager }
}

# ChangeOptionalFeature, MS-ADCAP 3.4.4.1: three elements of the custom
# actions namespace, in the order of the schema, the GUID without braces.
$partitions = 'CN=Partitions,CN=Configuration,DC=fabrikam,DC=com'
$recycleBin = [guid]'766ddcd8-acd0-445e-f3b9-a7f9b6744f2a'
foreach ($enable in $true, $false) {
    $body = Read-Body ($client::ChangeOptionalFeatureRequest($partitions, $enable, $recycleBin))
    Check "ChangeOptionalFeature($enable) root" "{$($body.Root.NamespaceURI)}$($body.Root.LocalName)" "{$($ns.ca)}ChangeOptionalFeatureRequest"
    $children = @($body.Root.ChildNodes | ForEach-Object { "{$($_.NamespaceURI)}$($_.LocalName)=$($_.InnerText)" })
    $expected = @(
        "{$($ns.ca)}DistinguishedName=$partitions",
        "{$($ns.ca)}Enable=$(if ($enable) { 'true' } else { 'false' })",
        "{$($ns.ca)}FeatureId=766ddcd8-acd0-445e-f3b9-a7f9b6744f2a")
    Check "ChangeOptionalFeature($enable) elements" ($children -join ' | ') ($expected -join ' | ')
}

# The Put of a restore: isDeleted removed, the relative name and the parent
# replaced, and the Show Deleted control.
$body = Read-Body ($client::RestoreRequest('CN=Kim Abercrombie', 'OU=Finance,DC=fabrikam,DC=com'))
Check 'Restore root' "{$($body.Root.NamespaceURI)}$($body.Root.LocalName)" "{$($ns.da)}ModifyRequest"
Check 'Restore dialect' $body.Root.GetAttribute('Dialect') 'http://schemas.microsoft.com/2008/1/ActiveDirectory/Dialect/XPath-Level-1'
$changes = @($body.Root.SelectNodes('da:Change', $body.Ns) | ForEach-Object {
    $values = @($_.SelectNodes('da:AttributeValue/ad:value', $body.Ns) | ForEach-Object { $_.InnerText })
    "$($_.GetAttribute('Operation')) $($_.SelectSingleNode('da:AttributeType', $body.Ns).InnerText) [$($values -join ';')]"
})
Check 'Restore changes' ($changes -join ' | ') (@(
    'delete addata:isDeleted []',
    'replace ad:relativeDistinguishedName [CN=Kim Abercrombie]',
    'replace ad:container-hierarchy-parent [OU=Finance,DC=fabrikam,DC=com]') -join ' | ')
$controls = @($body.Root.SelectNodes('ad:controls/ad:control', $body.Ns) | ForEach-Object { "$($_.GetAttribute('type'))/$($_.GetAttribute('criticality'))" })
Check 'Restore controls' ($controls -join ' ') '1.2.840.113556.1.4.417/true'

# A Pull carries the controls of its search after MaxElements; without
# controls it carries none.
$shown = [string[]]@('1.2.840.113556.1.4.417', '1.2.840.113556.1.4.2065')
$body = Read-Body ($client::PullRequest('urn:uuid:context-1', 256, $shown))
$children = @($body.Root.ChildNodes | ForEach-Object { $_.LocalName })
Check 'Pull elements' ($children -join ' ') 'EnumerationContext MaxElements controls'
$controls = @($body.Root.SelectNodes('ad:controls/ad:control', $body.Ns) | ForEach-Object { "$($_.GetAttribute('type'))/$($_.GetAttribute('criticality'))" })
# Show Deleted critical; Show Deactivated Links not, which a stock Samba
# refuses critical.
Check 'Pull controls' ($controls -join ' ') '1.2.840.113556.1.4.417/true 1.2.840.113556.1.4.2065/false'
$body = Read-Body ($client::PullRequest('urn:uuid:context-1', 256, $null))
Check 'Pull without controls' (@($body.Root.ChildNodes | ForEach-Object { $_.LocalName }) -join ' ') 'EnumerationContext MaxElements'
Check 'No controls element' ($null -eq $client::Controls([string[]]@())) $true

# The body of a Delete: nothing, the tree-delete control, or the controls of
# -IncludeDeletedObjects followed by tree delete with -Recursive.
function Delete-Controls([bool]$Tree, [string[]]$Controls) {
    $element = $client::DeleteRequest($Tree, $Controls)
    if ($null -eq $element) { return '<none>' }
    $body = Read-Body $element
    Check "Delete($Tree) root" "{$($body.Root.NamespaceURI)}$($body.Root.LocalName)" "{$($ns.ad)}controls"
    @($body.Root.SelectNodes('ad:control', $body.Ns) | ForEach-Object { "$($_.GetAttribute('type'))/$($_.GetAttribute('criticality'))" }) -join ' '
}
Check 'Delete' (Delete-Controls $false $null) '<none>'
Check 'Delete -Recursive' (Delete-Controls $true $null) '1.2.840.113556.1.4.805/true'
Check 'Delete -IncludeDeletedObjects' (Delete-Controls $false $shown) '1.2.840.113556.1.4.417/true 1.2.840.113556.1.4.2065/false'
Check 'Delete -IncludeDeletedObjects -Recursive' (Delete-Controls $true $shown) '1.2.840.113556.1.4.417/true 1.2.840.113556.1.4.2065/false 1.2.840.113556.1.4.805/true'

# Remove-ADObject -IncludeDeletedObjects reads and deletes with the controls,
# and is no longer refused as unsupported.
$flags = [System.Reflection.BindingFlags]'Instance, NonPublic, Public'
$remove = [SambaAD.Commands.RemoveADObjectCommand]::new()
$readControls = [SambaAD.Commands.RemoveADObjectCommand].GetProperty('ReadControls', $flags)
Check 'Remove-ADObject read controls' ($null -eq $readControls.GetValue($remove)) $true
$remove.IncludeDeletedObjects = $true
Check 'Remove-ADObject -IncludeDeletedObjects read controls' (@($readControls.GetValue($remove)) -join ' ') '1.2.840.113556.1.4.417 1.2.840.113556.1.4.2065'

# Restore-ADObject does not refuse an object for isRecycled, which Samba sets
# on every tombstone made while the Recycle Bin is disabled: the directory
# refuses a recycled object once the Recycle Bin is enabled.
$source = Get-Content -Raw (Join-Path (Split-Path -Parent $PSScriptRoot) 'csharp/SambaAD/Cmdlets/RecycleBinCmdlets.cs')
$restore = $source.Substring($source.IndexOf('public sealed partial class RestoreADObjectCommand'))
Check 'Restore-ADObject reads isRecycled' ($restore -match '"isRecycled"') $false

# The cmdlets ask for a server before anything else, as every cmdlet does.
$saved = $env:SAMBA_AD_SERVER
$env:SAMBA_AD_SERVER = $null
try {
    $calls = [ordered]@{
        'Enable-ADOptionalFeature' = { Enable-ADOptionalFeature 'Recycle Bin Feature' -Scope ForestOrConfigurationSet -Target 'fabrikam.com' -Confirm:$false }
        'Disable-ADOptionalFeature' = { Disable-ADOptionalFeature 'Recycle Bin Feature' -Scope ForestOrConfigurationSet -Target 'fabrikam.com' -Confirm:$false }
        'Restore-ADObject' = { Restore-ADObject -Identity '613dc90a-2afd-49fb-8bd8-eac48c6ab59f' }
        'Get-ADObject -IncludeDeletedObjects' = { Get-ADObject -Filter * -IncludeDeletedObjects }
        'Remove-ADObject -IncludeDeletedObjects' = { Remove-ADObject -Identity '613dc90a-2afd-49fb-8bd8-eac48c6ab59f' -IncludeDeletedObjects -Confirm:$false }
    }
    foreach ($call in $calls.GetEnumerator()) {
        $id = $null
        try { & $call.Value | Out-Null } catch { $id = $_.FullyQualifiedErrorId }
        Check "$($call.Key) without a server" ($id -like 'ActiveDirectoryCmdlet:SambaAD.ServerRequired*') $true
    }
} finally {
    $env:SAMBA_AD_SERVER = $saved
}

# Only enabling a feature, which may not be undone, asks for confirmation by default.
$impacts = [ordered]@{ 'Enable-ADOptionalFeature' = 'High'; 'Disable-ADOptionalFeature' = 'Medium'; 'Restore-ADObject' = 'Medium' }
foreach ($impact in $impacts.GetEnumerator()) {
    $attribute = (Get-Command $impact.Key).ImplementingType.GetCustomAttributes([System.Management.Automation.CmdletAttribute], $true)[0]
    Check "$($impact.Key) ConfirmImpact" $attribute.ConfirmImpact $impact.Value
}

if ($failures.Count) {
    $failures | ForEach-Object { Write-Output "FAILED: $_" }
    throw "$($failures.Count) request checks failed."
}
Write-Output "Request tests passed: $checks checks."
