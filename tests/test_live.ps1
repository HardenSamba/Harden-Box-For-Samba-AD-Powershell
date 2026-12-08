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

    # A pause longer than the server keeps an idle session, after which the
    # module must reconnect by itself: 310 for samba-adws 1.0.4 and later at
    # their default, which end a session after 5 minutes. 0, the default, skips those checks.
    [int]$IdleSeconds = 0,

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

# Runs a call that must write one non-terminating error of a type and return
# nothing, as the Windows cmdlets do for an identity they cannot act on.
function Assert-NonTerminating {
    param([string]$Name, [scriptblock]$Call, [string]$ExceptionType, [string]$Text = '')
    $ErrorActionPreference = 'Continue'
    $stopped = $null
    $results = @()
    try { $results = @(& $Call 2>&1) } catch { $stopped = $_ }
    $errors = @($results | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] })
    $output = @($results | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] })
    Assert-Live $Name ($null -eq $stopped -and $errors.Count -eq 1 -and $output.Count -eq 0 -and
        $errors[0].Exception.GetType().Name -eq $ExceptionType -and "$($errors[0])" -like "*$Text*") "got: stopped $stopped; errors $($errors -join '; '); $($output.Count) objects"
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

$adDomain = Get-ADDomain -Server $Server
Assert-Live 'domain' ($adDomain -is [SambaAD.Management.ADDomain] -and $adDomain.DistinguishedName -eq $domain -and
    $adDomain.DomainSID.Value -match '^S-1-5-21-' -and $adDomain.UsersContainer -like 'CN=Users,*' -and $adDomain.PDCEmulator)
Assert-Live 'domain by NetBIOS name' ((Get-ADDomain $adDomain.NetBIOSName -Server $Server).DNSRoot -eq $adDomain.DNSRoot)
$forest = Get-ADForest -Server $Server
Assert-Live 'forest' ($forest.Domains -contains $adDomain.DNSRoot -and $forest.SchemaMaster -and @($forest.Sites).Count -ge 1)
$controller = Get-ADDomainController -Server $Server
Assert-Live 'domain controller' ($controller.HostName -and $controller.Domain -eq $adDomain.DNSRoot -and $controller.NTDSSettingsObjectDN -like 'CN=NTDS Settings,*')
Assert-Live 'domain controller by name' ((Get-ADDomainController $controller.Name -Server $Server).ServerObjectGuid -eq $controller.ServerObjectGuid)
Assert-Live 'domain controllers by filter' (@(Get-ADDomainController -Filter "Name -eq '$($controller.Name)'" -Server $Server).Count -eq 1)
Assert-Live 'domain controller discovery' ((Get-ADDomainController -Discover -Writable -Server $Server).HostName -eq $controller.HostName)
$policy = Get-ADDefaultDomainPasswordPolicy -Server $Server
Assert-Live 'default password policy' ($policy.MaxPasswordAge -is [timespan] -and $policy.MinPasswordLength -is [int])
Assert-Live 'optional features' (@(Get-ADOptionalFeature -Filter * -Server $Server).Name -contains 'Recycle Bin Feature')
Assert-Live 'trusts read' ($null -eq (Get-ADTrust -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADTrust] }))
$admins = @(Get-ADGroupMember 'Domain Admins' -Server $Server)
Assert-Live 'group members' ($admins.Count -ge 1 -and $admins[0] -is [SambaAD.Management.ADPrincipal])
Assert-Live 'primary group members' (@(Get-ADGroupMember 'Domain Users' -Server $Server).SamAccountName -contains $SamAccountName)
Assert-Live 'recursive members' (@(Get-ADGroupMember 'Administrators' -Recursive -Server $Server | Where-Object ObjectClass -eq 'group').Count -eq 0)
$memberships = @(Get-ADPrincipalGroupMembership $SamAccountName -Server $Server)
Assert-Live 'principal groups' ($memberships.Name -contains 'Domain Users' -and $memberships[0] -is [SambaAD.Management.ADGroup])
Assert-Live 'authorization groups' (@(Get-ADAccountAuthorizationGroup $SamAccountName -Server $Server).SID.Value -contains "$($adDomain.DomainSID.Value)-513")
Assert-Live 'search disabled accounts' ((Search-ADAccount -AccountDisabled -Server $Server | Where-Object Enabled) -eq $null)
Assert-Live 'search users only' ((Search-ADAccount -AccountInactive -UsersOnly -Server $Server | Where-Object ObjectClass -eq 'computer') -eq $null)

