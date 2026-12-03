# The acceptance boundary: the module against a real Samba domain controller
# through its Active Directory Web Services, with a Kerberos ticket obtained
# beforehand. Nothing is written to the directory. tests/README.md says how
# to run it.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Server,

    [Parameter(Mandatory)]
    [string]$SamAccountName,

    [Parameter(Mandatory)]
    [string]$ComputerName,

    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
$script:failures = [System.Collections.Generic.List[string]]::new()
$script:checks = 0

# Records one check, and keeps going so one run reports every failure.
function Assert-Live {
    param([string]$Name, $Condition, [string]$Detail = '')
    $script:checks++
    if ($Condition -isnot [bool] -or -not $Condition) {
        $script:failures.Add("$Name $Detail")
    }
}

# Runs one read that must fail and checks the exception type it stops with.
function Assert-Refused {
    param([string]$Name, [scriptblock]$Read, [string]$ExceptionType, [string]$Text = '')
    $record = $null
    try { & $Read | Out-Null } catch { $record = $_ }
    Assert-Live $Name ($null -ne $record -and $record.Exception.GetType().Name -eq $ExceptionType -and
        $record.FullyQualifiedErrorId -like 'ActiveDirectoryCmdlet:*' -and "$record" -like "*$Text*") "got: $($record.Exception.GetType().Name) $record"
}

Import-Module $ModulePath -Force
Remove-Item Env:SAMBA_AD_SERVER -ErrorAction Ignore

$root = Get-ADRootDSE -Server $Server
$domain = $root.defaultNamingContext
Assert-Live 'RootDSE naming context' ($domain -like 'DC=*')
Assert-Live 'RootDSE typed time' ($root.currentTime -is [datetime])
Assert-Live 'RootDSE lists' (@($root.namingContexts).Count -ge 3)

$user = Get-ADUser $SamAccountName -Server $Server
$dn = $user.DistinguishedName
Assert-Live 'user type' ($user -is [SambaAD.Management.ADUser] -and $user.PSObject.TypeNames -contains 'Microsoft.ActiveDirectory.Management.ADUser')
Assert-Live 'user default set' ((@($user.PropertyNames) -join ',') -eq 'DistinguishedName,Enabled,GivenName,Name,ObjectClass,ObjectGUID,SamAccountName,SID,Surname,UserPrincipalName') "got $($user.PropertyNames -join ',')"
Assert-Live 'user SID' ($user.SID -is [SambaAD.Management.SecurityIdentifier] -and $user.SID.Value -match '^S-1-5-21-')
Assert-Live 'user GUID' ($user.ObjectGUID -is [guid])
Assert-Live 'user Enabled' ($user.Enabled -is [bool])
Assert-Live 'user as text' ("$user" -eq $dn)
Assert-Live 'by DN' ((Get-ADUser $dn -Server $Server).ObjectGUID -eq $user.ObjectGUID)
Assert-Live 'by SID' ((Get-ADUser $user.SID -Server $Server).DistinguishedName -eq $dn)
Assert-Live 'by SID text' ((Get-ADUser $user.SID.Value -Server $Server).DistinguishedName -eq $dn)
Assert-Live 'by GUID' ((Get-ADUser $user.ObjectGUID -Server $Server).DistinguishedName -eq $dn)
Assert-Live 'by pipeline' (($user | Get-ADUser -Server $Server).DistinguishedName -eq $dn)
Assert-Live 'into Get-ADObject' (($user | Get-ADObject -Server $Server).ObjectClass -eq 'user')
$env:SAMBA_AD_SERVER = $Server
Assert-Live 'server from the environment' ((Get-ADUser $SamAccountName).DistinguishedName -eq $dn)
Remove-Item Env:SAMBA_AD_SERVER
$PSDefaultParameterValues['*-AD*:Server'] = $Server
Assert-Live 'server from default parameter values' ((Get-ADUser $SamAccountName).DistinguishedName -eq $dn)
$PSDefaultParameterValues.Remove('*-AD*:Server')

$typed = Get-ADUser $SamAccountName -Server $Server -Properties memberOf, whenCreated, PasswordLastSet, EmailAddress, logonCount
Assert-Live 'whenCreated type' ($typed.whenCreated -is [datetime])
Assert-Live 'PasswordLastSet type' ($null -eq $typed.PasswordLastSet -or $typed.PasswordLastSet -is [datetime])
Assert-Live 'extended name present' ($typed.PSObject.Properties.Name -contains 'EmailAddress')
Assert-Live 'memberOf list' (@($typed.MemberOf).Count -ge 1)
$whole = Get-ADUser $SamAccountName -Server $Server -Properties *
Assert-Live 'wildcard' ($whole.PropertyCount -gt 40 -and $whole.PropertyNames -contains 'uSNCreated') "got $($whole.PropertyCount)"

