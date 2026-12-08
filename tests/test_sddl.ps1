# Checks the SDDL conversion offline against the cases of sddl_cases.tsv,
# whose bytes and text Samba 4.22 gave: the SDDL text to the binary security
# descriptor, with conditional ACEs, as the authentication policy conditions
# are stored; the bytes back to text; the device-relative expressions refused
# where an AllowedToAuthenticateFrom condition cannot hold them. Then the
# documents of claim types and claims transformation policies.
#
#   pwsh -NoProfile -File tests/test_sddl.ps1 [-ModulePath <SambaAD.psd1>]
[CmdletBinding()]
param(
    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath -Force
$failures = [System.Collections.Generic.List[string]]::new()
$domain = [SambaAD.Management.SecurityIdentifier]::new('S-1-5-21-1000-2000-3000')
$count = 0

foreach ($line in Get-Content (Join-Path $PSScriptRoot 'sddl_cases.tsv')) {
    if ($line.StartsWith('#') -or $line.Length -eq 0) { continue }
    $sddl, $status, $hex, $text, $deviceStatus = $line -split "`t"
    $count++
    try {
        $bytes = [SambaAD.Data.Sddl]::ToBinary($sddl, $domain, $true)
        $mine = 'OK'
    } catch {
        $mine = 'ERR'
    }
    if ($mine -ne $status) { $failures.Add("$sddl : converted $mine, Samba gives $status"); continue }
    if ($status -eq 'OK') {
        $got = [Convert]::ToHexString($bytes).ToLowerInvariant()
        if ($got -ne $hex) { $failures.Add("$sddl : bytes $got, Samba gives $hex") }
        $back = [SambaAD.Data.Sddl]::ToText([Convert]::FromHexString($hex), $domain)
        if ($back -ne $text) { $failures.Add("$sddl : text '$back', Samba gives '$text'") }
    }
    try {
        $null = [SambaAD.Data.Sddl]::ToBinary($sddl, $domain, $false)
        $mine = 'OK'
    } catch {
        $mine = 'ERR'
    }
    if ($mine -ne $deviceStatus) { $failures.Add("$sddl : without device expressions converted $mine, Samba gives $deviceStatus") }
}

# The error names the SDDL and the position, as Samba's does.
try {
    $null = [SambaAD.Data.Sddl]::ToBinary('D:(A;;KA;;;WD)', $domain, $true)
    $failures.Add('D:(A;;KA;;;WD) was converted')
} catch {
    $message = $_.Exception.InnerException.Message ?? $_.Exception.Message
    if ($message -ne "Unable to parse SDDL: could not parse access string, at position 6 of 'D:(A;;KA;;;WD)'.") {
        $failures.Add("unexpected error text: $message")
    }
}

# Suggested values: the document samba-tool writes, read back.
$entry = [SambaAD.Management.ADSuggestedValueEntry]::new()
$entry.Value = 'FR'; $entry.DisplayName = 'France'; $entry.Description = 'Country'
$document = [SambaAD.Data.ClaimDocuments]::SuggestedValuesDocument([SambaAD.Management.ADSuggestedValueEntry[]]@($entry))
if ($document -notmatch '^<\?xml version="1.0" encoding="utf-16"\?><PossibleClaimValues ' -or
    $document -notmatch '<StringList><Item><ValueGUID>[0-9a-f-]{36}</ValueGUID><ValueDisplayName>France</ValueDisplayName><ValueDescription>Country</ValueDescription><Value>FR</Value></Item></StringList>') {
    $failures.Add("suggested values document: $document")
}
$read = [SambaAD.Data.ClaimDocuments]::SuggestedValues($document)
if ($read.Count -ne 1 -or $read[0].Value -ne 'FR' -or $read[0].DisplayName -ne 'France' -or $read[0].Description -ne 'Country') {
    $failures.Add('suggested values not read back')
}
if ($null -ne [SambaAD.Data.ClaimDocuments]::SuggestedValuesDocument([SambaAD.Management.ADSuggestedValueEntry[]]@())) {
    $failures.Add('no suggested value should clear the attribute')
}

# Transformation rules: the four forms, and the document they are kept in.
$rules = @{
    'allow' = @([SambaAD.Data.ClaimDocuments]::AllowAllRules(), 'C1:[] => Issue(claim = C1);')
    'deny' = @([SambaAD.Data.ClaimDocuments]::DenyAllRules(), '')
    'allowexcept' = @([SambaAD.Data.ClaimDocuments]::AllowAllExceptRules([string[]]@('ad://ext/a', 'ad://ext/b')),
                      'C1:[Type != "ad://ext/a", Type != "ad://ext/b"] => Issue(claim = C1);')
    'denyexcept' = @([SambaAD.Data.ClaimDocuments]::DenyAllExceptRules([string[]]@('ad://ext/a', 'ad://ext/b')),
                     'C1:[Type == "ad://ext/a"] => Issue(claim = C1); C1:[Type == "ad://ext/b"] => Issue(claim = C1);')
}
foreach ($name in $rules.Keys) {
    if ($rules[$name][0] -cne $rules[$name][1]) { $failures.Add("rules $name : '$($rules[$name][0])'") }
}
$kept = [SambaAD.Data.ClaimDocuments]::TransformationDocument('C1:[] => Issue(claim = C1);')
if ($kept -cne '<ClaimsTransformationPolicy><Rules version="1"><![CDATA[C1:[] => Issue(claim = C1);]]></Rules></ClaimsTransformationPolicy>') {
    $failures.Add("transformation document: $kept")
}
if ([SambaAD.Data.ClaimDocuments]::TransformationRules($kept) -cne 'C1:[] => Issue(claim = C1);') {
    $failures.Add('transformation rules not read back')
}
try {
    $null = [SambaAD.Data.ClaimDocuments]::DenyAllExceptRules([string[]]@('ad://ext/a"b'))
    $failures.Add('a claim type ID holding a double quote was put in a rule')
} catch { }
try {
    $null = [SambaAD.Data.ClaimDocuments]::TransformationDocument('x]]>y')
    $failures.Add("rules holding ']]>' were accepted")
} catch { }

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Host "FAIL: $_" }
    throw "$($failures.Count) SDDL or document test(s) failed."
}
"SDDL and claim document tests passed: $count SDDL cases."