# Policies, service accounts and the domain: reads, -WhatIf and refusals
# only. The functional levels, the domain, the forest and the default
# password policy are never written here; each refusal is checked before
# anything is written, and -WhatIf guards it should the check ever pass. The
# levels, the suffixes and the password policy follow the checks of
# samba-tool's "domain level raise", "domain trust namespaces" and "domain
# passwordsettings set".
$domainMode = $adDomain.DomainMode
$forestMode = $forest.ForestMode
$sambaLevels = 2, 3, 4, 5, 6, 7
Assert-Refused 'domain level not raised' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode $domainMode -Server $Server -WhatIf } 'ADException' 'can only be raised'
$lower = [enum]::GetValues([SambaAD.Management.ADDomainMode]) | Where-Object { [int]$_ -in $sambaLevels -and [int]$_ -lt [int]$domainMode } | Select-Object -Last 1
if ($null -ne $lower) {
    Assert-Refused 'domain level lowered' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode $lower -Server $Server -WhatIf } 'ADException' 'can only be raised'
}
Assert-Refused 'domain level unknown to Samba' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode Windows2025Domain -Server $Server -WhatIf } 'ArgumentException' 'Windows Server 2003 to 2016'
Assert-Refused 'Windows 2000 level not set by samba-tool' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode Windows2000Domain -Server $Server -WhatIf } 'ArgumentException' 'Windows Server 2003 to 2016'
Assert-Refused 'interim level unknown to Samba' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode Windows2003InterimDomain -Server $Server -WhatIf } 'ArgumentException' 'Windows Server 2003 to 2016'
$agentLevel = [int](Get-ADObject $controller.NTDSSettingsObjectDN -Properties msDS-Behavior-Version -Server $Server).'msDS-Behavior-Version'
$above = $sambaLevels | Where-Object { $_ -gt $agentLevel -and $_ -gt [int]$domainMode } | Select-Object -First 1
if ($null -ne $above) {
    Assert-Refused 'domain level above the controllers' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode $above -Server $Server -WhatIf } 'ADException' 'run at a lower level'
}
Assert-Refused 'forest level not raised' { Set-ADForestMode $forest.Name -ForestMode $forestMode -Server $Server -WhatIf } 'ADException' 'can only be raised'
$above = $sambaLevels | Where-Object { $_ -gt [int]$domainMode -and $_ -gt [int]$forestMode } | Select-Object -First 1
if ($null -ne $above) {
    Assert-Refused 'forest level above the domains' { Set-ADForestMode $forest.Name -ForestMode $above -Server $Server -WhatIf } 'ADException' 'cannot be higher than the functional level of the domain'
}
$lower = [enum]::GetValues([SambaAD.Management.ADForestMode]) | Where-Object { [int]$_ -in $sambaLevels -and [int]$_ -lt [int]$forestMode } | Select-Object -Last 1
if ($null -ne $lower) {
    Assert-Refused 'forest level lowered' { Set-ADForestMode $forest.Name -ForestMode $lower -Server $Server -WhatIf } 'ADException' 'can only be raised'
}
foreach ($mode in 'Windows2000Forest', 'Windows2003InterimForest', 'Windows2025Forest') {
    Assert-Refused "forest level $mode not set by samba-tool" { Set-ADForestMode $forest.Name -ForestMode $mode -Server $Server -WhatIf } 'ArgumentException' 'Windows Server 2003 to 2016'
}
Assert-Refused 'UnknownDomain is no level' { Set-ADDomainMode $adDomain.DNSRoot -DomainMode UnknownDomain -Server $Server -WhatIf } 'ArgumentException'
Assert-Refused 'UnknownForest is no level' { Set-ADForestMode $forest.Name -ForestMode UnknownForest -Server $Server -WhatIf } 'ArgumentException'
Assert-Refused 'Set-ADForestMode unknown forest' { Set-ADForestMode 'nowhere.invalid' -ForestMode $forestMode -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Live 'functional levels unchanged' ((Get-ADDomain -Server $Server).DomainMode -eq $domainMode -and (Get-ADForest -Server $Server).ForestMode -eq $forestMode)

$suffix = 'sambaad-test.invalid'
Set-ADDomain $adDomain.DNSRoot -LastLogonReplicationInterval '10' -AllowedDNSSuffixes @{ Add = $suffix } -Server $Server -WhatIf
$after = Get-ADDomain -Server $Server
Assert-Live 'Set-ADDomain -WhatIf writes nothing' ($after.LastLogonReplicationInterval -eq $adDomain.LastLogonReplicationInterval -and @($after.AllowedDNSSuffixes) -notcontains $suffix)
Assert-Refused 'Set-ADDomain interval under a day' { Set-ADDomain $adDomain.DNSRoot -LastLogonReplicationInterval '0:30:00' -Server $Server -WhatIf } 'ArgumentException' 'at least one day'
Assert-Refused 'Set-ADDomain unknown domain' { Set-ADDomain 'nowhere.invalid' -ManagedBy $SamAccountName -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Set-ADForest $forest.Name -UPNSuffixes @{ Add = $suffix } -SPNSuffixes @{ Add = $suffix } -Server $Server -WhatIf
$after = Get-ADForest -Server $Server
Assert-Live 'Set-ADForest -WhatIf writes nothing' (@($after.UPNSuffixes) -notcontains $suffix -and @($after.SPNSuffixes) -notcontains $suffix)
Assert-Refused 'Set-ADForest unknown forest' { Set-ADForest 'nowhere.invalid' -UPNSuffixes @{ Add = $suffix } -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'Set-ADForest wildcard suffix' { Set-ADForest $forest.Name -UPNSuffixes @{ Add = "*.$suffix" } -Server $Server -WhatIf } 'ArgumentException' "should not begin with '*.'"
Assert-Refused 'Set-ADForest suffix added and removed' { Set-ADForest $forest.Name -SPNSuffixes @{ Add = $suffix; Remove = $suffix.ToUpper() } -Server $Server -WhatIf } 'ArgumentException' 'both added to and removed from'
Assert-Refused 'Set-ADForest suffix removed but absent' { Set-ADForest $forest.Name -UPNSuffixes @{ Remove = $suffix } -Server $Server -WhatIf } 'ADException' 'does not have it'
Assert-Refused 'Set-ADForest suffix given twice' { Set-ADForest $forest.Name -SPNSuffixes @{ Replace = $suffix, $suffix.ToUpper() } -Server $Server -WhatIf } 'ArgumentException' 'given twice'
$length = if ($policy.MinPasswordLength -ge 14) { 13 } else { $policy.MinPasswordLength + 1 }
Set-ADDefaultDomainPasswordPolicy $adDomain.DNSRoot -MinPasswordLength $length -ComplexityEnabled (-not $policy.ComplexityEnabled) -LockoutThreshold 99 -LockoutDuration 0 -Server $Server -WhatIf
$after = Get-ADDefaultDomainPasswordPolicy -Server $Server
Assert-Live 'Set-ADDefaultDomainPasswordPolicy -WhatIf writes nothing' ($after.MinPasswordLength -eq $policy.MinPasswordLength -and
    $after.ComplexityEnabled -eq $policy.ComplexityEnabled -and $after.LockoutThreshold -eq $policy.LockoutThreshold -and
    $after.LockoutDuration -eq $policy.LockoutDuration)
Assert-Refused 'Set-ADDefaultDomainPasswordPolicy unknown domain' { Set-ADDefaultDomainPasswordPolicy 'nowhere.invalid' -MinPasswordLength 14 -Server $Server -WhatIf } 'ADIdentityNotFoundException'
$bounds = @(
    @{ Name = 'PasswordHistoryCount'; Below = -1; Above = 25; Text = 'range of 0 to 24' }
    @{ Name = 'MinPasswordLength'; Below = -1; Above = 15; Text = 'range of 0 to 14' }
    @{ Name = 'MinPasswordAge'; Below = [TimeSpan]::FromDays(-1); Above = [TimeSpan]::FromDays(999); Text = 'range of 0 to 998 days' }
    @{ Name = 'MaxPasswordAge'; Below = [TimeSpan]::FromDays(-1); Above = [TimeSpan]::FromDays(1000); Text = 'range of 0 to 999 days' }
    @{ Name = 'LockoutDuration'; Below = [TimeSpan]::FromMinutes(-1); Above = [TimeSpan]::FromMinutes(100000); Text = 'range of 0 to 99999 minutes' }
    @{ Name = 'LockoutObservationWindow'; Below = [TimeSpan]::FromMinutes(-1); Above = [TimeSpan]::FromMinutes(100000); Text = 'range of 0 to 99999 minutes' }
)
foreach ($bound in $bounds) {
    foreach ($side in 'Below', 'Above') {
        $arguments = @{ Identity = $adDomain.DNSRoot; Server = $Server; WhatIf = $true; $bound.Name = $bound[$side] }
        Assert-Refused "$($bound.Name) $($side.ToLower()) its range" { Set-ADDefaultDomainPasswordPolicy @arguments } 'ArgumentException' $bound.Text
    }
}
Assert-Refused 'minimum age not below the maximum' { Set-ADDefaultDomainPasswordPolicy $adDomain.DNSRoot -MinPasswordAge 5.00:00:00 -MaxPasswordAge 5.00:00:00 -Server $Server -WhatIf } 'ArgumentException' 'must be greater than MinPasswordAge'
if ($policy.MaxPasswordAge -ne [TimeSpan]::Zero -and $policy.MaxPasswordAge -le [TimeSpan]::FromDays(998)) {
    Assert-Refused 'minimum age not below the domain maximum' { Set-ADDefaultDomainPasswordPolicy $adDomain.DNSRoot -MinPasswordAge $policy.MaxPasswordAge -Server $Server -WhatIf } 'ArgumentException' 'must be greater than MinPasswordAge'
}
Assert-Refused 'password setting cleared' { Set-ADDefaultDomainPasswordPolicy $adDomain.DNSRoot -ComplexityEnabled $null -Server $Server -WhatIf } 'ArgumentException' 'cannot be cleared'

Assert-Refused 'delegated managed service account' { New-ADServiceAccount sadtest-dmsa -DNSHostName "sadtest-dmsa.$($adDomain.DNSRoot)" -CreateDelegatedServiceAccount -Server $Server -WhatIf } 'ADNotSupportedException' 'delegated managed service accounts'
Assert-Live 'fine-grained password policies read' ($null -eq (Get-ADFineGrainedPasswordPolicy -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADFineGrainedPasswordPolicy] }))
Assert-Live 'service accounts read' ($null -eq (Get-ADServiceAccount -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADServiceAccount] }))

