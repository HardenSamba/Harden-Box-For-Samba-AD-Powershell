# The write cmdlets against a real Samba domain controller through its
# Active Directory Web Services, with a Kerberos ticket of an account that may
# create objects. Every write happens under OU=SambaAD-Test, which the test
# creates unprotected at the top of the domain and removes with everything
# under it at the end, whatever happened; the one object that cannot live
# there, a fine-grained password policy, is named SambaAD-Test-PSO and
# removed the same way. The topology objects live in the configuration
# partition: the test's sites, site links, bridges and server are named
# SambaAD-Test-*, its subnets lie in the documentation ranges of RFC 5737
# (192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24), and they are removed the
# same way. The claim types, resource properties and lists, central access
# rules and policies, claims transformation policies, and authentication
# policies and silos of the test live in the Services container of the
# configuration partition, named or displayed as SambaAD-Test-*; only the
# test's own accounts under OU=SambaAD-Test are granted access to a silo or
# assigned one, and they are revoked and unassigned before anything is
# removed. It refuses to run if any of them is already there. No other site,
# subnet, link, server or object of the Services container is written.
# tests/README.md says how to run it.
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$Server,

    # A pause longer than the server keeps an idle session, after which the
    # module must reconnect by itself: 310 for samba-adws 1.0.4 and later at
    # their default, which end a session after 5 minutes. 0, the default, skips that check.
    [int]$IdleSeconds = 0,

    [string]$ModulePath = (Join-Path (Split-Path -Parent $PSScriptRoot) 'build/module/SambaAD/SambaAD.psd1')
)

$ErrorActionPreference = 'Stop'
$script:failures = [System.Collections.Generic.List[string]]::new()
$script:checks = 0

function Assert-Live {
    param([string]$Name, $Condition, [string]$Detail = '')
    $script:checks++
    if ($Condition -isnot [bool] -or -not $Condition) {
        $script:failures.Add("$Name $Detail")
    }
}

# Runs a command that must fail and checks the exception type it stops with.
function Assert-Refused {
    param([string]$Name, [scriptblock]$Command, [string]$ExceptionType, [string]$Text = '')
    $record = $null
    try { & $Command | Out-Null } catch { $record = $_ }
    Assert-Live $Name ($null -ne $record -and $record.Exception.GetType().Name -eq $ExceptionType -and "$record" -like "*$Text*") "got: $($record.Exception.GetType().Name) $record"
}

# A password the domain policy accepts, made for this run.
function New-TestPassword {
    ConvertTo-SecureString ('Sa1!' + [guid]::NewGuid().ToString('N').Substring(0, 16) + 'x#Z') -AsPlainText -Force
}

Import-Module $ModulePath -Force
Remove-Item Env:SAMBA_AD_SERVER -ErrorAction Ignore
$PSDefaultParameterValues['*-AD*:Server'] = $Server

$domain = (Get-ADRootDSE).defaultNamingContext
$find = { Get-ADOrganizationalUnit -LDAPFilter '(ou=SambaAD-Test)' -SearchBase $domain -SearchScope OneLevel }
if (& $find) {
    throw "OU=SambaAD-Test already exists under $domain; remove it before running this test."
}
# Password settings objects live in the domain's Password Settings
# Container, never in an OU: the test's own are named after it.
$findPolicies = { @(Get-ADFineGrainedPasswordPolicy -LDAPFilter '(name=SambaAD-Test-PSO*)') }
if ((& $findPolicies).Count -gt 0) {
    throw "A password policy named SambaAD-Test-PSO* already exists under $domain; remove it before running this test."
}

# The test's own topology objects, in the order they are removed: subnets,
# bridges, site links, servers, then sites.
$sitesDn = "CN=Sites,$((Get-ADRootDSE).configurationNamingContext)"
$findTopology = {
    @(Get-ADObject -LDAPFilter '(&(objectClass=subnet)(|(name=192.0.2.*)(name=198.51.100.*)(name=203.0.113.*)))' -SearchBase "CN=Subnets,$sitesDn" -SearchScope OneLevel) +
    @(Get-ADObject -LDAPFilter '(&(objectClass=siteLinkBridge)(name=SambaAD-Test-*))' -SearchBase $sitesDn) +
    @(Get-ADObject -LDAPFilter '(&(objectClass=siteLink)(name=SambaAD-Test-*))' -SearchBase $sitesDn) +
    @(Get-ADObject -LDAPFilter '(&(objectClass=server)(name=SambaAD-Test-*))' -SearchBase $sitesDn) +
    @(Get-ADObject -LDAPFilter '(&(objectClass=site)(name=SambaAD-Test-*))' -SearchBase $sitesDn -SearchScope OneLevel)
}
if ((& $findTopology).Count -gt 0) {
    throw "A SambaAD-Test-* site, link, bridge or server, or a subnet of the RFC 5737 ranges, already exists under $sitesDn; remove it before running this test."
}

# The test's own objects of the Services container, in the order they are
# removed: silos before the policies they name, policies before rules, lists
# before resource properties, resource properties before the claim types
# they share values with.
$servicesDn = "CN=Services,$((Get-ADRootDSE).configurationNamingContext)"
$findServices = {
    foreach ($class in 'msDS-AuthNPolicySilo', 'msDS-AuthNPolicy', 'msAuthz-CentralAccessPolicy', 'msAuthz-CentralAccessRule',
                       'msDS-ClaimsTransformationPolicyType', 'msDS-ResourcePropertyList', 'msDS-ResourceProperty', 'msDS-ClaimType') {
        @(Get-ADObject -LDAPFilter "(&(objectClass=$class)(|(name=SambaAD-Test-*)(displayName=SambaAD-Test-*)))" -SearchBase $servicesDn -Properties ProtectedFromAccidentalDeletion)
    }
}
if (@(& $findServices).Count -gt 0) {
    throw "A SambaAD-Test-* object already exists under $servicesDn; remove it before running this test."
}