$all = @(Get-ADUser -Filter * -Server $Server)
Assert-Live 'filter all users' ($all.Count -ge 2 -and $all.DistinguishedName -contains $dn)
$enabled = @(Get-ADUser -Filter 'Enabled -eq $true' -Server $Server)
Assert-Live 'filter on Enabled' ($enabled.Count -ge 1 -and @($enabled | Where-Object { -not $_.Enabled }).Count -eq 0)
$prefix = $SamAccountName.Substring(0, 3)
Assert-Live 'filter -like' (@(Get-ADUser -Filter "SamAccountName -like '$prefix*'" -Server $Server).SamAccountName -contains $SamAccountName)
Assert-Live 'filter with a variable' (@(Get-ADUser -Filter 'SamAccountName -eq $SamAccountName' -Server $Server).Count -eq 1)
Assert-Live 'LDAP filter' (@(Get-ADUser -LDAPFilter "(sAMAccountName=$SamAccountName)" -Server $Server).Count -eq 1)
Assert-Live 'page size 1' (@(Get-ADUser -Filter * -ResultPageSize 1 -Server $Server).Count -eq $all.Count)
Assert-Live 'result set size' (@(Get-ADUser -Filter * -ResultSetSize 1 -Server $Server).Count -eq 1)
Assert-Live 'search base and scope' (@(Get-ADObject -Filter * -SearchBase $domain -SearchScope Base -Server $Server).Count -eq 1)

$group = Get-ADGroup 'Domain Admins' -Server $Server -Properties member
Assert-Live 'group type' ($group -is [SambaAD.Management.ADGroup])
Assert-Live 'group scope' ($group.GroupScope -eq [SambaAD.Management.ADGroupScope]::Global)
Assert-Live 'group category' ($group.GroupCategory -eq 'Security')
Assert-Live 'group builtin SID' ((Get-ADGroup 'S-1-5-32-544' -Server $Server).Name -eq 'Administrators')
Assert-Live 'universal groups' (@(Get-ADGroup -Filter 'GroupScope -eq "Universal"' -Server $Server).Count -ge 1)

$computer = Get-ADComputer $ComputerName -Server $Server
Assert-Live 'computer type' ($computer -is [SambaAD.Management.ADComputer])
Assert-Live 'computer with dollar' ((Get-ADComputer "$ComputerName`$" -Server $Server).ObjectGUID -eq $computer.ObjectGUID)
Assert-Live 'organizational unit' (@(Get-ADOrganizationalUnit -Filter * -Server $Server).Count -ge 1)
Assert-Live 'domain root' ((Get-ADObject $domain -Server $Server).ObjectClass -eq 'domainDNS')
Assert-Live 'configuration object' ((Get-ADObject "CN=Partitions,$($root.configurationNamingContext)" -Server $Server).ObjectClass -eq 'crossRefContainer')

Assert-Refused 'missing name' { Get-ADUser 'nobody-here' -Server $Server } 'ADIdentityNotFoundException' "Cannot find an object with identity: 'nobody-here'"
Assert-Refused 'missing DN' { Get-ADUser "CN=Nobody Here,CN=Users,$domain" -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'wrong class' { Get-ADUser "CN=Domain Admins,CN=Users,$domain" -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'unknown host' { Get-ADUser $SamAccountName -Server 'no-such-host.invalid' } 'ADServerDownException' 'Unable to contact the server'
Assert-Refused 'not yet implemented' { Set-ADUser $SamAccountName -Description 'x' -Server $Server } 'NotImplementedException' 'Set-ADUser'
Assert-Refused 'not possible on Samba' { Test-ADServiceAccount 'x' -Server $Server } 'ADNotSupportedException'
$none = $null
try { Get-ADUser $SamAccountName } catch { $none = $_ }
Assert-Live 'no server' ($none.FullyQualifiedErrorId -like 'ActiveDirectoryCmdlet:SambaAD.ServerRequired*') "got $($none.FullyQualifiedErrorId)"

if ($script:failures.Count -gt 0) {
    $script:failures | ForEach-Object { Write-Output "FAILED: $_" }
    throw "$($script:failures.Count) of $script:checks live checks failed."
}
Write-Output "All $script:checks live checks passed."