# The password replication policy belongs to read-only controllers: for a
# writable one each cmdlet writes a non-terminating error and returns nothing.
if (-not $controller.IsReadOnly) {
    $writable = 'not a read-only domain controller'
    Assert-NonTerminating 'PRP of a writable controller' { Get-ADDomainControllerPasswordReplicationPolicy $controller.Name -Denied -Server $Server } 'ADException' $writable
    Assert-NonTerminating 'PRP usage of a writable controller' { Get-ADDomainControllerPasswordReplicationPolicyUsage $controller.Name -AuthenticatedAccounts -Server $Server } 'ADException' $writable
    Assert-NonTerminating 'resultant PRP on a writable controller' { Get-ADAccountResultantPasswordReplicationPolicy $SamAccountName $controller.Name -Server $Server } 'ADException' $writable
    Assert-NonTerminating 'PRP added on a writable controller' { Add-ADDomainControllerPasswordReplicationPolicy $controller.Name -AllowedList $SamAccountName -Server $Server -WhatIf } 'ADException' $writable
    Assert-NonTerminating 'PRP removed on a writable controller' { Remove-ADDomainControllerPasswordReplicationPolicy $controller.Name -DeniedList $SamAccountName -Server $Server -WhatIf } 'ADException' $writable
    Assert-NonTerminating 'PRP of the -Server controller' { Add-ADDomainControllerPasswordReplicationPolicy -DeniedList $SamAccountName -Server $Server -WhatIf } 'ADException' $writable
}

