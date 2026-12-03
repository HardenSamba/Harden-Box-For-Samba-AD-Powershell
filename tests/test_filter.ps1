# Checks the translation of -Filter into LDAP offline: every operator, the
# precedence of -not, -and and -or, $null, escaping, the Windows property
# names of a type and the flag properties, variables read from the caller,
# and the constructs refused with the error each names.
#
#   pwsh -NoProfile -File tests/test_filter.ps1 [-ModulePath <SambaAD.psd1>]
[CmdletBinding()]
param(
    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath -Force
$failures = [System.Collections.Generic.List[string]]::new()
$variables = @{ '$who' = 'alice'; '$limit' = [long]5; '$guid' = [guid]'f81d4fae-7dec-11d0-a765-00a0c91e6bf6' }

# Translates one expression for an object type, reading variables from the table above.
function Convert-Filter([string]$Expression, [string]$Type = 'User') {
    $terms = [SambaAD.Query.FilterTerms]::For([SambaAD.Data.ADTypes]::$Type)
    $resolver = [Func[string, object]] { param($name) $variables[$name] }
    [SambaAD.Query.FilterTranslator]::new($terms, $resolver).Translate($Expression)
}

$cases = [ordered]@{
    "name -eq 'alice'" = '(name=alice)'
    "name -ne 'alice'" = '(!(name=alice))'
    'uidNumber -lt 5' = '(!(uidNumber>=5))'
    'uidNumber -le 5' = '(uidNumber<=5)'
    'uidNumber -gt 5' = '(!(uidNumber<=5))'
    'uidNumber -ge 5' = '(uidNumber>=5)'
    "name -like 'al*'" = '(name=al*)'
    "name -notlike 'al*'" = '(!(name=al*))'
    "name -approx 'alice'" = '(name~=alice)'
    'userAccountControl -band 2' = '(userAccountControl:1.2.840.113556.1.4.803:=2)'
    'userAccountControl -bor 2' = '(userAccountControl:1.2.840.113556.1.4.804:=2)'
    "memberOf -recursivematch 'CN=Team'" = '(memberOf:1.2.840.113556.1.4.1941:=CN=Team)'
    'mail -eq $null' = '(!(mail=*))'
    'mail -ne $null' = '(mail=*)'
    "name -eq 'a' -and mail -eq 'b'" = '(&(name=a)(mail=b))'
    "name -eq 'a' -or mail -eq 'b'" = '(|(name=a)(mail=b))'
    "-not name -eq 'a'" = '(!(name=a))'
    "name -eq 'a' -and -not mail -eq 'b'" = '(&(name=a)(!(mail=b)))'
    "a -eq 1 -or b -eq 2 -and c -eq 3" = '(|(a=1)(&(b=2)(c=3)))'
    "(a -eq 1 -or b -eq 2) -and c -eq 3" = '(&(|(a=1)(b=2))(c=3))'
    "name -eq 'a*b)c('" = '(name=a\2ab\29c\28)'
    "name -like 'a*b)c'" = '(name=a*b\29c)'
    "name -eq '`$null'" = '(name=$null)'
    'name -eq "Jane Doe"' = '(name=Jane Doe)'
    "name -eq 'O''Brien'" = "(name=O'Brien)"
    '*' = '(objectClass=*)'
    'EmailAddress -eq "a@b.c"' = '(mail=a@b.c)'
    'Surname -like "D*"' = '(sn=D*)'
    'SamAccountName -eq $who' = '(sAMAccountName=alice)'
    'logonCount -ge $limit' = '(logonCount>=5)'
    'ObjectGUID -eq $guid' = '(objectGUID=\ae\4f\1d\f8\ec\7d\d0\11\a7\65\00\a0\c9\1e\6b\f6)'
    'Enabled -eq $true' = '(!(userAccountControl:1.2.840.113556.1.4.803:=2))'
    'Enabled -eq $false' = '(userAccountControl:1.2.840.113556.1.4.803:=2)'
    'Enabled -ne $true' = '(userAccountControl:1.2.840.113556.1.4.803:=2)'
    'PasswordNeverExpires -eq $true' = '(userAccountControl:1.2.840.113556.1.4.803:=65536)'
    'Name -like "j*" -and Enabled -eq $true' = '(&(name=j*)(!(userAccountControl:1.2.840.113556.1.4.803:=2)))'
}
foreach ($case in $cases.GetEnumerator()) {
    try {
        $got = Convert-Filter $case.Key
        if ($got -cne $case.Value) { $failures.Add("[$($case.Key)] gave $got, expected $($case.Value)") }
    } catch {
        $failures.Add("[$($case.Key)] failed: $($_.Exception.InnerException.Message)")
    }
}

$groups = [ordered]@{
    'GroupScope -eq "Universal"' = '(groupType:1.2.840.113556.1.4.803:=8)'
    'GroupScope -eq "Global"' = '(groupType:1.2.840.113556.1.4.803:=2)'
    'GroupCategory -eq "Security"' = '(groupType:1.2.840.113556.1.4.803:=2147483648)'
    'GroupCategory -eq "Distribution"' = '(!(groupType:1.2.840.113556.1.4.803:=2147483648))'
}
foreach ($case in $groups.GetEnumerator()) {
    $got = Convert-Filter $case.Key 'Group'
    if ($got -cne $case.Value) { $failures.Add("Group [$($case.Key)] gave $got, expected $($case.Value)") }
}

$refused = [ordered]@{
    "name -foo 'a'" = 'foo'
    'name -eq' = 'a value'
    "(name -eq 'a'" = 'never closed'
    "name -eq 'a" = 'never closed'
    'name -lt $null' = '$null'
    "name -eq 'a' extra" = 'extra'
    "1name -eq 'a'" = '1name'
    'name -eq -and' = '-and'
    '' = 'empty'
}
foreach ($case in $refused.GetEnumerator()) {
    try {
        $got = Convert-Filter $case.Key
        $failures.Add("[$($case.Key)] was accepted as $got")
    } catch {
        $message = $_.Exception.InnerException.Message
        if ($message -notlike "*$($case.Value)*") { $failures.Add("[$($case.Key)] refused with '$message', which does not name '$($case.Value)'") }
    }
}

if ($failures.Count) {
    $failures | ForEach-Object { Write-Output "FAILED: $_" }
    throw "$($failures.Count) filter translations are wrong."
}
Write-Output "Filter translation tests passed: $($cases.Count + $groups.Count + $refused.Count) cases."