try {
    # Organizational units, and the test OU itself, left unprotected so that
    # its parent, the domain, is not touched.
    $ou = New-ADOrganizationalUnit -Name SambaAD-Test -Path $domain -ProtectedFromAccidentalDeletion $false -Description 'SambaAD write tests' -PassThru
    $base = $ou.DistinguishedName
    Assert-Live 'New-ADOrganizationalUnit PassThru' ($ou -is [SambaAD.Management.ADOrganizationalUnit] -and $base -eq "OU=SambaAD-Test,$domain")
    Assert-Live 'OU not protected when asked' ((Get-ADOrganizationalUnit $base -Properties ProtectedFromAccidentalDeletion).ProtectedFromAccidentalDeletion -eq $false)
    New-ADOrganizationalUnit -Name Sub -Path $base -StreetAddress '1 Test Street' -City Testville
    $sub = "OU=Sub,$base"
    $read = Get-ADOrganizationalUnit $sub -Properties ProtectedFromAccidentalDeletion, street
    Assert-Live 'OU protected by default' ($read.ProtectedFromAccidentalDeletion -eq $true)
    Assert-Live 'OU StreetAddress is street' ($read.street -eq '1 Test Street' -and $read.City -eq 'Testville')
    $descriptor = [SambaAD.Data.SecurityDescriptor]::Parse((Get-ADObject $base -Properties nTSecurityDescriptor).nTSecurityDescriptor)
    Assert-Live 'parent of a protected OU denies child deletion' ($descriptor.DeniesChildDeletion -eq $true)
    Assert-Refused 'protected OU cannot be removed' { Remove-ADOrganizationalUnit $sub -Confirm:$false } 'ADAccessDeniedException' 'Access is denied'
    Set-ADOrganizationalUnit $sub -ProtectedFromAccidentalDeletion $false -Clear l
    $read = Get-ADOrganizationalUnit $sub -Properties ProtectedFromAccidentalDeletion
    Assert-Live 'Set-ADOrganizationalUnit unprotects and clears' ($read.ProtectedFromAccidentalDeletion -eq $false -and $null -eq $read.City)
    New-ADOrganizationalUnit -Name 'WhatIf' -Path $base -WhatIf
    Assert-Live 'New -WhatIf writes nothing' (@(Get-ADOrganizationalUnit -LDAPFilter '(ou=WhatIf)' -SearchBase $base).Count -eq 0)

    # Users: creation, attributes, passwords and account control.
    $user = New-ADUser -Name 'Test, User' -SamAccountName sadtest-user -Path $base -GivenName Test -Surname User -Description 'first' -OfficePhone '+33 1 00' -PassThru
    Assert-Live 'New-ADUser escapes the RDN' ($user.DistinguishedName -eq "CN=Test\, User,$base")
    $read = Get-ADUser sadtest-user -Properties userAccountControl, telephoneNumber, description
    Assert-Live 'New-ADUser disabled, 514' ($read.Enabled -eq $false -and $read.userAccountControl -eq 514)
    Assert-Live 'New-ADUser attributes' ($read.telephoneNumber -eq '+33 1 00' -and $read.description -eq 'first' -and $read.Surname -eq 'User')
    Assert-Refused 'New-ADUser name taken' { New-ADUser -Name 'Other' -SamAccountName sadtest-user -Path $base } 'ADIdentityAlreadyExistsException' 'already exists'

    if ($IdleSeconds -gt 0) {
        # Writes after a pause longer than the server keeps an idle session,
        # on the search, resource and factory endpoints.
        Start-Sleep -Seconds $IdleSeconds
        Set-ADUser sadtest-user -Description 'after a pause'
        New-ADOrganizationalUnit -Name AfterPause -Path $base -ProtectedFromAccidentalDeletion $false
        Assert-Live "writes after $IdleSeconds seconds idle" ((Get-ADUser sadtest-user -Properties description).description -eq 'after a pause' -and
            @(Get-ADOrganizationalUnit -LDAPFilter '(ou=AfterPause)' -SearchBase $base).Count -eq 1)
    }

    Set-ADUser sadtest-user -Title Tester -Description $null -Add @{ otherTelephone = '1', '2' } -Replace @{ info = 'notes' }
    $read = Get-ADUser sadtest-user -Properties title, description, otherTelephone, info
    Assert-Live 'Set-ADUser named and tables' ($read.title -eq 'Tester' -and $null -eq $read.description -and @($read.otherTelephone).Count -eq 2 -and $read.info -eq 'notes')
    Set-ADUser sadtest-user -Remove @{ otherTelephone = '1' } -Clear info
    $read = Get-ADUser sadtest-user -Properties otherTelephone, info
    Assert-Live 'Set-ADUser -Remove and -Clear' ("$($read.otherTelephone)" -eq '2' -and $null -eq $read.info)
    Set-ADUser sadtest-user -Remove @{ otherTelephone = '2' } -Add @{ otherTelephone = '3' }
    Assert-Live 'one attribute removed and added in one write' ("$((Get-ADUser sadtest-user -Properties otherTelephone).otherTelephone)" -eq '3')
    Assert-Refused 'removing a value not held' { Set-ADUser sadtest-user -Remove @{ otherTelephone = '9' } -Add @{ otherTelephone = '4' } } 'ADException' 'does not exist'
    Assert-Live 'refused change left nothing behind' ("$((Get-ADUser sadtest-user -Properties otherTelephone).otherTelephone)" -eq '3')
    Assert-Refused 'unknown attribute' { Set-ADUser sadtest-user -Replace @{ noSuchAttributeHere = 'x' } } 'ArgumentException' 'noSuchAttributeHere'
    $instance = Get-ADUser sadtest-user -Properties AccountExpirationDate
    $instance.AccountExpirationDate = '2031-01-31'
    Set-ADUser -Instance $instance
    Assert-Live '-Instance converts a date given as text' ((Get-ADUser sadtest-user -Properties AccountExpirationDate).AccountExpirationDate -eq [datetime]'2031-01-31')
    Clear-ADAccountExpiration sadtest-user
    New-ADUser -Name 'Blank Office' -SamAccountName sadtest-blank -Path $base -Office ''
    Assert-Live 'an empty string is no value' ($null -eq (Get-ADUser sadtest-blank -Properties physicalDeliveryOfficeName).physicalDeliveryOfficeName)
    $instance = Get-ADUser sadtest-user -Properties Title, Department
    $instance.Title = 'From instance'
    $instance.Department = 'QA'
    Set-ADUser -Instance $instance
    $read = Get-ADUser sadtest-user -Properties title, department
    Assert-Live 'Set-ADUser -Instance writes the changes' ($read.title -eq 'From instance' -and $read.department -eq 'QA')
    Set-ADUser sadtest-user -Manager $user -WhatIf
    Assert-Live 'Set -WhatIf writes nothing' ($null -eq (Get-ADUser sadtest-user -Properties manager).manager)

    Set-ADAccountPassword sadtest-user -Reset -NewPassword (New-TestPassword)
    Enable-ADAccount sadtest-user
    Assert-Live 'Enable-ADAccount' ((Get-ADUser sadtest-user).Enabled -eq $true)
    Disable-ADAccount sadtest-user
    Assert-Live 'Disable-ADAccount' ((Get-ADUser sadtest-user).Enabled -eq $false)
    Assert-Refused 'weak password refused' { Set-ADAccountPassword sadtest-user -Reset -NewPassword (ConvertTo-SecureString 'a' -AsPlainText -Force) } 'ADPasswordComplexityException' 'complexity'
    # samba-adws 1.0.2 cannot change a password with the current one: Samba
    # wants the client's address, which its local connection does not carry.
    $record = $null
    try { Set-ADAccountPassword sadtest-user -OldPassword (New-TestPassword) -NewPassword (New-TestPassword) } catch { $record = $_ }
    if ("$record" -like '*remote address*') {
        Write-Warning 'samba-adws refuses ChangePassword (no remote address for the LDAP client); wrong-password check skipped.'
    } else {
        Assert-Live 'wrong current password refused' ($record.Exception.GetType().Name -eq 'ADInvalidPasswordException') "got: $($record.Exception.GetType().Name) $record"
    }

    $account = Set-ADAccountControl sadtest-user -PasswordNeverExpires $true -CannotChangePassword $true -PassThru
    $read = Get-ADUser sadtest-user -Properties PasswordNeverExpires, CannotChangePassword
    Assert-Live 'Set-ADAccountControl bits and descriptor' ($read.PasswordNeverExpires -eq $true -and $read.CannotChangePassword -eq $true -and $account -is [SambaAD.Management.ADAccount])
    Set-ADAccountControl sadtest-user -PasswordNeverExpires $false -CannotChangePassword $false
    $read = Get-ADUser sadtest-user -Properties PasswordNeverExpires, CannotChangePassword
    Assert-Live 'Set-ADAccountControl back' ($read.PasswordNeverExpires -eq $false -and $read.CannotChangePassword -eq $false)

    $expires = (Get-Date).Date.AddDays(30)
    Set-ADAccountExpiration sadtest-user -DateTime $expires
    Assert-Live 'Set-ADAccountExpiration' ((Get-ADUser sadtest-user -Properties AccountExpirationDate).AccountExpirationDate -eq $expires)
    Clear-ADAccountExpiration sadtest-user
    Assert-Live 'Clear-ADAccountExpiration' ($null -eq (Get-ADUser sadtest-user -Properties AccountExpirationDate).AccountExpirationDate)
    Unlock-ADAccount sadtest-user
    Assert-Live 'Unlock-ADAccount' ((Get-ADUser sadtest-user -Properties LockedOut).LockedOut -eq $false)

    New-ADUser -Name 'Enabled User' -SamAccountName sadtest-enabled -Path $base -AccountPassword (New-TestPassword) -Enabled $true -ChangePasswordAtLogon $true
    $read = Get-ADUser sadtest-enabled -Properties pwdLastSet
    Assert-Live 'New-ADUser with password enabled, must change' ($read.Enabled -eq $true -and $read.pwdLastSet -eq 0)
    Assert-Refused 'PasswordNeverExpires on an account that must change' { Set-ADAccountControl sadtest-enabled -PasswordNeverExpires $true } 'ArgumentException' 'ChangePasswordAtLogon'
    Assert-Refused 'New-ADUser cannot enable without password' { New-ADUser -Name 'No Password' -SamAccountName sadtest-nopwd -Path $base -Enabled $true } 'ADPasswordComplexityException'
    Assert-Live 'the account without password stays, disabled' ((Get-ADUser sadtest-nopwd).Enabled -eq $false)
    $template = Get-ADUser sadtest-user -Properties Department, Title
    New-ADUser -Name 'From Template' -SamAccountName sadtest-template -Path $base -Instance $template -Title 'Own title'
    $read = Get-ADUser sadtest-template -Properties department, title
    Assert-Live 'New-ADUser -Instance copies, parameters win' ($read.department -eq 'QA' -and $read.title -eq 'Own title')

    # Computers.
    $computer = New-ADComputer -Name sadtest-pc -Path $base -DNSHostName 'sadtest-pc.example.invalid' -PassThru
    $read = Get-ADComputer sadtest-pc -Properties userAccountControl, pwdLastSet
    Assert-Live 'New-ADComputer enabled, 4096, password set' ($read.Enabled -eq $true -and $read.userAccountControl -eq 4096 -and $read.SamAccountName -eq 'sadtest-pc$' -and $read.pwdLastSet -gt 0)
    Set-ADComputer sadtest-pc -Location 'Rack 1' -ServicePrincipalNames @{ Add = 'HOST/sadtest-pc.example.invalid' }
    $read = Get-ADComputer sadtest-pc -Properties location, servicePrincipalName
    Assert-Live 'Set-ADComputer' ($read.location -eq 'Rack 1' -and @($read.servicePrincipalName) -contains 'HOST/sadtest-pc.example.invalid')
    Assert-Refused 'an empty SPN removal is refused' { Set-ADComputer sadtest-pc -ServicePrincipalNames @{ Remove = @() } } 'ArgumentException'
    Assert-Live 'SPNs kept' (@((Get-ADComputer sadtest-pc -Properties servicePrincipalName).servicePrincipalName) -contains 'HOST/sadtest-pc.example.invalid')
    $instance = Get-ADComputer sadtest-pc -Properties ServicePrincipalNames
    $instance.ServicePrincipalNames.Add('HTTP/sadtest-pc.example.invalid')
    Set-ADComputer -Instance $instance
    Assert-Live '-Instance sees a list edited in place' (@((Get-ADComputer sadtest-pc -Properties servicePrincipalName).servicePrincipalName) -contains 'HTTP/sadtest-pc.example.invalid')
    $template = Get-ADComputer sadtest-pc -Properties Location
    New-ADComputer -Instance $template -Name sadtest-pc2 -Path $base
    $read = Get-ADComputer sadtest-pc2 -Properties location
    Assert-Live 'New-ADComputer -Instance takes its own account name' ($read.SamAccountName -eq 'sadtest-pc2$' -and $read.location -eq 'Rack 1')
    Remove-ADComputer sadtest-pc2 -Confirm:$false

    # Groups and membership.
    $group = New-ADGroup -Name sadtest-grp -GroupScope Global -Path $base -Description 'group' -PassThru
    Assert-Live 'New-ADGroup security global, sAM = name' ($group.GroupCategory -eq 'Security' -and $group.GroupScope -eq 'Global' -and $group.SamAccountName -eq 'sadtest-grp')
    Set-ADGroup sadtest-grp -GroupScope Universal
    Set-ADGroup sadtest-grp -GroupCategory Distribution
    $read = Get-ADGroup sadtest-grp
    Assert-Live 'Set-ADGroup scope and category' ($read.GroupScope -eq 'Universal' -and $read.GroupCategory -eq 'Distribution')
    Assert-Refused 'New-ADGroup name taken' { New-ADGroup -Name sadtest-grp -GroupScope Global -Path "OU=Sub,$base" } 'ADIdentityAlreadyExistsException'

    Add-ADGroupMember sadtest-grp -Members sadtest-user, $computer
    Add-ADGroupMember sadtest-grp -Members sadtest-user
    Assert-Live 'Add-ADGroupMember, permissive' (@(Get-ADGroupMember sadtest-grp).Count -eq 2)
    Assert-Refused 'Add-ADGroupMember strict' { Add-ADGroupMember sadtest-grp -Members sadtest-user -DisablePermissiveModify } 'ADException' 'already a member'
    $record = $null
    try { Add-ADGroupMember sadtest-grp -Members sadtest-user -DisablePermissiveModify } catch { $record = $_ }
    Assert-Live 'server error id' ($record.FullyQualifiedErrorId -like 'ActiveDirectoryServer:1378,*') "got $($record.FullyQualifiedErrorId)"
    Remove-ADGroupMember sadtest-grp -Members $computer -Confirm:$false
    Remove-ADGroupMember sadtest-grp -Members $computer -Confirm:$false
    Assert-Live 'Remove-ADGroupMember, permissive' (@(Get-ADGroupMember sadtest-grp).Count -eq 1)
    Assert-Refused 'Remove-ADGroupMember strict' { Remove-ADGroupMember sadtest-grp -Members $computer -DisablePermissiveModify -Confirm:$false } 'ADException' 'not a member'
    'sadtest-enabled', 'sadtest-template' | Add-ADPrincipalGroupMembership -MemberOf sadtest-grp
    Assert-Live 'Add-ADPrincipalGroupMembership' (@(Get-ADGroupMember sadtest-grp).Count -eq 3)
    Get-ADUser sadtest-enabled | Remove-ADPrincipalGroupMembership -MemberOf sadtest-grp -Confirm:$false
    Assert-Live 'Remove-ADPrincipalGroupMembership' (@(Get-ADGroupMember sadtest-grp).Count -eq 2)
    $memberDn = (Get-ADUser sadtest-template).DistinguishedName -replace ',', ', '
    Set-ADGroup sadtest-grp -Remove @{ member = $memberDn } -Add @{ member = $computer.DistinguishedName }
    $names = @(Get-ADGroupMember sadtest-grp).SamAccountName
    Assert-Live 'member removed (DN spelled with spaces) and added in one call' ($names -contains 'sadtest-pc$' -and $names -notcontains 'sadtest-template')
    Set-ADGroup sadtest-grp -Remove @{ member = $computer.DistinguishedName }
    $passed = Add-ADGroupMember sadtest-grp -Members sadtest-enabled -PassThru
    Assert-Live 'Add-ADGroupMember -PassThru' ($passed -is [SambaAD.Management.ADGroup])

    # Generic objects, rename and move.
    $contact = New-ADObject -Name 'Test Contact' -Type contact -Path $base -OtherAttributes @{ mail = 'contact@example.invalid' } -ProtectedFromAccidentalDeletion $true -PassThru
    Assert-Live 'New-ADObject contact' ($contact.DistinguishedName -eq "CN=Test Contact,$base" -and (Get-ADObject $contact -Properties mail).mail -eq 'contact@example.invalid')
    $renamed = Rename-ADObject $contact -NewName 'Contact + Renamed' -PassThru
    Assert-Live 'Rename-ADObject' ($renamed.DistinguishedName -eq "CN=Contact \+ Renamed,$base")
    Assert-Refused 'protected object cannot be moved' { Move-ADObject $renamed -TargetPath $sub } 'ADAccessDeniedException'
    Assert-Refused 'an object is not found by its name' { Set-ADObject 'Contact + Renamed' -Description x } 'ADIdentityNotFoundException'
    Assert-Refused 'a target path is not found by its name' { Move-ADObject $renamed -TargetPath Sub } 'ADIdentityNotFoundException'
    Set-ADObject $renamed -ProtectedFromAccidentalDeletion $false -Description 'contact'
    $moved = Move-ADObject $renamed -TargetPath $sub -PassThru
    Assert-Live 'Move-ADObject' ($moved.DistinguishedName -eq "CN=Contact \+ Renamed,$sub" -and (Get-ADObject $moved -Properties description).description -eq 'contact')
    Assert-Refused 'non-empty OU needs -Recursive' { Remove-ADOrganizationalUnit $sub -Confirm:$false } 'ADException' 'leaf'
    $record = $null
    try { Remove-ADOrganizationalUnit $sub -Confirm:$false } catch { $record = $_ }
    Assert-Live 'non-leaf error id' ($record.FullyQualifiedErrorId -like 'ActiveDirectoryServer:8213,*') "got $($record.FullyQualifiedErrorId)"
    Remove-ADObject $moved -Confirm:$false
    Assert-Live 'Remove-ADObject' (@(Get-ADObject -LDAPFilter '(objectClass=contact)' -SearchBase $base).Count -eq 0)

    # Managed service accounts: a group one by default, enabled, its
    # password the controller's to compute; a standalone one with
    # -RestrictToSingleComputer; and the computers they are hosted on.
    $dnsRoot = (Get-ADDomain).DNSRoot
    $readers = New-ADGroup -Name sadtest-readers -GroupScope Global -Path $base -PassThru
    $gmsa = New-ADServiceAccount -Name sadtest-gmsa -DNSHostName "sadtest-gmsa.$dnsRoot" -Path $base -PrincipalsAllowedToRetrieveManagedPassword $readers -PassThru
    $read = Get-ADServiceAccount sadtest-gmsa -Properties userAccountControl, ManagedPasswordIntervalInDays, PrincipalsAllowedToRetrieveManagedPassword, DNSHostName
    Assert-Live 'New-ADServiceAccount group account' ($gmsa -is [SambaAD.Management.ADServiceAccount] -and $read.ObjectClass -eq 'msDS-GroupManagedServiceAccount' -and
        $read.SamAccountName -eq 'sadtest-gmsa$' -and $read.DNSHostName -eq "sadtest-gmsa.$dnsRoot") "got $($read.ObjectClass) $($read.SamAccountName)"
    Assert-Live 'group account enabled, 4096' ($read.Enabled -eq $true -and $read.userAccountControl -eq 4096) "got $($read.userAccountControl)"
    Assert-Live 'password interval defaults to 30 days' ($read.ManagedPasswordIntervalInDays -eq 30)
    Assert-Live 'principals allowed to retrieve the password' ("$($read.PrincipalsAllowedToRetrieveManagedPassword)" -eq $readers.DistinguishedName) "got $($read.PrincipalsAllowedToRetrieveManagedPassword)"
    New-ADServiceAccount -Name sadtest-gmsa2 -DNSHostName "sadtest-gmsa2.$dnsRoot" -Path $base -Enabled $false -ManagedPasswordIntervalInDays 7
    $read = Get-ADServiceAccount sadtest-gmsa2 -Properties ManagedPasswordIntervalInDays
    Assert-Live 'New-ADServiceAccount -Enabled $false, own interval' ($read.Enabled -eq $false -and $read.ManagedPasswordIntervalInDays -eq 7)
    New-ADServiceAccount -Name sadtest-out -RestrictToOutboundAuthenticationOnly -Path $base
    $read = Get-ADServiceAccount sadtest-out -Properties DNSHostName
    Assert-Live 'outbound-only account has no host name' ($read.ObjectClass -eq 'msDS-GroupManagedServiceAccount' -and [string]::IsNullOrEmpty($read.DNSHostName))
    $msa = New-ADServiceAccount -Name sadtest-msa -RestrictToSingleComputer -Path $base -PassThru
    $read = Get-ADServiceAccount sadtest-msa -Properties userAccountControl, pwdLastSet
    Assert-Live 'standalone account enabled with a password' ($read.ObjectClass -eq 'msDS-ManagedServiceAccount' -and $read.Enabled -eq $true -and
        $read.userAccountControl -eq 4096 -and $read.pwdLastSet -gt 0) "got $($read.ObjectClass) $($read.userAccountControl)"
    New-ADServiceAccount -Name sadtest-whatif -RestrictToSingleComputer -Path $base -WhatIf
    Assert-Live 'New-ADServiceAccount -WhatIf writes nothing' (@(Get-ADServiceAccount -Filter "Name -eq 'sadtest-whatif'").Count -eq 0)

    Set-ADServiceAccount sadtest-gmsa -Description 'service' -ServicePrincipalNames @{ Add = "HTTP/sadtest-gmsa.$dnsRoot" } -KerberosEncryptionType AES256 `
        -PrincipalsAllowedToRetrieveManagedPassword $readers, $computer
    $read = Get-ADServiceAccount sadtest-gmsa -Properties description, servicePrincipalName, KerberosEncryptionType, PrincipalsAllowedToRetrieveManagedPassword
    Assert-Live 'Set-ADServiceAccount' ($read.description -eq 'service' -and @($read.servicePrincipalName) -contains "HTTP/sadtest-gmsa.$dnsRoot" -and
        "$($read.KerberosEncryptionType)" -eq 'AES256' -and @($read.PrincipalsAllowedToRetrieveManagedPassword).Count -eq 2) "got $($read.KerberosEncryptionType) $($read.PrincipalsAllowedToRetrieveManagedPassword)"

    $passed = Add-ADComputerServiceAccount sadtest-pc -ServiceAccount $msa -PassThru
    Add-ADComputerServiceAccount sadtest-pc -ServiceAccount sadtest-msa
    Assert-Live 'Add-ADComputerServiceAccount, permissive' ($passed -is [SambaAD.Management.ADComputer] -and
        "$(@(Get-ADComputerServiceAccount sadtest-pc).Name)" -eq 'sadtest-msa' -and "$((Get-ADServiceAccount sadtest-msa).HostComputers)" -eq $computer.DistinguishedName)
    Remove-ADComputerServiceAccount sadtest-pc -ServiceAccount sadtest-msa -Confirm:$false
    Assert-Live 'Remove-ADComputerServiceAccount' (@(Get-ADComputerServiceAccount sadtest-pc).Count -eq 0 -and @((Get-ADServiceAccount sadtest-msa).HostComputers).Count -eq 0)
    Remove-ADServiceAccount sadtest-gmsa2 -Confirm:$false
    Assert-Refused 'removed service account is gone' { Get-ADServiceAccount sadtest-gmsa2 } 'ADIdentityNotFoundException'

    # Fine-grained password policies, in the Password Settings Container: the
    # settings not given are the domain's; a precedence already held is
    # refused before anything is written.
    $precedence = 4242
    while (@(Get-ADFineGrainedPasswordPolicy -LDAPFilter "(msDS-PasswordSettingsPrecedence=$precedence)").Count -gt 0) { $precedence++ }
    $defaults = Get-ADDefaultDomainPasswordPolicy
    $pso = New-ADFineGrainedPasswordPolicy -Name SambaAD-Test-PSO -Precedence $precedence -MinPasswordLength 9 -ProtectedFromAccidentalDeletion $false -PassThru
    Assert-Live 'New-ADFineGrainedPasswordPolicy' ($pso -is [SambaAD.Management.ADFineGrainedPasswordPolicy] -and $pso.Precedence -eq $precedence -and
        $pso.MinPasswordLength -eq 9 -and $pso.DistinguishedName -like 'CN=SambaAD-Test-PSO,CN=Password Settings Container,CN=System,*')
    Assert-Live 'settings not given are the domain''s' ($pso.PasswordHistoryCount -eq $defaults.PasswordHistoryCount -and $pso.MaxPasswordAge -eq $defaults.MaxPasswordAge -and
        $pso.LockoutDuration -eq $defaults.LockoutDuration -and $pso.ComplexityEnabled -is [bool] -and $pso.ComplexityEnabled -eq $defaults.ComplexityEnabled)
    Assert-Refused 'precedence already held' { New-ADFineGrainedPasswordPolicy -Name SambaAD-Test-PSO2 -Precedence $precedence -ProtectedFromAccidentalDeletion $false } 'ADException' 'already assigned'
    Assert-Live 'the refused policy was not created' ((& $findPolicies).Count -eq 1)
    Set-ADFineGrainedPasswordPolicy SambaAD-Test-PSO -MaxPasswordAge 0 -LockoutThreshold 5 -ReversibleEncryptionEnabled $false -Description 'test policy'
    $read = Get-ADFineGrainedPasswordPolicy SambaAD-Test-PSO -Properties description
    Assert-Live 'Set-ADFineGrainedPasswordPolicy' ($read.MaxPasswordAge -eq [timespan]::Zero -and $read.LockoutThreshold -eq 5 -and
        $read.ReversibleEncryptionEnabled -eq $false -and $read.description -eq 'test policy') "got $($read.MaxPasswordAge) $($read.LockoutThreshold)"
    Set-ADFineGrainedPasswordPolicy SambaAD-Test-PSO -MinPasswordLength 12 -WhatIf
    Assert-Live 'Set-ADFineGrainedPasswordPolicy -WhatIf writes nothing' ((Get-ADFineGrainedPasswordPolicy SambaAD-Test-PSO).MinPasswordLength -eq 9)

    $passed = Add-ADFineGrainedPasswordPolicySubject SambaAD-Test-PSO -Subjects sadtest-user, $readers -PassThru
    Add-ADFineGrainedPasswordPolicySubject SambaAD-Test-PSO -Subjects sadtest-user
    $subjects = @(Get-ADFineGrainedPasswordPolicySubject SambaAD-Test-PSO)
    Assert-Live 'Add-ADFineGrainedPasswordPolicySubject, permissive' ($passed -is [SambaAD.Management.ADFineGrainedPasswordPolicy] -and @($passed.AppliesTo).Count -eq 2 -and
        $subjects.Count -eq 2 -and $subjects.Name -contains 'sadtest-readers')
    Assert-Live 'the policy applies to the user' ((Get-ADUserResultantPasswordPolicy sadtest-user).DistinguishedName -eq $pso.DistinguishedName)
    Remove-ADFineGrainedPasswordPolicySubject SambaAD-Test-PSO -Subjects sadtest-user -Confirm:$false
    Assert-Live 'Remove-ADFineGrainedPasswordPolicySubject' ("$(@(Get-ADFineGrainedPasswordPolicySubject SambaAD-Test-PSO).Name)" -eq 'sadtest-readers' -and
        $null -eq (Get-ADUserResultantPasswordPolicy sadtest-user))
    Remove-ADFineGrainedPasswordPolicy SambaAD-Test-PSO -Confirm:$false
    Assert-Live 'Remove-ADFineGrainedPasswordPolicy' ((& $findPolicies).Count -eq 0)

    # Topology: sites, subnets, site links, bridges and a server moved between
    # the test's sites. Nothing is protected from deletion, which would change
    # the containers of the configuration partition above them.
    $siteA = New-ADReplicationSite -Name SambaAD-Test-SiteA -Description 'site A' -UniversalGroupCachingEnabled $true -TopologyCleanupEnabled $false -PassThru
    Assert-Live 'New-ADReplicationSite PassThru' ($siteA -is [SambaAD.Management.ADReplicationSite] -and $siteA.DistinguishedName -eq "CN=SambaAD-Test-SiteA,$sitesDn")
    Assert-Live 'site settings and description' ($siteA.UniversalGroupCachingEnabled -eq $true -and $siteA.TopologyCleanupEnabled -eq $false -and
        $siteA.AutomaticTopologyGenerationEnabled -eq $true -and $siteA.Description -eq 'site A')
    Assert-Live 'options bits of the NTDS Site Settings object' ((Get-ADObject "CN=NTDS Site Settings,$($siteA.DistinguishedName)" -Properties options).options -eq 0x22)
    Assert-Live 'Servers container, as samba-tool sites create' ((Get-ADObject "CN=Servers,$($siteA.DistinguishedName)" -Properties objectClass).ObjectClass -eq 'serversContainer')
    Assert-Refused 'site name taken' { New-ADReplicationSite -Name SambaAD-Test-SiteA } 'ADIdentityAlreadyExistsException' 'samba-tool sites create'
    New-ADReplicationSite -Name SambaAD-Test-WhatIf -WhatIf
    Assert-Live 'New-ADReplicationSite -WhatIf writes nothing' (@(Get-ADReplicationSite -Filter "Name -eq 'SambaAD-Test-WhatIf'").Count -eq 0)
    $schedule = New-Object SambaAD.Management.ActiveDirectorySchedule
    $schedule.ResetSchedule()
    $schedule.SetDailySchedule('Twenty', 'Zero', 'TwentyTwo', 'Thirty')
    $siteB = New-ADReplicationSite SambaAD-Test-SiteB -ReplicationSchedule $schedule -UniversalGroupCachingRefreshSite SambaAD-Test-SiteA -PassThru
    $raw = $siteB.ReplicationSchedule.RawSchedule
    Assert-Live 'site schedule written and read' ($raw[0, 20, 0] -and $raw[6, 22, 1] -and -not $raw[0, 22, 2] -and -not $raw[3, 19, 3])
    Assert-Live 'universal group caching refresh site' ($siteB.UniversalGroupCachingRefreshSite -eq $siteA.DistinguishedName)
    Set-ADReplicationSite SambaAD-Test-SiteA -UniversalGroupCachingEnabled $false -RedundantServerTopologyEnabled $true -Description 'changed' -ManagedBy sadtest-user
    $read = Get-ADReplicationSite SambaAD-Test-SiteA
    Assert-Live 'Set-ADReplicationSite settings and site' ($read.UniversalGroupCachingEnabled -eq $false -and $read.RedundantServerTopologyEnabled -eq $true -and
        $read.TopologyCleanupEnabled -eq $false -and $read.Description -eq 'changed' -and $read.ManagedBy -eq $user.DistinguishedName)
    $read.ScheduleHashingEnabled = $true
    $read.ReplicationSchedule = $schedule
    Set-ADReplicationSite -Instance $read
    $read = Get-ADReplicationSite SambaAD-Test-SiteA
    Assert-Live 'Set-ADReplicationSite -Instance' ($read.ScheduleHashingEnabled -eq $true -and $read.ReplicationSchedule.RawSchedule[2, 21, 0] -and
        -not $read.ReplicationSchedule.RawSchedule[2, 23, 0])
    $read.ReplicationSchedule.SetSchedule([DayOfWeek]::Monday, 'Two', 'Zero', 'Three', 'Zero')
    Set-ADReplicationSite -Instance $read
    Assert-Live 'a schedule changed in place is written' ((Get-ADReplicationSite SambaAD-Test-SiteA).ReplicationSchedule.RawSchedule[1, 2, 3])
    Set-ADReplicationSite SambaAD-Test-SiteA -InterSiteTopologyGenerator (Get-ADDomainController).Name -WhatIf
    Assert-Live 'Set-ADReplicationSite -WhatIf writes nothing' ($null -eq (Get-ADReplicationSite SambaAD-Test-SiteA).InterSiteTopologyGenerator)
    Assert-Live 'sites by filter' (@(Get-ADReplicationSite -Filter "Name -like 'SambaAD-Test-*'").Count -eq 2)

    # Subnets, as samba-tool sites subnet checks them.
    $subnet = New-ADReplicationSubnet -Name 192.0.2.0/24 -Site SambaAD-Test-SiteA -Location 'Lab/Test' -Description 'documentation range' -PassThru
    Assert-Live 'New-ADReplicationSubnet' ($subnet -is [SambaAD.Management.ADReplicationSubnet] -and $subnet.Name -eq '192.0.2.0/24' -and
        $subnet.Site -eq $siteA.DistinguishedName -and $subnet.Location -eq 'Lab/Test' -and $subnet.DistinguishedName -eq "CN=192.0.2.0/24,CN=Subnets,$sitesDn")
    Assert-Refused 'subnet taken' { New-ADReplicationSubnet -Name 192.0.2.0/24 -Site SambaAD-Test-SiteB } 'ADIdentityAlreadyExistsException'
    Assert-Refused 'subnet of a missing site' { New-ADReplicationSubnet -Name 198.51.100.0/24 -Site SambaAD-Test-NoSite } 'ADIdentityNotFoundException'
    Assert-Refused 'not a subnet' { New-ADReplicationSubnet -Name 198.51.100.0/33 } 'ADException' 'invalid dn syntax'
    New-ADReplicationSubnet 198.51.100.0/24
    Assert-Live 'subnet without a site' ($null -eq (Get-ADReplicationSubnet 198.51.100.0/24).Site)
    Set-ADReplicationSubnet 198.51.100.0/24 -Site SambaAD-Test-SiteB -Location 'B'
    Assert-Live 'Set-ADReplicationSubnet -Site' ((Get-ADReplicationSubnet 198.51.100.0/24).Site -eq $siteB.DistinguishedName)
    Assert-Refused 'subnet moved to a missing site' { Set-ADReplicationSubnet 198.51.100.0/24 -Site SambaAD-Test-NoSite } 'ADIdentityNotFoundException'
    $read = Get-ADReplicationSubnet 198.51.100.0/24 -Properties Description
    $read.Description = 'via instance'
    Set-ADReplicationSubnet -Instance $read
    Assert-Live 'Set-ADReplicationSubnet -Instance' ((Get-ADReplicationSubnet 198.51.100.0/24 -Properties Description).Description -eq 'via instance')
    Assert-Live 'subnets by site' ((@(Get-ADReplicationSubnet -Filter "Site -eq '$($siteA.DistinguishedName)'").Name -join ',') -eq '192.0.2.0/24')
    Remove-ADReplicationSubnet 198.51.100.0/24 -WhatIf
    Assert-Live 'Remove-ADReplicationSubnet -WhatIf keeps it' (@(Get-ADReplicationSubnet -Filter "Name -eq '198.51.100.0/24'").Count -eq 1)
    Remove-ADReplicationSubnet 198.51.100.0/24 -Confirm:$false
    Assert-Live 'Remove-ADReplicationSubnet' (@(Get-ADReplicationSubnet -Filter "Name -eq '198.51.100.0/24'").Count -eq 0)
    Assert-Refused 'missing subnet removed' { Remove-ADReplicationSubnet 203.0.113.0/24 -Confirm:$false } 'ADIdentityNotFoundException'

    # Site links and bridges.
    $link = New-ADReplicationSiteLink -Name SambaAD-Test-Link -SitesIncluded SambaAD-Test-SiteA, SambaAD-Test-SiteB -PassThru
    Assert-Live 'New-ADReplicationSiteLink defaults' ($link -is [SambaAD.Management.ADReplicationSiteLink] -and $link.Cost -eq 100 -and
        $link.ReplicationFrequencyInMinutes -eq 180 -and @($link.SitesIncluded).Count -eq 2 -and
        $link.DistinguishedName -eq "CN=SambaAD-Test-Link,CN=IP,CN=Inter-Site Transports,$sitesDn")
    Set-ADReplicationSiteLink SambaAD-Test-Link -Cost 50 -ReplicationFrequencyInMinutes 60 -SitesIncluded @{ Remove = 'SambaAD-Test-SiteB' } -ReplicationSchedule $schedule -Description 'link'
    $read = Get-ADReplicationSiteLink SambaAD-Test-Link -Properties Description, ReplicationSchedule, InterSiteTransportProtocol
    Assert-Live 'Set-ADReplicationSiteLink' ($read.Cost -eq 50 -and $read.ReplicationFrequencyInMinutes -eq 60 -and "$($read.SitesIncluded)" -eq $siteA.DistinguishedName -and
        $read.Description -eq 'link' -and $read.ReplicationSchedule.RawSchedule[4, 21, 1] -and $read.InterSiteTransportProtocol -eq 'IP')
    Set-ADReplicationSiteLink SambaAD-Test-Link -SitesIncluded @{ Add = 'SambaAD-Test-SiteB' }
    $read = Get-ADReplicationSiteLink SambaAD-Test-Link
    Assert-Live 'site added to a link' (@($read.SitesIncluded).Count -eq 2)
    $read.Cost = 75
    Set-ADReplicationSiteLink -Instance $read
    Assert-Live 'Set-ADReplicationSiteLink -Instance' ((Get-ADReplicationSiteLink SambaAD-Test-Link).Cost -eq 75 -and
        @(Get-ADReplicationSiteLink -Filter 'Cost -eq 75').Name -contains 'SambaAD-Test-Link')
    Assert-Refused 'link to a missing site' { Set-ADReplicationSiteLink SambaAD-Test-Link -SitesIncluded @{ Add = 'SambaAD-Test-NoSite' } } 'ADIdentityNotFoundException'
    $smtp = New-ADReplicationSiteLink SambaAD-Test-SmtpLink -SitesIncluded SambaAD-Test-SiteA, SambaAD-Test-SiteB -InterSiteTransportProtocol SMTP -Cost 10 -PassThru
    Assert-Live 'SMTP site link' ($smtp.DistinguishedName -eq "CN=SambaAD-Test-SmtpLink,CN=SMTP,CN=Inter-Site Transports,$sitesDn" -and $smtp.Cost -eq 10 -and
        (Get-ADReplicationSiteLink SambaAD-Test-SmtpLink -Properties InterSiteTransportProtocol).InterSiteTransportProtocol -eq 'SMTP')
    $copy = New-ADReplicationSiteLink SambaAD-Test-SmtpCopy -Instance (Get-ADReplicationSiteLink SambaAD-Test-SmtpLink) -SitesIncluded SambaAD-Test-SiteA, SambaAD-Test-SiteB -PassThru
    Assert-Live 'a link from an SMTP template is an SMTP link' ($copy.DistinguishedName -eq "CN=SambaAD-Test-SmtpCopy,CN=SMTP,CN=Inter-Site Transports,$sitesDn")
    Remove-ADReplicationSiteLink SambaAD-Test-SmtpCopy -Confirm:$false
    Assert-Refused 'unknown key of a link list' { Set-ADReplicationSiteLink SambaAD-Test-Link -SitesIncluded @{ Ad = 'SambaAD-Test-SiteB' } } 'ArgumentException' 'none of Add, Remove and Replace'
    New-ADReplicationSiteLink SambaAD-Test-Link2 -SitesIncluded SambaAD-Test-SiteB, SambaAD-Test-SiteA -Cost 200
    $bridge = New-ADReplicationSiteLinkBridge -Name SambaAD-Test-Bridge -SiteLinksIncluded SambaAD-Test-Link, SambaAD-Test-Link2 -Description 'bridge' -PassThru
    Assert-Live 'New-ADReplicationSiteLinkBridge' ($bridge -is [SambaAD.Management.ADReplicationSiteLinkBridge] -and @($bridge.SiteLinksIncluded).Count -eq 2 -and
        $bridge.Description -eq 'bridge' -and $bridge.DistinguishedName -eq "CN=SambaAD-Test-Bridge,CN=IP,CN=Inter-Site Transports,$sitesDn")
    Set-ADReplicationSiteLinkBridge SambaAD-Test-Bridge -SiteLinksIncluded @{ Remove = 'SambaAD-Test-Link2' } -Description 'one link'
    $read = Get-ADReplicationSiteLinkBridge SambaAD-Test-Bridge
    Assert-Live 'Set-ADReplicationSiteLinkBridge' ("$($read.SiteLinksIncluded)" -eq $link.DistinguishedName -and $read.Description -eq 'one link')
    Remove-ADReplicationSiteLinkBridge SambaAD-Test-Bridge -Confirm:$false
    Remove-ADReplicationSiteLink SambaAD-Test-Link2 -Confirm:$false
    Remove-ADReplicationSiteLink SambaAD-Test-SmtpLink -Confirm:$false
    Assert-Live 'bridge and links removed' (@(Get-ADReplicationSiteLinkBridge -Filter "Name -like 'SambaAD-Test-*'").Count -eq 0 -and
        (@(Get-ADReplicationSiteLink -Filter "Name -like 'SambaAD-Test-*'").Name -join ',') -eq 'SambaAD-Test-Link')

    # A server object of the test, not a directory server, moved between the
    # test's sites; a site that holds it cannot be removed.
    New-ADObject -Type server -Name SambaAD-Test-Server -Path "CN=Servers,$($siteA.DistinguishedName)"
    Assert-Refused 'site with a server not removed, as samba-tool sites remove' { Remove-ADReplicationSite SambaAD-Test-SiteA -Confirm:$false } 'ADException' 'still has servers'
    Move-ADDirectoryServer SambaAD-Test-Server -Site SambaAD-Test-SiteB -WhatIf
    Assert-Live 'Move-ADDirectoryServer -WhatIf moves nothing' (@(Get-ADObject -LDAPFilter '(name=SambaAD-Test-Server)' -SearchBase "CN=Servers,$($siteA.DistinguishedName)").Count -eq 1)
    Move-ADDirectoryServer SambaAD-Test-Server -Site SambaAD-Test-SiteB -Confirm:$false
    Assert-Live 'Move-ADDirectoryServer' (@(Get-ADObject -LDAPFilter '(name=SambaAD-Test-Server)' -SearchBase "CN=Servers,$($siteB.DistinguishedName)").Count -eq 1 -and
        @(Get-ADObject -LDAPFilter '(name=SambaAD-Test-Server)' -SearchBase "CN=Servers,$($siteA.DistinguishedName)").Count -eq 0)
    Move-ADDirectoryServer "CN=SambaAD-Test-Server,CN=Servers,$($siteB.DistinguishedName)" -Site $siteB.DistinguishedName -Confirm:$false
    Assert-Refused 'a server that is no directory server replicates nothing' { Set-ADReplicationSite SambaAD-Test-SiteB -InterSiteTopologyGenerator SambaAD-Test-Server -WhatIf } 'ADIdentityNotFoundException' 'no NTDS Settings object'
    Remove-ADReplicationSite SambaAD-Test-SiteA -WhatIf
    Assert-Live 'Remove-ADReplicationSite -WhatIf keeps it' (@(Get-ADReplicationSite -Filter "Name -eq 'SambaAD-Test-SiteA'").Count -eq 1)
    Remove-ADReplicationSite SambaAD-Test-SiteA -Confirm:$false
    Assert-Live 'Remove-ADReplicationSite removes the site tree' (@(Get-ADObject -LDAPFilter '(objectClass=*)' -SearchBase $sitesDn -SearchScope OneLevel |
        Where-Object Name -eq 'SambaAD-Test-SiteA').Count -eq 0 -and $null -eq (Get-ADReplicationSubnet 192.0.2.0/24).Site)
    Remove-ADObject "CN=SambaAD-Test-Server,CN=Servers,$($siteB.DistinguishedName)" -Recursive -Confirm:$false
    Remove-ADReplicationSiteLink SambaAD-Test-Link -Confirm:$false
    Remove-ADReplicationSubnet 192.0.2.0/24 -Confirm:$false
    Remove-ADReplicationSite SambaAD-Test-SiteB -Confirm:$false
    Assert-Live 'topology objects removed' ((& $findTopology).Count -eq 0)

    # Claim types, after samba-tool claim-type create: the value type and
    # single-valuedness from the source attribute, the ID made from the
    # display name, which is used once.
    $country = [SambaAD.Management.ADSuggestedValueEntry]::new('FR', 'France', 'Country')
    $claim = New-ADClaimType SambaAD-Test-Title -SourceAttribute title -AppliesToClasses user, computer -SuggestedValues $country -PassThru
    $titleSchema = Get-ADObject "CN=Title,$((Get-ADRootDSE).schemaNamingContext)" -Properties adminDescription
    Assert-Live 'New-ADClaimType from an attribute, as samba-tool' ($claim -is [SambaAD.Management.ADClaimType] -and
        $claim.ID -cmatch '^ad://ext/SambaAD-Test-Title:[0-9a-f]{16}$' -and $claim.ValueType -eq 'String' -and $claim.IsSingleValued -eq $true -and
        $claim.Enabled -eq $true -and $claim.RestrictValues -eq $false -and $claim.SourceAttribute -eq $titleSchema.DistinguishedName -and
        @($claim.AppliesToClasses).Count -eq 2 -and $claim.Description -eq $titleSchema.adminDescription -and $claim.SourceTransformPolicy -eq $false) "got $($claim | Format-List | Out-String)"
    Assert-Live 'suggested values written and read' (@($claim.SuggestedValues).Count -eq 1 -and $claim.SuggestedValues[0].Value -eq 'FR' -and
        $claim.SuggestedValues[0].DisplayName -eq 'France' -and $claim.SuggestedValues[0].Description -eq 'Country')
    Assert-Live 'claim source type AD' ((Get-ADClaimType SambaAD-Test-Title -Properties msDS-ClaimSourceType).'msDS-ClaimSourceType' -eq 'AD')
    Assert-Refused 'claim type display name taken, as samba-tool' { New-ADClaimType SambaAD-Test-Title -SourceAttribute department } 'ADIdentityAlreadyExistsException' 'Claim type SambaAD-Test-Title already exists.'
    New-ADClaimType SambaAD-Test-WhatIf -SourceAttribute title -WhatIf
    Assert-Live 'New-ADClaimType -WhatIf writes nothing' (@(Get-ADClaimType -Filter "DisplayName -eq 'SambaAD-Test-WhatIf'").Count -eq 0)
    Set-ADClaimType SambaAD-Test-Title -DisplayName SambaAD-Test-Title2 -Description 'claim' -Enabled $false -RestrictValues $true -SuggestedValues $null
    $read = Get-ADClaimType SambaAD-Test-Title2
    Assert-Live 'Set-ADClaimType' ($read.ID -eq $claim.ID -and $read.Description -eq 'claim' -and $read.Enabled -eq $false -and $read.RestrictValues -eq $true -and
        @($read.SuggestedValues).Count -eq 0)
    Set-ADClaimType SambaAD-Test-Title2 -SourceAttribute department
    Assert-Live 'claim source moved to an attribute of the same value type' ((Get-ADClaimType SambaAD-Test-Title2).SourceAttribute -like 'CN=Department,CN=Schema,*')
    Assert-Refused 'claim source of another single-valuedness' { Set-ADClaimType SambaAD-Test-Title2 -SourceAttribute otherTelephone } 'ArgumentException' 'system-only'
    Assert-Refused 'certificate source of a String claim' { Set-ADClaimType SambaAD-Test-Title2 -SourceOID 1.3.6.1.4.1.311.21.8.1.2 } 'ArgumentException' 'single-valued Boolean'
    $certificate = New-ADClaimType SambaAD-Test-Certificate -SourceOID 1.3.6.1.4.1.311.21.8.1.2 -PassThru
    Assert-Live 'New-ADClaimType from a certificate OID' ($certificate.SourceOID -eq '1.3.6.1.4.1.311.21.8.1.2' -and $certificate.ValueType -eq 'Boolean' -and
        $certificate.IsSingleValued -eq $true -and $null -eq $certificate.SourceAttribute)
    $issued = New-ADClaimType SambaAD-Test-Issued -SourceTransformPolicy -ValueType Int64 -IsSingleValued $true -ID 'ad://ext/SambaAD-Test-Issued' -PassThru
    Assert-Live 'New-ADClaimType for a transformation policy' ($issued.ID -eq 'ad://ext/SambaAD-Test-Issued' -and $issued.SourceTransformPolicy -eq $true -and
        $issued.ValueType -eq 'Int64' -and $issued.IsSingleValued -eq $true)
    Assert-Live 'claim types by filter' (@(Get-ADClaimType -Filter "DisplayName -like 'SambaAD-Test-*'").Count -eq 3 -and
        (@(Get-ADClaimType -Filter "SourceTransformPolicy -eq `$true -and DisplayName -like 'SambaAD-Test-*'").ID -join ',') -eq $issued.ID -and
        (@(Get-ADClaimType -Filter "SourceAttribute -eq 'department'").ID -join ',') -eq $claim.ID)
    $read = Get-ADClaimType SambaAD-Test-Issued
    $read.IsSingleValued = $false
    Assert-Refused 'claim single-valuedness is system-only' { Set-ADClaimType -Instance $read } 'ArgumentException' 'system-only'
    Set-ADClaimType SambaAD-Test-Certificate -SourceTransformPolicy
    $read = Get-ADClaimType SambaAD-Test-Certificate
    Assert-Live 'claim source moved to a transformation policy' ($read.SourceTransformPolicy -eq $true -and $null -eq $read.SourceOID)

    # Resource properties, their value types and lists.
    $property = New-ADResourceProperty SambaAD-Test-Property -ResourcePropertyValueType MS-DS-SinglevaluedChoice -SharesValuesWith SambaAD-Test-Title2 -IsSecured $true -PassThru
    Assert-Live 'New-ADResourceProperty' ($property -is [SambaAD.Management.ADResourceProperty] -and $property.ID -cmatch '^SambaADTestProp_[0-9A-F]{16}$' -and
        $property.Enabled -eq $true -and $property.IsSecured -eq $true -and $property.ResourcePropertyValueType -like 'CN=MS-DS-SinglevaluedChoice,CN=Value Types,*' -and
        $property.SharesValuesWith -eq $claim.DistinguishedName) "got $($property | Format-List | Out-String)"
    Set-ADResourceProperty SambaAD-Test-Property -Enabled $false -AppliesToResourceTypes @{ Add = 'SambaAD-Test-Type' } -Description 'property'
    $read = Get-ADResourceProperty SambaAD-Test-Property
    Assert-Live 'Set-ADResourceProperty' ($read.Enabled -eq $false -and (@($read.AppliesToResourceTypes) -join ',') -eq 'SambaAD-Test-Type' -and $read.Description -eq 'property')
    $second = New-ADResourceProperty SambaAD-Test-Property2 -ID SambaADTest_Two -ResourcePropertyValueType MS-DS-YesNo -PassThru
    Assert-Live 'New-ADResourceProperty with an ID' ($second.ID -eq 'SambaADTest_Two' -and $second.DistinguishedName -like 'CN=SambaADTest_Two,CN=Resource Properties,*')
    Assert-Live 'value type back link' (@((Get-ADResourcePropertyValueType MS-DS-YesNo).ResourceProperties) -contains $second.DistinguishedName)
    $read = Get-ADResourceProperty SambaAD-Test-Property2
    $read.ResourcePropertyValueType = $property.ResourcePropertyValueType
    Assert-Refused 'resource property value type is system-only' { Set-ADResourceProperty -Instance $read } 'ArgumentException' 'system-only'
    $list = New-ADResourcePropertyList SambaAD-Test-List -Description 'list' -PassThru
    Add-ADResourcePropertyListMember SambaAD-Test-List -Members SambaAD-Test-Property, SambaAD-Test-Property2
    Assert-Live 'Add-ADResourcePropertyListMember' (@((Get-ADResourcePropertyList SambaAD-Test-List).Members).Count -eq 2)
    Remove-ADResourcePropertyListMember SambaAD-Test-List -Members SambaAD-Test-Property2 -Confirm:$false
    Set-ADResourcePropertyList SambaAD-Test-List -Description 'one'
    $read = Get-ADResourcePropertyList SambaAD-Test-List
    Assert-Live 'Remove-ADResourcePropertyListMember and Set-ADResourcePropertyList' ("$($read.Members)" -eq $property.DistinguishedName -and $read.Description -eq 'one')

    # Central access rules and policies.
    $acl = 'O:SYG:SYD:AR(A;;FA;;;OW)(A;;FA;;;BA)(A;;FA;;;SY)'
    $rule = New-ADCentralAccessRule SambaAD-Test-Rule -CurrentAcl $acl -ProposedAcl 'O:SYG:SYD:AR(A;;FA;;;BA)' -ResourceCondition '(@RESOURCE.Department_MS == "Finance")' -PassThru
    Assert-Live 'New-ADCentralAccessRule' ($rule -is [SambaAD.Management.ADCentralAccessRule] -and $rule.CurrentAcl -eq $acl -and $rule.ProposedAcl -eq 'O:SYG:SYD:AR(A;;FA;;;BA)' -and
        $rule.ResourceCondition -eq '(@RESOURCE.Department_MS == "Finance")')
    Set-ADCentralAccessRule SambaAD-Test-Rule -ProposedAcl $null -Description 'rule'
    $read = Get-ADCentralAccessRule SambaAD-Test-Rule -Properties Description
    Assert-Live 'Set-ADCentralAccessRule' ($null -eq $read.ProposedAcl -and $read.Description -eq 'rule' -and $read.CurrentAcl -eq $acl)
    $cap = New-ADCentralAccessPolicy SambaAD-Test-CAP -Description 'policy' -PassThru
    $cap2 = New-ADCentralAccessPolicy SambaAD-Test-CAP2 -PassThru
    Assert-Live 'New-ADCentralAccessPolicy makes a policy ID' ($cap.PolicyID.Value -match '^S-1-17-\d+-\d+-\d+-\d+$' -and $cap2.PolicyID.Value -match '^S-1-17-' -and
        $cap.PolicyID.Value -ne $cap2.PolicyID.Value) "got $($cap.PolicyID) $($cap2.PolicyID)"
    Add-ADCentralAccessPolicyMember SambaAD-Test-CAP -Members SambaAD-Test-Rule
    Assert-Live 'Add-ADCentralAccessPolicyMember' ("$((Get-ADCentralAccessPolicy SambaAD-Test-CAP).Members)" -eq $rule.DistinguishedName)
    Remove-ADCentralAccessPolicyMember SambaAD-Test-CAP -Members SambaAD-Test-Rule -Confirm:$false
    Assert-Live 'Remove-ADCentralAccessPolicyMember' (@((Get-ADCentralAccessPolicy SambaAD-Test-CAP).Members).Count -eq 0)

    # Claims transformation policies: the four forms of rules, and -Rule.
    $transform = New-ADClaimTransformPolicy SambaAD-Test-Transform -DenyAllExcept SambaAD-Test-Title2, SambaAD-Test-Issued -PassThru
    Assert-Live 'New-ADClaimTransformPolicy -DenyAllExcept' ($transform.Rule -ceq "C1:[Type == `"$($claim.ID)`"] => Issue(claim = C1); C1:[Type == `"ad://ext/SambaAD-Test-Issued`"] => Issue(claim = C1);") "got $($transform.Rule)"
    Set-ADClaimTransformPolicy SambaAD-Test-Transform -AllowAll
    Assert-Live 'Set-ADClaimTransformPolicy -AllowAll' ((Get-ADClaimTransformPolicy SambaAD-Test-Transform).Rule -ceq 'C1:[] => Issue(claim = C1);')
    Set-ADClaimTransformPolicy SambaAD-Test-Transform -AllowAllExcept SambaAD-Test-Issued -Description 'transform'
    $read = Get-ADClaimTransformPolicy SambaAD-Test-Transform -Properties msDS-TransformationRules, Description
    Assert-Live 'Set-ADClaimTransformPolicy -AllowAllExcept' ($read.Rule -ceq 'C1:[Type != "ad://ext/SambaAD-Test-Issued"] => Issue(claim = C1);' -and $read.Description -eq 'transform' -and
        $read.'msDS-TransformationRules' -ceq '<ClaimsTransformationPolicy><Rules version="1"><![CDATA[C1:[Type != "ad://ext/SambaAD-Test-Issued"] => Issue(claim = C1);]]></Rules></ClaimsTransformationPolicy>')
    Set-ADClaimTransformPolicy SambaAD-Test-Transform -Rule 'C1:[Type == "ad://ext/SambaAD-Test-Issued", Value == 1] => Issue(claim = C1);'
    Assert-Live 'Set-ADClaimTransformPolicy -Rule' ((Get-ADClaimTransformPolicy SambaAD-Test-Transform).Rule -ceq 'C1:[Type == "ad://ext/SambaAD-Test-Issued", Value == 1] => Issue(claim = C1);')
    $deny = New-ADClaimTransformPolicy SambaAD-Test-Transform2 -DenyAll -PassThru
    Assert-Live 'New-ADClaimTransformPolicy -DenyAll' ($deny.Rule -eq '' -and @($deny.IncomingTrust).Count -eq 0 -and @($deny.OutgoingTrust).Count -eq 0) "got '$($deny.Rule)' $($deny.IncomingTrust) $($deny.OutgoingTrust)"

    # Authentication policies, after samba-tool domain auth policy.
    $from = 'O:SYG:SYD:(XA;OICI;CR;;;WD;(Member_of_any {SID(AU)}))'
    $to = 'O:SYG:SYD:(XA;OICI;CR;;;WD;(Device_Member_of {SID(AU)}))'
    $policy = New-ADAuthenticationPolicy SambaAD-Test-Policy -Description 'policy' -UserTGTLifetimeMins 120 -ComputerTGTLifetimeMins 240 -UserAllowedToAuthenticateFrom $from -UserAllowedToAuthenticateTo $to -PassThru
    $read = Get-ADAuthenticationPolicy SambaAD-Test-Policy -Properties *
    Assert-Live 'New-ADAuthenticationPolicy' ($policy -is [SambaAD.Management.ADAuthenticationPolicy] -and $read.Enforce -eq $false -and $read.RollingNTLMSecret -eq 'Disabled' -and
        $read.UserTGTLifetimeMins -eq 120 -and $read.ComputerTGTLifetimeMins -eq 240 -and $read.UserAllowedToAuthenticateFrom -eq $from -and
        $read.UserAllowedToAuthenticateTo -eq $to -and $read.'msDS-UserAllowedToAuthenticateFrom' -is [byte[]]) "got $($read | Format-List | Out-String)"
    Assert-Refused 'policy name taken, as samba-tool' { New-ADAuthenticationPolicy SambaAD-Test-Policy } 'ADIdentityAlreadyExistsException' 'Authentication policy SambaAD-Test-Policy already exists.'
    Set-ADAuthenticationPolicy SambaAD-Test-Policy -Enforce $true -RollingNTLMSecret Required -UserTGTLifetimeMins 60 -UserAllowedToAuthenticateFrom $null -ServiceAllowedNTLMNetworkAuthentication $true
    $read = Get-ADAuthenticationPolicy SambaAD-Test-Policy -Properties *
    Assert-Live 'Set-ADAuthenticationPolicy' ($read.Enforce -eq $true -and $read.RollingNTLMSecret -eq 'Required' -and $read.UserTGTLifetimeMins -eq 60 -and
        $null -eq $read.UserAllowedToAuthenticateFrom -and $read.ServiceAllowedNTLMNetworkAuthentication -eq $true -and $read.UserAllowedToAuthenticateTo -eq $to)
    Assert-Live 'authentication policies by filter' ((@(Get-ADAuthenticationPolicy -Filter "UserTGTLifetimeMins -eq 60 -and Name -like 'SambaAD-Test-*'").Name -join ',') -eq 'SambaAD-Test-Policy' -and
        (@(Get-ADAuthenticationPolicy -Filter "RollingNTLMSecret -eq 'Required' -and Name -like 'SambaAD-Test-*'").Name -join ',') -eq 'SambaAD-Test-Policy')
    Assert-Refused 'TGT lifetime above the maximum, as samba-tool' { Set-ADAuthenticationPolicy SambaAD-Test-Policy -ServiceTGTLifetimeMins 44 } 'ArgumentException' 'must be between 45 and 2147483647'

    # Protection from accidental deletion: the deny samba-tool's protect
    # writes, on the object only, its container left as it is.
    $policiesDn = "CN=AuthN Policies,CN=AuthN Policy Configuration,$servicesDn"
    $containerBefore = [Convert]::ToBase64String((Get-ADObject $policiesDn -Properties nTSecurityDescriptor).nTSecurityDescriptor)
    New-ADAuthenticationPolicy SambaAD-Test-Protected -ProtectedFromAccidentalDeletion $true
    Assert-Live 'protected policy' ((Get-ADAuthenticationPolicy SambaAD-Test-Protected -Properties ProtectedFromAccidentalDeletion).ProtectedFromAccidentalDeletion -eq $true -and
        [Convert]::ToBase64String((Get-ADObject $policiesDn -Properties nTSecurityDescriptor).nTSecurityDescriptor) -eq $containerBefore)
    Assert-Refused 'protected policy not removed' { Remove-ADAuthenticationPolicy SambaAD-Test-Protected -Confirm:$false } 'ADAccessDeniedException' 'protected from accidental deletion'
    Assert-Refused 'protected policy not removed by Remove-ADObject' { Remove-ADObject (Get-ADAuthenticationPolicy SambaAD-Test-Protected).DistinguishedName -Confirm:$false } 'ADAccessDeniedException' 'protected from accidental deletion'
    Set-ADAuthenticationPolicy SambaAD-Test-Protected -ProtectedFromAccidentalDeletion $false
    Remove-ADAuthenticationPolicy SambaAD-Test-Protected -Confirm:$false
    Assert-Live 'unprotected policy removed' (@(Get-ADAuthenticationPolicy -Filter "Name -eq 'SambaAD-Test-Protected'").Count -eq 0 -and
        [Convert]::ToBase64String((Get-ADObject $policiesDn -Properties nTSecurityDescriptor).nTSecurityDescriptor) -eq $containerBefore)

    # Silos, with a user and a computer of the test only.
    $silo = New-ADAuthenticationPolicySilo SambaAD-Test-Silo -UserAuthenticationPolicy SambaAD-Test-Policy -ComputerAuthenticationPolicy $policy.DistinguishedName -Description 'silo' -PassThru
    $read = Get-ADAuthenticationPolicySilo SambaAD-Test-Silo -Properties *
    Assert-Live 'New-ADAuthenticationPolicySilo' ($silo -is [SambaAD.Management.ADAuthenticationPolicySilo] -and $read.Enforce -eq $false -and
        $read.UserAuthenticationPolicy -eq $policy.DistinguishedName -and $read.ComputerAuthenticationPolicy -eq $policy.DistinguishedName -and
        $null -eq $read.ServiceAuthenticationPolicy -and $read.Description -eq 'silo')
    Assert-Refused 'silo name taken, as samba-tool' { New-ADAuthenticationPolicySilo SambaAD-Test-Silo } 'ADIdentityAlreadyExistsException' 'Authentication silo SambaAD-Test-Silo already exists.'
    $siloUser = New-ADUser -Name 'Silo User' -SamAccountName sadtest-silouser -Path $base -PassThru
    $siloComputer = New-ADComputer -Name sadtest-silopc -Path $base -PassThru
    Assert-Live 'silo accounts under the test OU' ($siloUser.DistinguishedName -like "*,$base" -and $siloComputer.DistinguishedName -like "*,$base")
    Grant-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account sadtest-silouser
    Grant-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account 'sadtest-silopc$'
    $members = @((Get-ADAuthenticationPolicySilo SambaAD-Test-Silo).Members)
    Assert-Live 'Grant-ADAuthenticationPolicySiloAccess' ($members.Count -eq 2 -and $members -contains $siloUser.DistinguishedName -and $members -contains $siloComputer.DistinguishedName)
    Assert-Refused 'access granted twice, as samba-tool' { Grant-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account sadtest-silouser } 'ADException' 'Failed to grant access to silo member'
    Set-ADAccountAuthenticationPolicySilo sadtest-silouser -AuthenticationPolicySilo SambaAD-Test-Silo -AuthenticationPolicy SambaAD-Test-Policy
    $read = Get-ADUser sadtest-silouser -Properties AuthenticationPolicySilo, AuthenticationPolicy
    Assert-Live 'Set-ADAccountAuthenticationPolicySilo' ("$($read.AuthenticationPolicySilo)" -eq $silo.DistinguishedName -and "$($read.AuthenticationPolicy)" -eq $policy.DistinguishedName)
    Assert-Live 'silo and policy back links' (@((Get-ADAuthenticationPolicySilo SambaAD-Test-Silo -Properties AppliesTo).AppliesTo) -contains $siloUser.DistinguishedName -and
        @((Get-ADAuthenticationPolicy SambaAD-Test-Policy -Properties AppliesTo).AppliesTo) -contains $siloUser.DistinguishedName)
    Revoke-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account 'sadtest-silopc$' -Confirm:$false
    $warnings = @(Set-ADAccountAuthenticationPolicySilo 'sadtest-silopc$' -AuthenticationPolicySilo SambaAD-Test-Silo 3>&1)
    Assert-Live 'an account assigned to a silo it is not a member of is warned of' ($warnings.Count -eq 1 -and "$($warnings[0])" -like '*not one of its members*') "got $warnings"
    Assert-Refused 'access revoked twice, as samba-tool' { Revoke-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account 'sadtest-silopc$' -Confirm:$false } 'ADException' 'Failed to revoke silo member'
    Set-ADAuthenticationPolicySilo SambaAD-Test-Silo -Enforce $true -ComputerAuthenticationPolicy $null -Description 'enforced'
    $read = Get-ADAuthenticationPolicySilo SambaAD-Test-Silo -Properties Description
    Assert-Live 'Set-ADAuthenticationPolicySilo' ($read.Enforce -eq $true -and $null -eq $read.ComputerAuthenticationPolicy -and $read.Description -eq 'enforced')
    Assert-Live 'silos by filter' ((@(Get-ADAuthenticationPolicySilo -Filter "UserAuthenticationPolicy -eq 'SambaAD-Test-Policy'").Name -join ',') -eq 'SambaAD-Test-Silo')
    Assert-Refused 'back link not written' { Set-ADAuthenticationPolicySilo SambaAD-Test-Silo -Replace @{ 'msDS-AssignedAuthNPolicySiloBL' = $siloUser.DistinguishedName } } 'ADException'

    # Unassigned and revoked first, then everything removed.
    Set-ADAccountAuthenticationPolicySilo sadtest-silouser -AuthenticationPolicySilo $null -AuthenticationPolicy $null
    Set-ADAccountAuthenticationPolicySilo 'sadtest-silopc$' -AuthenticationPolicySilo $null
    Revoke-ADAuthenticationPolicySiloAccess SambaAD-Test-Silo -Account sadtest-silouser -Confirm:$false
    $read = Get-ADUser sadtest-silouser -Properties AuthenticationPolicySilo, AuthenticationPolicy
    Assert-Live 'accounts unassigned and revoked' ($null -eq $read.AuthenticationPolicySilo -and $null -eq $read.AuthenticationPolicy -and
        $null -eq (Get-ADComputer sadtest-silopc -Properties AuthenticationPolicySilo).AuthenticationPolicySilo -and
        @((Get-ADAuthenticationPolicySilo SambaAD-Test-Silo).Members).Count -eq 0)
    Remove-ADAuthenticationPolicySilo SambaAD-Test-Silo -Confirm:$false
    Remove-ADAuthenticationPolicy SambaAD-Test-Policy -Confirm:$false
    Remove-ADCentralAccessPolicy SambaAD-Test-CAP -Confirm:$false
    Remove-ADCentralAccessPolicy SambaAD-Test-CAP2 -Confirm:$false
    Remove-ADCentralAccessRule SambaAD-Test-Rule -Confirm:$false
    Remove-ADClaimTransformPolicy SambaAD-Test-Transform -Confirm:$false
    Remove-ADClaimTransformPolicy SambaAD-Test-Transform2 -Confirm:$false
    Remove-ADResourcePropertyList SambaAD-Test-List -Confirm:$false
    Remove-ADResourceProperty SambaAD-Test-Property -Confirm:$false
    Remove-ADResourceProperty SambaAD-Test-Property2 -Confirm:$false
    Remove-ADClaimType SambaAD-Test-Issued -WhatIf
    Assert-Live 'Remove-ADClaimType -WhatIf keeps it' (@(Get-ADClaimType -Filter "DisplayName -eq 'SambaAD-Test-Issued'").Count -eq 1)
    Remove-ADClaimType SambaAD-Test-Issued -Force
    Remove-ADClaimType SambaAD-Test-Certificate -Confirm:$false
    Remove-ADClaimType SambaAD-Test-Title2 -Confirm:$false
    Assert-Live 'objects of the Services container removed' (@(& $findServices).Count -eq 0)
    Remove-ADUser sadtest-silouser -Confirm:$false
    Remove-ADComputer sadtest-silopc -Confirm:$false

    # Removal.
    Remove-ADUser sadtest-template -Confirm:$false
    Remove-ADComputer sadtest-pc -Confirm:$false
    Remove-ADGroup sadtest-grp -Confirm:$false
    Remove-ADUser sadtest-user -WhatIf
    Assert-Live 'Remove -WhatIf keeps the object' ($null -ne (Get-ADUser sadtest-user))
    Assert-Refused 'removed user is gone' { Get-ADUser sadtest-template } 'ADIdentityNotFoundException'
    New-ADUser -Name 'Protected' -SamAccountName sadtest-protected -Path $sub
    Set-ADObject "CN=Protected,$sub" -ProtectedFromAccidentalDeletion $true
    Remove-ADOrganizationalUnit $sub -Recursive -Confirm:$false
    Assert-Live 'tree delete removes protected children' (@(Get-ADOrganizationalUnit -LDAPFilter '(ou=Sub)' -SearchBase $base).Count -eq 0)
}
catch {
    $script:failures.Add("stopped: $($_.Exception.GetType().Name): $_ $($_.ScriptStackTrace)")
}
finally {
    foreach ($object in & $findTopology) {
        try {
            if ($object.ObjectClass -eq 'site') {
                Remove-ADReplicationSite $object.DistinguishedName -Confirm:$false
            } else {
                Remove-ADObject $object.DistinguishedName -Recursive -Confirm:$false
            }
        } catch {
            $script:failures.Add("cleanup: $($object.DistinguishedName): $_")
        }
    }
    if ((& $findTopology).Count -gt 0) {
        $script:failures.Add('cleanup: a SambaAD-Test topology object is still there')
    }
    foreach ($policy in & $findPolicies) {
        if ((Get-ADFineGrainedPasswordPolicy $policy -Properties ProtectedFromAccidentalDeletion).ProtectedFromAccidentalDeletion) {
            Set-ADFineGrainedPasswordPolicy $policy -ProtectedFromAccidentalDeletion $false
        }
        Remove-ADFineGrainedPasswordPolicy $policy -Confirm:$false
    }
    if ((& $findPolicies).Count -gt 0) {
        $script:failures.Add('cleanup: a SambaAD-Test-PSO password policy is still there')
    }
    # Accounts of the test unassigned, silos revoked, then the objects of the
    # Services container removed, unprotected first where they are.
    $left = & $find
    if ($left) {
        foreach ($account in Get-ADObject -LDAPFilter '(|(msDS-AssignedAuthNPolicySilo=*)(msDS-AssignedAuthNPolicy=*))' -SearchBase $left.DistinguishedName) {
            try {
                Set-ADAccountAuthenticationPolicySilo $account.DistinguishedName -AuthenticationPolicySilo $null -AuthenticationPolicy $null
            } catch {
                $script:failures.Add("cleanup: $($account.DistinguishedName): $_")
            }
        }
    }
    foreach ($object in & $findServices) {
        try {
            if ($object.ObjectClass -eq 'msDS-AuthNPolicySilo') {
                foreach ($member in (Get-ADAuthenticationPolicySilo $object.DistinguishedName).Members) {
                    Revoke-ADAuthenticationPolicySiloAccess $object.DistinguishedName -Account $member -Confirm:$false
                }
            }
            if ($object.ProtectedFromAccidentalDeletion) {
                Set-ADObject $object.DistinguishedName -ProtectedFromAccidentalDeletion $false
            }
            Remove-ADObject $object.DistinguishedName -Confirm:$false
        } catch {
            $script:failures.Add("cleanup: $($object.DistinguishedName): $_")
        }
    }
    if (@(& $findServices).Count -gt 0) {
        $script:failures.Add('cleanup: a SambaAD-Test object of the Services container is still there')
    }
    if ($left) {
        foreach ($object in Get-ADObject -LDAPFilter '(objectClass=*)' -SearchBase $left.DistinguishedName -Properties ProtectedFromAccidentalDeletion) {
            if ($object.ProtectedFromAccidentalDeletion) {
                Set-ADObject $object -ProtectedFromAccidentalDeletion $false
            }
        }
        Remove-ADOrganizationalUnit $left -Recursive -Confirm:$false
    }
    if (& $find) {
        $script:failures.Add('cleanup: OU=SambaAD-Test is still there')
    }
}

if ($script:failures.Count -gt 0) {
    $script:failures | ForEach-Object { Write-Host "FAIL $_" }
    throw "$($script:failures.Count) of $($script:checks) live write checks failed."
}
"Live write tests passed: $($script:checks) checks."