# Topology: sites, subnets, site links, bridges and connections read, and
# their writes refused or run with -WhatIf only. No site, subnet, link or
# connection of the domain is written here, nor any operations master role
# or server moved: each refusal comes before anything is sent, and -WhatIf
# guards it should the check ever pass. The site and subnet checks follow
# samba-tool's "sites" commands.
$configuration = $root.configurationNamingContext
$sitesDn = "CN=Sites,$configuration"
$site = Get-ADReplicationSite -Server $Server
Assert-Live 'site of the -Server controller' ($site -is [SambaAD.Management.ADReplicationSite] -and $site.Name -eq $controller.Site) "got $($site.Name)"
$siteDefaults = 'AutomaticInterSiteTopologyGenerationEnabled', 'AutomaticTopologyGenerationEnabled', 'Description', 'DistinguishedName',
    'InterSiteTopologyGenerator', 'ManagedBy', 'Name', 'ObjectClass', 'ObjectGUID', 'RedundantServerTopologyEnabled', 'ReplicationSchedule',
    'ScheduleHashingEnabled', 'TopologyCleanupEnabled', 'TopologyDetectStaleEnabled', 'TopologyMinimumHopsEnabled', 'UniversalGroupCachingEnabled',
    'UniversalGroupCachingRefreshSite', 'WindowsServer2000BridgeheadSelectionMethodEnabled', 'WindowsServer2000KCCISTGSelectionBehaviorEnabled',
    'WindowsServer2003KCCBehaviorEnabled', 'WindowsServer2003KCCIgnoreScheduleEnabled', 'WindowsServer2003KCCSiteLinkBridgingEnabled'
Assert-Live 'site default property set' ((@($site.PropertyNames) -join ',') -eq ($siteDefaults -join ',')) "got $(@($site.PropertyNames) -join ',')"
$siteOptions = [int](Get-ADObject "CN=NTDS Site Settings,$($site.DistinguishedName)" -Properties options -Server $Server).options
Assert-Live 'site flags read from the NTDS Site Settings options' ($site.AutomaticTopologyGenerationEnabled -eq (($siteOptions -band 0x1) -eq 0) -and
    $site.UniversalGroupCachingEnabled -eq (($siteOptions -band 0x20) -ne 0) -and $site.TopologyCleanupEnabled -eq (($siteOptions -band 0x2) -eq 0))
Assert-Live 'site by name, DN and GUID' ((Get-ADReplicationSite $site.Name -Server $Server).ObjectGUID -eq $site.ObjectGUID -and
    (Get-ADReplicationSite $site.DistinguishedName -Server $Server).Name -eq $site.Name -and
    (Get-ADReplicationSite $site.ObjectGUID -Server $Server).DistinguishedName -eq $site.DistinguishedName)
Assert-Live 'sites by filter' (@(Get-ADReplicationSite -Filter * -Server $Server).Name -contains $site.Name -and
    @(Get-ADReplicationSite -Filter "Name -eq '$($site.Name)'" -Server $Server).Count -eq 1)
if ($null -ne $site.ReplicationSchedule) {
    $copy = [SambaAD.Management.ActiveDirectorySchedule]::FromBytes($site.ReplicationSchedule.ToBytes())
    Assert-Live 'schedule decoded and encoded again' ([Convert]::ToBase64String($copy.ToBytes()) -eq
        [Convert]::ToBase64String((Get-ADObject "CN=NTDS Site Settings,$($site.DistinguishedName)" -Properties schedule -Server $Server).schedule))
}
$links = @(Get-ADReplicationSiteLink -Filter * -Server $Server)
Assert-Live 'site links read' ($links.Count -ge 1 -and $null -eq ($links | Where-Object { $_ -isnot [SambaAD.Management.ADReplicationSiteLink] -or @($_.SitesIncluded).Count -eq 0 -or $_.Cost -isnot [int] }))
Assert-Live 'site link default property set' ((@($links[0].PropertyNames) -join ',') -eq 'Cost,DistinguishedName,Name,ObjectClass,ObjectGUID,ReplicationFrequencyInMinutes,SitesIncluded')
$linkRead = Get-ADReplicationSiteLink $links[0].Name -Properties InterSiteTransportProtocol, ReplicationSchedule -Server $Server
Assert-Live 'site link transport' ($linkRead.InterSiteTransportProtocol -is [SambaAD.Management.ADInterSiteTransportProtocolType] -and
    $linkRead.DistinguishedName -like "*,CN=$($linkRead.InterSiteTransportProtocol),CN=Inter-Site Transports,$sitesDn")
Assert-Live 'site links by cost' (@(Get-ADReplicationSiteLink -Filter "Cost -eq $($links[0].Cost)" -Server $Server).Name -contains $links[0].Name)
Assert-Live 'bridges read' ($null -eq (Get-ADReplicationSiteLinkBridge -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADReplicationSiteLinkBridge] }))
Assert-Live 'subnets read' ($null -eq (Get-ADReplicationSubnet -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADReplicationSubnet] }))
$connections = @(Get-ADReplicationConnection -Server $Server)
Assert-Live 'connections read' ($null -eq ($connections | Where-Object { $_ -isnot [SambaAD.Management.ADReplicationConnection] -or $_.AutoGenerated -isnot [bool] }))
Assert-Live 'connections by generation and source' (@(Get-ADReplicationConnection -Filter 'AutoGenerated -eq $true' -Server $Server).Count -eq
    @($connections | Where-Object AutoGenerated).Count -and
    @(Get-ADReplicationConnection -Filter "ReplicateFromDirectoryServer -eq '$($controller.Name)'" -Server $Server).Count -eq
    @($connections | Where-Object ReplicateFromDirectoryServer -eq $controller.NTDSSettingsObjectDN).Count)
Assert-Refused 'missing site' { Get-ADReplicationSite 'SambaAD-Test-NoSuchSite' -Server $Server } 'ADIdentityNotFoundException' 'SambaAD-Test-NoSuchSite'
Assert-Refused 'missing connection' { Get-ADReplicationConnection ([guid]::NewGuid()) -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'site setting in a filter' { Get-ADReplicationSite -Filter 'UniversalGroupCachingEnabled -eq $true' -Server $Server } 'FilterException' 'NTDS Site Settings'
Assert-Refused 'transport in a filter' { Get-ADReplicationSiteLink -Filter "InterSiteTransportProtocol -eq 'IP'" -Server $Server } 'FilterException' 'transport container'
Assert-Refused 'site name taken, as samba-tool sites create' { New-ADReplicationSite -Name $site.Name -Server $Server -WhatIf } 'ADIdentityAlreadyExistsException' 'samba-tool sites create'
Assert-Refused 'site with servers, as samba-tool sites remove' { Remove-ADReplicationSite $site.Name -Server $Server -WhatIf -Confirm:$false } 'ADException' 'still has servers'
Assert-Refused 'subnet of a missing site' { New-ADReplicationSubnet -Name '192.0.2.0/24' -Site 'SambaAD-Test-NoSuchSite' -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'SambaAD-Test-NoSuchSite'
if (@(Get-ADReplicationSubnet -Filter "Name -eq '198.51.100.0/24'" -Server $Server).Count -eq 0) {
    Assert-Refused 'missing subnet set' { Set-ADReplicationSubnet '198.51.100.0/24' -Site $site.Name -Server $Server -WhatIf } 'ADIdentityNotFoundException'
    Assert-Refused 'missing subnet removed' { Remove-ADReplicationSubnet '198.51.100.0/24' -Server $Server -WhatIf -Confirm:$false } 'ADIdentityNotFoundException'
}
Assert-Refused 'site link to a missing site' { New-ADReplicationSiteLink 'SambaAD-Test-Link' -SitesIncluded 'SambaAD-Test-NoSuchSite' -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'bridge of a missing link' { New-ADReplicationSiteLinkBridge 'SambaAD-Test-Bridge' -SiteLinksIncluded 'SambaAD-Test-NoSuchLink' -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'missing connection set' { Set-ADReplicationConnection ([guid]::NewGuid()) -ReplicateFromDirectoryServer $controller.Name -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'server moved to a missing site' { Move-ADDirectoryServer $controller.Name -Site 'SambaAD-Test-NoSuchSite' -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'missing server moved' { Move-ADDirectoryServer 'SambaAD-Test-NoSuchServer' -Site $site.Name -Server $Server -WhatIf } 'ADIdentityNotFoundException'
$moved = $null
try { Move-ADDirectoryServer $controller.Name -Site $controller.Site -Server $Server -WhatIf } catch { $moved = $_ }
Assert-Live 'server already in the site is left alone' ($null -eq $moved -and (Get-ADDomainController -Server $Server).ServerObjectDN -eq $controller.ServerObjectDN) "got $moved"
# The roles the controller holds are left as they are, with -Force as well;
# one it does not hold cannot be transferred, since samba-adws cannot send the
# rootDSE operation, and -Force -WhatIf seizes nothing. No role is moved.
$held = @($controller.OperationMasterRoles)
if ($held.Count -gt 0) {
    $roleCall = $null
    $passed = $null
    try { $passed = Move-ADDirectoryServerOperationMasterRole $controller.Name -OperationMasterRole $held -PassThru -Server $Server -WhatIf -Confirm:$false } catch { $roleCall = $_ }
    Assert-Live 'roles already held are left alone' ($null -eq $roleCall -and $passed.NTDSSettingsObjectDN -eq $controller.NTDSSettingsObjectDN -and
        (@((Get-ADDomainController -Server $Server).OperationMasterRoles) -join ',') -eq ($held -join ',')) "got $roleCall"
    $roleCall = $null
    try { Move-ADDirectoryServerOperationMasterRole $controller.Name -OperationMasterRole $held -Force -Server $Server -WhatIf -Confirm:$false } catch { $roleCall = $_ }
    Assert-Live 'roles already held are left alone with -Force' ($null -eq $roleCall -and
        (@((Get-ADDomainController -Server $Server).OperationMasterRoles) -join ',') -eq ($held -join ',')) "got $roleCall"
}
$notHeld = @([SambaAD.Management.ADOperationMasterRole].GetEnumValues() | Where-Object { $held -notcontains $_ })
if ($notHeld.Count -gt 0) {
    Assert-Refused 'role transfers refused' { Move-ADDirectoryServerOperationMasterRole $controller.Name -OperationMasterRole $notHeld -Server $Server -WhatIf -Confirm:$false } 'ADNotSupportedException' 'samba-adws'
    Move-ADDirectoryServerOperationMasterRole $controller.Name -OperationMasterRole $notHeld -Force -Server $Server -WhatIf -Confirm:$false
    Assert-Live 'role seizure -WhatIf seizes nothing' ((@((Get-ADDomainController -Server $Server).OperationMasterRoles) -join ',') -eq ($held -join ','))
}
Assert-Refused 'roles moved to a missing controller' { Move-ADDirectoryServerOperationMasterRole 'SambaAD-Test-NoSuchServer' -OperationMasterRole PDCEmulator -Server $Server -WhatIf -Confirm:$false } 'ADIdentityNotFoundException'

if ($IdleSeconds -gt 0) {
    # Reads after a pause longer than the server keeps an idle session.
    Start-Sleep -Seconds $IdleSeconds
    Assert-Live "reads after $IdleSeconds seconds idle" ((Get-ADUser $SamAccountName -Server $Server).DistinguishedName -eq $dn -and
        (Get-ADRootDSE -Server $Server).defaultNamingContext -eq $domain)
    # A search whose first page the pipeline holds as long: the server ends
    # the session, and the enumeration with it, so the next page must stop
    # with the server's fault, not as a server that cannot be reached.
    $first = $true
    $held = @()
    $record = $null
    try {
        Get-ADObject -LDAPFilter '(objectClass=*)' -ResultPageSize 2 -ResultSetSize 4 -Server $Server |
            ForEach-Object { if ($first) { $first = $false; Start-Sleep -Seconds $IdleSeconds }; $held += $_ }
    } catch { $record = $_ }
    $got = if ($null -eq $record) { 'no error' } else { "$($record.Exception.GetType().Name): $record" }
    Assert-Live "a search held $IdleSeconds seconds" ($null -ne $record -and $record.Exception.GetType().Name -eq 'ADException' -and
        "$record" -like '*enumeration context*' -and $held.Count -eq 2) "got $($held.Count) objects, $got"
}

# Claims, central access and authentication policies: the objects of the
# Services container read, and their writes refused before anything is sent,
# with -WhatIf as well. Nothing here is written; the built-in claim type,
# value types, resource properties and list are only read, and no account is
# named but one that does not exist.
$servicesDn = "CN=Services,$configuration"
$claimTypes = @(Get-ADClaimType -Filter * -Server $Server)
Assert-Live 'claim types read' ($null -eq ($claimTypes | Where-Object { $_ -isnot [SambaAD.Management.ADClaimType] -or $_.ValueType -isnot [SambaAD.Management.ADClaimValueType] }))
$siloClaim = $claimTypes | Where-Object DisplayName -eq 'AuthenticationSilo'
if ($siloClaim) {
    Assert-Live 'claim type default property set' ((@($siloClaim.PropertyNames) -join ',') -eq
        'AppliesToClasses,Description,DisplayName,DistinguishedName,Enabled,ID,IsSingleValued,Name,ObjectClass,ObjectGUID,RestrictValues,SourceAttribute,SourceOID,SourceTransformPolicy,SuggestedValues,ValueType') "got $(@($siloClaim.PropertyNames) -join ',')"
    Assert-Live 'claim type by display name, ID and GUID' ((Get-ADClaimType AuthenticationSilo -Server $Server).ObjectGUID -eq $siloClaim.ObjectGUID -and
        (Get-ADClaimType $siloClaim.ID -Server $Server).ObjectGUID -eq $siloClaim.ObjectGUID -and
        (Get-ADClaimType $siloClaim.ObjectGUID -Server $Server).ID -eq 'ad://ext/AuthenticationSilo')
    Assert-Live 'claim types by value type' (@(Get-ADClaimType -Filter "ValueType -eq 'String'" -Server $Server).ID -contains $siloClaim.ID)
    Assert-Refused 'claim type display name taken, as samba-tool claim-type create' {
        New-ADClaimType AuthenticationSilo -SourceAttribute title -Server $Server -WhatIf } 'ADIdentityAlreadyExistsException' 'Claim type AuthenticationSilo already exists.'
}
$valueTypes = @(Get-ADResourcePropertyValueType -Filter * -Server $Server)
Assert-Live 'value types read' ($valueTypes.Count -ge 1 -and $null -eq ($valueTypes | Where-Object { $_ -isnot [SambaAD.Management.ADResourcePropertyValueType] -or $_.IsSingleValued -isnot [bool] }))
Assert-Live 'value types by value type' ((@(Get-ADResourcePropertyValueType -Filter "ValueType -eq 'Boolean'" -Server $Server).Name -join ',') -eq
    (@($valueTypes | Where-Object ValueType -eq 'Boolean').Name -join ','))
$properties = @(Get-ADResourceProperty -Filter * -Server $Server)
Assert-Live 'resource properties read' ($null -eq ($properties | Where-Object { $_ -isnot [SambaAD.Management.ADResourceProperty] }))
$department = $properties | Where-Object Name -eq 'Department_MS'
if ($department) {
    Assert-Live 'resource property by display name' ((Get-ADResourceProperty Department -Server $Server).ObjectGUID -eq $department.ObjectGUID)
    $yesNo = "CN=MS-DS-YesNo,CN=Value Types,CN=Claims Configuration,$servicesDn"
    Assert-Live 'resource properties by value type, named or by DN' ((@(Get-ADResourceProperty -Filter "ResourcePropertyValueType -eq 'MS-DS-YesNo'" -Server $Server).Name -join ',') -eq
        (@($properties | Where-Object ResourcePropertyValueType -eq $yesNo).Name -join ',') -and
        (@(Get-ADResourceProperty -Filter "ResourcePropertyValueType -eq '$yesNo'" -Server $Server).Count -eq @($properties | Where-Object ResourcePropertyValueType -eq $yesNo).Count))
}
$lists = @(Get-ADResourcePropertyList -Filter * -Server $Server)
Assert-Live 'resource property lists read' ($null -eq ($lists | Where-Object { $_ -isnot [SambaAD.Management.ADResourcePropertyList] }))
Assert-Live 'central access policies read' ($null -eq (Get-ADCentralAccessPolicy -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADCentralAccessPolicy] }))
Assert-Live 'central access rules read' ($null -eq (Get-ADCentralAccessRule -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADCentralAccessRule] }))
Assert-Live 'claims transformation policies read' ($null -eq (Get-ADClaimTransformPolicy -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADClaimTransformPolicy] }))
Assert-Live 'authentication policies read' ($null -eq (Get-ADAuthenticationPolicy -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADAuthenticationPolicy] }))
Assert-Live 'authentication policy silos read' ($null -eq (Get-ADAuthenticationPolicySilo -Filter * -Server $Server | Where-Object { $_ -isnot [SambaAD.Management.ADAuthenticationPolicySilo] }))
Assert-Refused 'missing claim type' { Get-ADClaimType 'SambaAD-Test-NoClaim' -Server $Server } 'ADIdentityNotFoundException' 'SambaAD-Test-NoClaim'
Assert-Refused 'claim of a missing attribute, as samba-tool' { New-ADClaimType SambaAD-Test-Claim -SourceAttribute sambaadTestNoAttribute -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'Could not locate sambaadTestNoAttribute in attribute schema.'
Assert-Refused 'claim of an attribute of no claim syntax, as samba-tool' { New-ADClaimType SambaAD-Test-Claim -SourceAttribute objectSid -Server $Server -WhatIf } 'ArgumentException' 'Unable to process attribute syntax 2.5.5.17'
Assert-Refused 'claim of a missing class, as samba-tool' { New-ADClaimType SambaAD-Test-Claim -SourceAttribute title -AppliesToClasses sambaadTestNoClass -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'Could not locate sambaadTestNoClass in class schema.'
Assert-Refused 'claim multi-valued from a single-valued attribute' { New-ADClaimType SambaAD-Test-Claim -SourceAttribute title -IsSingleValued $false -Server $Server -WhatIf } 'ArgumentException' 'IsSingleValued cannot be $false'
Assert-Refused 'claim type ID not of the form' { New-ADClaimType SambaAD-Test-Claim -SourceAttribute title -ID 'no-slash' -Server $Server -WhatIf } 'ArgumentException' 'is not a claim type ID'
Assert-Refused 'claim for a transformation policy of no value type' { New-ADClaimType SambaAD-Test-Claim -SourceTransformPolicy -ValueType Invalid -Server $Server -WhatIf } 'ArgumentException' 'ValueType Invalid'
Assert-Refused 'resource property of a missing value type' { New-ADResourceProperty SambaAD-Test-Property -ResourcePropertyValueType SambaAD-Test-NoType -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'resource property ID not of the form' { New-ADResourceProperty SambaAD-Test-Property -ID 'nounderscore' -ResourcePropertyValueType MS-DS-Text -Server $Server -WhatIf } 'ArgumentException' 'is not a resource property ID'
Assert-Refused 'members added to a missing list' { Add-ADResourcePropertyListMember 'SambaAD-Test-NoList' -Members Department_MS -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'central access rule of a bad SDDL' { New-ADCentralAccessRule SambaAD-Test-Rule -CurrentAcl 'garbage' -Server $Server -WhatIf } 'SddlException' "position 0 of 'garbage'"
Assert-Refused 'central access rule of a bad condition' { New-ADCentralAccessRule SambaAD-Test-Rule -ResourceCondition 'not a condition' -Server $Server -WhatIf } 'ArgumentException' 'is not a conditional expression'
Assert-Refused 'transformation rules that would end their CDATA' { New-ADClaimTransformPolicy SambaAD-Test-Transform -Rule 'x]]>y' -Server $Server -WhatIf } 'ArgumentException' "']]>'"
Assert-Refused 'transformation policy except a missing claim type' { New-ADClaimTransformPolicy SambaAD-Test-Transform -DenyAllExcept SambaAD-Test-NoClaim -Server $Server -WhatIf } 'ADIdentityNotFoundException'
Assert-Refused 'TGT lifetime below 45 minutes, as samba-tool' { New-ADAuthenticationPolicy SambaAD-Test-Policy -UserTGTLifetimeMins 44 -Server $Server -WhatIf } 'ArgumentException' 'must be between 45 and 2147483647'
Assert-Refused 'policy condition of a bad SDDL' { New-ADAuthenticationPolicy SambaAD-Test-Policy -UserAllowedToAuthenticateTo 'garbage' -Server $Server -WhatIf } 'SddlException' 'Unable to parse SDDL'
Assert-Refused 'device expression where the device signs in, as samba-tool' {
    New-ADAuthenticationPolicy SambaAD-Test-Policy -UserAllowedToAuthenticateFrom 'O:SYG:SYD:(XA;OICI;CR;;;WD;(Device_Member_of {SID(AU)}))' -Server $Server -WhatIf } 'SddlException' 'device-relative expression will never evaluate to true'
Assert-Refused 'silo of a missing policy, as samba-tool' { New-ADAuthenticationPolicySilo SambaAD-Test-Silo -UserAuthenticationPolicy SambaAD-Test-NoPolicy -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'Authentication policy SambaAD-Test-NoPolicy not found.'
Assert-Refused 'access to a missing silo' { Grant-ADAuthenticationPolicySiloAccess SambaAD-Test-NoSilo -Account sambaad-test-nobody -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'SambaAD-Test-NoSilo'
Assert-Refused 'missing account assigned' { Set-ADAccountAuthenticationPolicySilo sambaad-test-nobody -AuthenticationPolicySilo SambaAD-Test-NoSilo -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'sambaad-test-nobody'
# No trust is modified: these name a trust that does not exist.
Assert-Refused 'transformation policy linked to a missing trust' { Set-ADClaimTransformLink SambaAD-Test-NoTrust -Policy SambaAD-Test-NoPolicy -TrustRole Trusted -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'SambaAD-Test-NoTrust'
Assert-Refused 'transformation link cleared on a missing trust' { Clear-ADClaimTransformLink SambaAD-Test-NoTrust -Server $Server -WhatIf } 'ADIdentityNotFoundException' 'SambaAD-Test-NoTrust'
Assert-Refused 'policy expression dialog' { Show-ADAuthenticationPolicyExpression -AllowedToAuthenticateFrom -Server $Server } 'ADNotSupportedException' 'Windows dialog box'

Assert-Refused 'missing domain' { Get-ADDomain 'nowhere.invalid' -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'missing group' { Get-ADGroupMember 'no-such-group' -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'missing name' { Get-ADUser 'nobody-here' -Server $Server } 'ADIdentityNotFoundException' "Cannot find an object with identity: 'nobody-here'"
Assert-Refused 'missing DN' { Get-ADUser "CN=Nobody Here,CN=Users,$domain" -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'wrong class' { Get-ADUser "CN=Domain Admins,CN=Users,$domain" -Server $Server } 'ADIdentityNotFoundException'
Assert-Refused 'unknown host' { Get-ADUser $SamAccountName -Server 'no-such-host.invalid' } 'ADServerDownException' 'Unable to contact the server'
# A read: this script must never write, even once the cmdlet is implemented.
Assert-Refused 'not yet implemented' { Get-ADReplicationQueueOperation -Server $Server } 'NotImplementedException' 'Get-ADReplicationQueueOperation'
Assert-Refused 'not possible on Samba' { Test-ADServiceAccount 'x' -Server $Server } 'ADNotSupportedException'
$none = $null
try { Get-ADUser $SamAccountName } catch { $none = $_ }
Assert-Live 'no server' ($none.FullyQualifiedErrorId -like 'ActiveDirectoryCmdlet:SambaAD.ServerRequired*') "got $($none.FullyQualifiedErrorId)"

if ($script:failures.Count -gt 0) {
    $script:failures | ForEach-Object { Write-Output "FAILED: $_" }
    throw "$($script:failures.Count) of $script:checks live checks failed."
}
Write-Output "All $script:checks live checks passed."
