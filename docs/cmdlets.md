# Cmdlet surface

## The parity rule

The module behaves like Microsoft's `ActiveDirectory` module: the same 151
cmdlets, with the same parameter sets and parameters, over the Active
Directory Web Services of a Samba controller. A script written for Windows
should find every cmdlet and parameter it names. Where a cmdlet cannot do yet
what the Windows one does, it stops with an error that says so; it never
returns something that only looks like the Windows answer.

`csharp/codegen/cmdlets.json` records the Windows module's surface from
Microsoft Learn, and the cmdlet classes are generated from it
([architecture.md](architecture.md#code-generation)). So is the syntax of the
help `Get-Help` shows, whose text and examples are adapted from Microsoft's
documentation ([architecture.md](architecture.md#help)); the notes there that
begin with `SambaAD:` sum up the differences this document details.
`tests/test_cmdlet_surface.ps1` imports the built module and checks, for every
cmdlet of the inventory:

- that the module exports it, and that it takes `-Server`, as a parameter or as
  an alias;
- that each of its parameter sets exists;
- that each parameter of each set exists with the same type name, mandatory
  flag, position, pipeline binding (by value, by property name) and aliases.

It also fails on any exported command that is not in the inventory. It does
not fail on a parameter the Windows cmdlet lacks, which is how the added
`-Server` passes. Types are compared by their short name: the module's
`SambaAD.Management.ADUser` stands where Windows has
`Microsoft.ActiveDirectory.Management.ADUser`. The test passes on Linux, and on
Windows in the `windows` CI job.

```powershell
pwsh -NoProfile -File tests/test_cmdlet_surface.ps1
```

## What is implemented

134 cmdlets work: 38 reads and 96 writes.

The typed reads, with the Identity, Filter and LdapFilter parameter sets:

| Cmdlet | Returns | Objects searched | Default base |
|---|---|---|---|
| `Get-ADObject` | `ADObject` | every class | the domain |
| `Get-ADUser` | `ADUser` | `(&(objectClass=user)(!(objectClass=computer)))` | the domain |
| `Get-ADComputer` | `ADComputer` | computers that are not managed service accounts | the domain |
| `Get-ADGroup` | `ADGroup` | `(objectClass=group)` | the domain |
| `Get-ADOrganizationalUnit` | `ADOrganizationalUnit` | `(objectClass=organizationalUnit)` | the domain |
| `Get-ADServiceAccount` | `ADServiceAccount` | `msDS-GroupManagedServiceAccount` and `msDS-ManagedServiceAccount` | the domain |
| `Get-ADFineGrainedPasswordPolicy` | `ADFineGrainedPasswordPolicy` | `(objectClass=msDS-PasswordSettings)` | the domain |
| `Get-ADOptionalFeature` | `ADOptionalFeature` | `(objectClass=msDS-OptionalFeature)` | the configuration partition |

The other reads:

| Cmdlet | Returns | Read from |
|---|---|---|
| `Get-ADRootDSE` | the RootDSE | the RootDSE |
| `Get-ADDomain` | `ADDomain` | the domain root, its well-known objects, the cross-references of the partitions container, the role owners, the domain controllers' computer accounts |
| `Get-ADForest` | `ADForest` | the partitions container and its cross-references, the sites, the NTDS Settings objects that are global catalogs |
| `Get-ADDomainController` | `ADDomainController` | the server and NTDS Settings objects of the sites, the computer account of each server, the role owners |
| `Get-ADDefaultDomainPasswordPolicy` | `ADDefaultDomainPasswordPolicy` | the domain root |
| `Get-ADTrust` | `ADTrust` | the `trustedDomain` objects under `CN=System` |
| `Get-ADGroupMember` | `ADPrincipal` | `member` of the group, and the accounts whose `primaryGroupID` is the group's RID |
| `Get-ADPrincipalGroupMembership` | `ADGroup` | `memberOf` of the principal, and its primary group |
| `Get-ADAccountAuthorizationGroup` | `ADGroup` | `tokenGroups` of the account, each SID looked up in the domain, then the configuration partition |
| `Get-ADFineGrainedPasswordPolicySubject` | `ADPrincipal` | `msDS-PSOAppliesTo` of the policy |
| `Get-ADUserResultantPasswordPolicy` | `ADFineGrainedPasswordPolicy` | `msDS-ResultantPSO` of the user; nothing when the domain policy applies |
| `Get-ADComputerServiceAccount` | `ADServiceAccount` | `msDS-HostServiceAccount` of the computer |
| `Get-ADDomainControllerPasswordReplicationPolicy` | `ADPrincipal` | `msDS-RevealOnDemandGroup` of the read-only controller's computer account, or with `-Denied` `msDS-NeverRevealGroup` |
| `Get-ADDomainControllerPasswordReplicationPolicyUsage` | `ADAccount` | `msDS-RevealedUsers` of that computer account, each account once, or with `-AuthenticatedAccounts` `msDS-AuthenticatedToAccountlist` |
| `Get-ADAccountResultantPasswordReplicationPolicy` | `ADResultantPasswordReplicationPolicy` | the account's SID and `tokenGroups`, against the SIDs of the two lists |
| `Search-ADAccount` | `ADAccount` | the user, computer and service accounts in the state a switch names |

The topology reads, with the Identity and Filter parameter sets of the Windows
cmdlets, which have no `-LDAPFilter`, `-SearchBase` or `-SearchScope`:

| Cmdlet | Returns | Objects searched | Under |
|---|---|---|---|
| `Get-ADReplicationSite` | `ADReplicationSite` | `(objectClass=site)`, with the replication settings of each site's `CN=NTDS Site Settings` child | `CN=Sites` of the configuration partition |
| `Get-ADReplicationSubnet` | `ADReplicationSubnet` | `(objectClass=subnet)` | `CN=Subnets,CN=Sites` |
| `Get-ADReplicationSiteLink` | `ADReplicationSiteLink` | `(objectClass=siteLink)` | `CN=Inter-Site Transports,CN=Sites` |
| `Get-ADReplicationSiteLinkBridge` | `ADReplicationSiteLinkBridge` | `(objectClass=siteLinkBridge)` | `CN=Inter-Site Transports,CN=Sites` |
| `Get-ADReplicationConnection` | `ADReplicationConnection` | `(objectClass=nTDSConnection)` | `CN=Sites` |

`-Identity` takes the object's distinguished name, GUID or name. Without
`-Identity` or `-Filter`, `Get-ADReplicationSite` returns the site of the
controller that `-Server` names, where the Windows cmdlet returns that of the
computer it runs on, and `Get-ADReplicationConnection` returns every
connection.

Details that differ from a plain search:

- `Get-ADDomain -Identity` takes the domain's distinguished name, DNS name,
  NetBIOS name, GUID or SID. A domain of the forest that the controller does
  not hold is an `ADIdentityNotFoundException` asking for one of its
  controllers with `-Server`.
- `Get-ADDomainController` without `-Identity` returns the controller
  `-Server` names. `-Identity` takes a name, a host name, the distinguished
  name of the server, computer or NTDS Settings object, an address, or a GUID.
  `-Filter` is translated as for the other cmdlets and evaluated on the
  client against the properties of each controller. `IPv4Address` and
  `IPv6Address` are resolved on the machine that runs the cmdlet.
- `Get-ADDomainController -Discover` does not use the locator, which a stock
  Samba controller does not serve for ADWS: it returns the controller
  `-Server` names when it matches `-DomainName`, `-SiteName`, `-Writable` and
  `-Service`, and otherwise raises `ADServerDownException` naming what it
  lacks. `-NextClosestSite` waives the site.
- `Get-ADGroupMember -Recursive` returns the members of nested groups in
  their place, each once, and no group.
- `Get-ADPrincipalGroupMembership -ResourceContextPartition` searches that
  partition for groups whose `member` holds the principal.
  `-ResourceContextServer` is not implemented yet and raises
  `NotImplementedException`.
- `Search-ADAccount`: `-AccountExpiring` looks 5 days ahead and
  `-AccountInactive` 15 days back unless `-TimeSpan` or `-DateTime` is given;
  an account that never logged on is inactive. `-LockedOut` and
  `-PasswordExpired` are decided from `msDS-User-Account-Control-Computed`, so
  the lockout duration and the password age that apply are the controller's.
  The objects carry `AccountExpirationDate`, `LastLogonDate`, `LockedOut`,
  `PasswordExpired`, `PasswordNeverExpires` and `UserPrincipalName` besides
  the principal properties.
- `ADTrust.IsTreeParent` and `IsTreeRoot` are always `$null` for now.

The eight typed reads take:

| Parameter | Sets | Behaviour |
|---|---|---|
| `-Identity` | Identity | See [Identity resolution](#identity-resolution); binds from the pipeline by value |
| `-Filter` | Filter | See [-Filter](#-filter) |
| `-LDAPFilter` | LdapFilter | Sent as given, less surrounding whitespace, inside the cmdlet's class filter |
| `-Properties`, alias `-Property` | all | See [-Properties](#-properties) |
| `-SearchBase` | Filter, LdapFilter | Default: the domain's `defaultNamingContext` |
| `-SearchScope` | Filter, LdapFilter | `Base`, `OneLevel` or `Subtree`; default `Subtree` |
| `-ResultPageSize` | Filter, LdapFilter | Objects per `Pull`; default 256, and 0 means 256 |
| `-ResultSetSize` | Filter, LdapFilter | At most this many objects; default no limit |
| `-Partition` | Identity | Where the Windows cmdlet has it: the partition an identity is looked up in; default the domain's `defaultNamingContext` |

Objects are written as each page arrives, so `Select-Object -First` stops a
large search early, as `-ResultSetSize` does.

A `-Properties` name that is neither a property of the object type nor an
attribute of the controller's schema stops the cmdlet with an
`ArgumentException`, as on Windows: `One or more properties are invalid.`

`Get-ADObject -IncludeDeletedObjects` reads deleted objects: see
[The Recycle Bin and deleted objects](#the-recycle-bin-and-deleted-objects).

`Get-ADRootDSE` returns every attribute the RootDSE publishes. It accepts
`-Properties` and returns the same attributes whatever it names. Its values
are decoded like any other ([Value conversions](#value-conversions)), and
`namingContexts`, `supportedControl`, `supportedLDAPVersion`,
`supportedLDAPPolicies`, `supportedSASLMechanisms` and `supportedCapabilities`
are always lists.

### Writes

96 cmdlets write; those of policies, service accounts and the domain are
described [below](#policies-service-accounts-and-the-domain), those of the
topology [after them](#topology), and those of claims, central access and
authentication policies [last](#claims-central-access-and-authentication-policies). Each resolves its
identity as the reads do, then asks
`ShouldProcess` with the object's distinguished name, so `-WhatIf` and
`-Confirm` name the object as on Windows: the action is `New` (the name about
to be created), `Set`, `Remove`, `Rename` or `Move`. With `-PassThru` the object
is read again after the write and returned with the default properties of its
type: `ADAccount` for the account cmdlets, `ADGroup` for the `*-ADGroupMember`
cmdlets, `ADPrincipal` for the `*-ADPrincipalGroupMembership` ones and
`ADObject` for `Rename-ADObject` and `Move-ADObject`.

| Cmdlet | What is written |
|---|---|
| `New-ADUser` | The user, `userAccountControl` 514 (disabled), under the domain's Users container by default; then the password, if `-AccountPassword` gives one; then the account enabled, if `-Enabled $true` and a password was set or `-PasswordNotRequired $true`. Without either, the user stays disabled and the cmdlet stops with `ADPasswordComplexityException`, as a Windows controller refuses. No `sAMAccountName` is sent unless given: the controller makes one up |
| `New-ADComputer` | The computer, `userAccountControl` 4098, under the Computers container, with `sAMAccountName` the name and `$` unless given; then `-AccountPassword` or a random password of 120 characters; then the account enabled unless `-Enabled $false` |
| `New-ADGroup` | The group, security unless `-GroupCategory Distribution`, `sAMAccountName` its name unless given, under the Users container by default |
| `New-ADOrganizationalUnit` | The OU under the domain by default, protected from accidental deletion unless `-ProtectedFromAccidentalDeletion $false` |
| `New-ADObject` | An object of the class `-Type` names, its RDN attribute read from the class's `rDNAttID` in the schema, under the domain by default |
| `Set-ADUser`, `Set-ADComputer`, `Set-ADGroup`, `Set-ADOrganizationalUnit`, `Set-ADObject` | The named parameters, then `-Remove`, `-Add`, `-Replace` and `-Clear` in that order; or, with `-Instance`, the properties changed since the object was read |
| `Remove-ADUser`, `Remove-ADComputer`, `Remove-ADGroup`, `Remove-ADOrganizationalUnit`, `Remove-ADObject` | A delete; with `-Recursive`, a tree delete, which removes protected children too as on Windows |
| `Rename-ADObject` | A new RDN value under the same parent; the account and display names are unchanged |
| `Move-ADObject` | A new parent, given as a distinguished name or a GUID |
| `Add-ADGroupMember`, `Remove-ADGroupMember` | Only the members that change, in one write of `member` |
| `Add-ADPrincipalGroupMembership`, `Remove-ADPrincipalGroupMembership` | The principals of the whole pipeline added to or removed from each group once, after one confirmation |
| `Enable-ADAccount`, `Disable-ADAccount`, `Set-ADAccountControl` | `userAccountControl` read and written back with the bits changed; `CannotChangePassword` edits the security descriptor |
| `Unlock-ADAccount` | `lockoutTime` set to 0 |
| `Set-ADAccountExpiration`, `Clear-ADAccountExpiration` | `accountExpires`, from `-DateTime` (local time unless it says otherwise) or now plus `-TimeSpan`; 0 to clear |
| `Set-ADAccountPassword` | `-Reset`, or `-NewPassword` alone, sets the password as an administrator does; with the current password it changes it. A password not given is asked for, with the Windows prompts |

Values are written as the attribute's syntax stores them: Booleans as `TRUE`
and `FALSE`; dates as a FILETIME for Large Integer attributes and as a
generalized time otherwise; GUIDs, SIDs, certificates and byte arrays as bytes;
objects as their distinguished name; enumerations and numbers as invariant
decimal text. `$null` given to a named parameter clears the attribute. A
property whose value the module computes when it reads (`Enabled`,
`PasswordNeverExpires` and the other account flags, `GroupScope`,
`GroupCategory`, `KerberosEncryptionType`, `CompoundIdentitySupported`,
`AccountExpirationDate`, `ChangePasswordAtLogon`, `CannotChangePassword`,
`ProtectedFromAccidentalDeletion`, `PrincipalsAllowedToDelegateToAccount`) is
written through the same rule in reverse; any other computed property stops
the cmdlet with `NotImplementedException` rather than being dropped, and one the
directory sets, such as `SID` or `whenCreated`, with `ArgumentException`.

`ProtectedFromAccidentalDeletion` is the Windows pair of access control
entries: Everyone denied `DELETE` and `DELETE_TREE` on the object, and denied
`DELETE_CHILD` on its parent. Clearing it removes the first and leaves the
parent's, which protects siblings too. `CannotChangePassword` is the pair of
object entries for the `User-Change-Password` right, Everyone and `SELF`
denied. The server applies no security descriptor flags on a write, so the
descriptor is read whole, edited and written back whole, which needs the right
to write its owner and system ACL as well as its DACL.

The Windows cmdlets ask the controller for permissive modify, so adding a
member already there or removing one that is not passes quietly; samba-adws
ignores that control, so the membership cmdlets read the group's members
first and write only what changes. `-DisablePermissiveModify` turns those
cases into the Windows errors, `The specified account name is already a member
of the group` (1378) and `The specified account name is not a member of the
group` (1377). `-MemberTimeToLive` writes `<TTL=seconds,DN>` values; whether
Samba accepts them has not been tried.

Some rules apply to every write:

- `ADObject` and `ADOrganizationalUnit` identities, and the `-TargetPath` of
  `Move-ADObject`, are a distinguished name or a GUID, as on Windows; a name
  is not looked up, since it could match any object of the domain.
- An empty string is no value: `New-ADUser -Office ''` sets no office, and
  `Set-ADUser -Office ''` clears it. An empty or `$null` value in `-Add`,
  `-Remove`, `-Replace` or in the hashtable of `-ServicePrincipalNames` or
  `-Certificates` is an error, never a clear.
- An attribute name in `-Add`, `-Remove`, `-Replace`, `-Clear` or
  `-OtherAttributes` that the schema does not define stops the cmdlet with
  `ArgumentException` before anything is written.
- When one call changes an attribute more than once, such as `-Remove` and
  `-Add` of `proxyAddresses`, the server needs one request per change. The
  values the object holds are read first, and removing a value it does not
  hold or adding one it holds is refused with 8202 or 8205 before anything is
  written, so the requests do not stop halfway on those errors. The adds and
  removes touch only the values named, so a change another client makes
  meanwhile is kept; an attribute that the call also replaces or clears is
  written once, with its resulting values.
- A value given as text through `-Instance`, such as a date for
  `AccountExpirationDate` or `'False'` for `Enabled`, is converted to the
  property's type; one that does not convert is an `ArgumentException`.
- `-Instance` of `Set-*` sees a list property edited in place, as
  `$c.ServicePrincipalNames.Add(...)`.
- `-Instance` of `New-*` does not copy `SamAccountName`, `UserPrincipalName`,
  `DNSHostName` or `ServicePrincipalNames`, which must be unique: Windows'
  template examples give the new object only `-Name`. A user whose template is
  enabled is created disabled when no password is given, without an error.
- `PasswordNeverExpires $true` is refused on an account that must change its
  password at next logon, as `ChangePasswordAtLogon $true` is refused on one
  whose password never expires.
- A descriptor that cannot be read, or has no DACL, stops the cmdlet rather
  than letting `ProtectedFromAccidentalDeletion` or `CannotChangePassword` be
  dropped. Protection is read and lifted only from access control entries that
  apply to the object itself; one that children inherit keeps protecting them.

What the writes do not do yet:

- `-Instance` cannot set a property the object was not read with, because a
  PowerShell object refuses an assignment to a property it does not have. Read
  the object with `-Properties` naming it first.
- `Set-ADAccountPassword -OldPassword` fails on samba-adws 1.0.2, which cannot
  give Samba the client's address that a password change needs.
- `Move-ADObject -TargetServer` naming another server raises
  `ADNotSupportedException`: the server does not forward the cross-domain move
  control.

### Policies, service accounts and the domain

| Cmdlet | What is written |
|---|---|
| `New-ADFineGrainedPasswordPolicy` | A `msDS-PasswordSettings` object in the domain's `CN=Password Settings Container,CN=System`. Each of the nine settings not given takes the domain's own value, as `samba-tool domain passwordsettings pso create` does: the class requires all of them and the Windows page gives no default. Not protected from accidental deletion unless `-ProtectedFromAccidentalDeletion $true`, for the same reason |
| `Set-ADFineGrainedPasswordPolicy`, `Remove-ADFineGrainedPasswordPolicy` | As `Set-ADObject` and `Remove-ADObject` |
| `Add-ADFineGrainedPasswordPolicySubject`, `Remove-ADFineGrainedPasswordPolicySubject` | Only the users and groups that change, in one write of `msDS-PSOAppliesTo`; `-Partition` is where the policy is looked up |
| `Set-ADDefaultDomainPasswordPolicy` | `lockoutDuration`, `lockOutObservationWindow`, `lockoutThreshold`, `maxPwdAge`, `minPwdAge`, `minPwdLength` and `pwdHistoryLength` of the domain root; `ComplexityEnabled` and `ReversibleEncryptionEnabled` as bits 0x1 and 0x10 of `pwdProperties`, read and written back with only those bits changed; each value checked first as `samba-tool domain passwordsettings set` checks it |
| `New-ADServiceAccount` | A group managed service account (`msDS-GroupManagedServiceAccount`) under the domain's Managed Service Accounts container, found through its well-known GUID: `sAMAccountName` the name and `$` unless given, `msDS-ManagedPasswordInterval` 30 days unless `-ManagedPasswordIntervalInDays` gives another (0 means 30, as the Windows page says), and `userAccountControl` 4096, enabled, unless `-Enabled $false`. `-RestrictToSingleComputer` makes a standalone one (`msDS-ManagedServiceAccount`) created as a computer is: 4098, then `-AccountPassword` or a random password, then enabled unless `-Enabled $false`. `-RestrictToOutboundAuthenticationOnly` makes a group account that needs no `-DNSHostName` |
| `Set-ADServiceAccount`, `Remove-ADServiceAccount` | As `Set-ADComputer` and `Remove-ADComputer` |
| `Add-ADComputerServiceAccount`, `Remove-ADComputerServiceAccount` | Only the accounts that change, in one write of the computer's `msDS-HostServiceAccount`; the account's `HostComputers` is its back link. `-PassThru` returns the computer |
| `Set-ADDomain` | `AllowedDNSSuffixes` in `msDS-AllowedDNSSuffixes`, `LastLogonReplicationInterval` in `msDS-LogonTimeSyncInterval` as whole days, `ManagedBy` in `managedBy` and `PublicKeyRequiredPasswordRolling` in `msDS-ExpirePasswordsOnSmartCardOnlyAccounts`, of the domain root, then the `-Remove`, `-Add`, `-Replace` and `-Clear` tables; with `-Instance`, those four properties changed since `Get-ADDomain` read it |
| `Set-ADForest` | `uPNSuffixes` and `msDS-SPNSuffixes` of the partitions container: the whole list that a table of `Add`, `Remove` and `Replace` leaves, or none for `$null`, in one replace, checked and written as `samba-tool domain trust namespaces` does |
| `Set-ADDomainMode` | `nTMixedDomain` 0 when the domain still runs in mixed mode, then `msDS-Behavior-Version` of the domain root, then of the domain's cross-reference in the partitions container, checked and written as `samba-tool domain level raise --domain-level` does |
| `Set-ADForestMode` | `msDS-Behavior-Version` of the partitions container, checked as `samba-tool domain level raise --forest-level` does |
| `Add-ADDomainControllerPasswordReplicationPolicy`, `Remove-ADDomainControllerPasswordReplicationPolicy` | Only the principals that change, in one write of `msDS-RevealOnDemandGroup` (`-AllowedList`) or `msDS-NeverRevealGroup` (`-DeniedList`) of the read-only controller's computer account |

The rules of these cmdlets:

- The domain-wide settings that samba-tool can change follow samba-tool, the
  tool Samba supports for them: `Set-ADDefaultDomainPasswordPolicy` follows
  `samba-tool domain passwordsettings set`, `Set-ADForest` follows
  `samba-tool domain trust namespaces`, and `Set-ADDomainMode` and
  `Set-ADForestMode` follow `samba-tool domain level raise`. Each refuses,
  before anything is written, what samba-tool refuses, so that a value
  samba-tool would not write never reaches the controller, whatever the
  controller would make of it. They do not run samba-tool:
  they write through Web Services like every other cmdlet, so they work
  wherever the module does, Windows included, and need nothing of Samba on
  the machine that runs them. The checks were read from the samba-tool of
  Samba 4.22.
- `Set-ADDomain` writes as before: no samba-tool command changes
  `msDS-AllowedDNSSuffixes`, `msDS-LogonTimeSyncInterval`, `managedBy` or
  `msDS-ExpirePasswordsOnSmartCardOnlyAccounts`, so it has no samba-tool
  checks to follow.
- `Set-ADDefaultDomainPasswordPolicy` refuses with an `ArgumentException`, as
  `samba-tool domain passwordsettings set` does, a `PasswordHistoryCount`
  outside 0 to 24, a `MinPasswordLength` outside 0 to 14, a `MinPasswordAge`
  outside 0 to 998 days, a `MaxPasswordAge` outside 0 to 999 days, a
  `LockoutDuration` or `LockoutObservationWindow` outside 0 to 99999 minutes,
  and a `MaxPasswordAge`, unless it is 0 (never), not greater than the
  `MinPasswordAge`, either taken from the domain when not given:
  `MaxPasswordAge (5.00:00:00) must be greater than MinPasswordAge
  (5.00:00:00), as samba-tool domain passwordsettings set requires.`
  `LockoutThreshold` has no bound there. No setting can be cleared, since
  samba-tool only gives a setting of the domain a value: `ComplexityEnabled`
  or `ReversibleEncryptionEnabled` given as `$null` is an `ArgumentException`,
  `ComplexityEnabled cannot be cleared: ...`, and PowerShell itself refuses
  `$null` for the other settings, whose parameters are numbers and periods. Unlike samba-tool, periods keep
  their precision rather than whole days or minutes.
- A password policy's periods are written as negative counts of 100
  nanoseconds. `-MaxPasswordAge 0` means that passwords never expire, the
  largest negative value, and reads back as `00:00:00`. On the domain,
  `-LockoutDuration 0` and `-LockoutObservationWindow 0` are written as that
  value too, as samba-tool writes them, and read back as `00:00:00`.
  `ComplexityEnabled` and `ReversibleEncryptionEnabled` read back as Booleans.
- A precedence that another password settings object holds stops
  `New-ADFineGrainedPasswordPolicy` and `Set-ADFineGrainedPasswordPolicy`
  before anything is written, with an `ADException`: `The precedence 10 is
  already assigned to the password policy '<distinguished name>'.` The Windows
  page states this terminating error but not its text.
- `PrincipalsAllowedToRetrieveManagedPassword` is written to
  `msDS-GroupMSAMembership` as `PrincipalsAllowedToDelegateToAccount` is to its
  attribute: a security descriptor owned by Builtin Administrators that gives
  each principal full control. Both read back as the principals'
  distinguished names, or as a SID that the domain does not hold.
- Without its own `userAccountControl`, Samba would create a group managed
  service account disabled and without a required password (0x1022), so
  `New-ADServiceAccount` always sends one.
- `New-ADServiceAccount -CreateDelegatedServiceAccount` raises
  `ADNotSupportedException`: delegated managed service accounts are absent
  from the Samba schema.
- `Set-ADDomain -LastLogonReplicationInterval` under one day is an
  `ArgumentException`, and so is a property of `-Instance` other than the four
  that `Set-ADDomain` writes.
- `Set-ADForest` refuses, as `samba-tool domain trust namespaces` does, a
  suffix that begins with `*.` and a suffix both added and removed, with an
  `ArgumentException`, and a suffix added that the forest has already or
  removed that it does not have, the case aside, with an `ADException`:
  `The suffix 'example.test' cannot be removed from UPNSuffixes: the forest
  does not have it.` A `Replace` list that names a suffix twice is an
  `ArgumentException`. The changes are applied in the order `Remove`, `Add`,
  `Replace` to the list the partitions container holds, and the list they
  leave is written in one replace, as samba-tool writes it. As samba-tool, the
  cmdlet changes the suffixes only through a controller of the forest root
  domain: given another, it stops with an `ADException`. The suffixes kept are
  written back as samba-adws returned them, so one that its encoding changes,
  such as a suffix that reads `TRUE` or `1.50`, would be written back changed
  (see [Server facts](architecture.md#server-facts-that-constrain-the-module)).
- `Set-ADDomainMode` and `Set-ADForestMode` follow `samba-tool domain level
  raise`, and stop before anything is written:
  - with an `ArgumentException` on a level that samba-tool does not set, `The
    functional level Windows2025Domain cannot be set: samba-tool domain level
    raise sets only the levels of Windows Server 2003 to 2016.`: neither
    Windows 2000, nor the 2003 interim level, nor Windows Server 2025;
    `UnknownDomain` and `UnknownForest` are `ArgumentException`s too;
  - with an `ADException` while the current state is one samba-tool refuses
    to start from: a forest above its domain, a domain above a controller, or
    a domain without exactly one cross-reference in the partitions container;
  - with an `ADException` on a level that is not above the current one, `The
    domain functional level can only be raised: Windows2016Domain is not
    above the current level, Windows2016Domain.`: a level is never lowered,
    nor set again, except that a domain still in mixed mode may be set to
    its own level, which takes it out of mixed mode. There samba-tool would
    also accept a lower level; the module refuses it, so that no level is
    ever lowered;
  - with an `ADException` on a level above that of a domain controller of the
    forest, as its NTDS Settings object gives it, or, for the forest, above
    that of the controller's own domain, as its domain root gives it, as
    samba-tool checks it. As before, the forest is also kept at most at the
    level of every other domain of the forest, as its cross-reference gives
    it, which samba-tool does not look at.
- The functional level writes follow `samba-tool domain level raise`: a
  domain in mixed mode first gets `nTMixedDomain` 0 on its root and on its
  cross-reference; then a Samba controller does not copy the domain's level
  to its cross-reference, so the cmdlet writes both. A refusal of a
  cross-reference write as unwilling to perform, which a controller that
  keeps it itself would give, is let be.
- The Windows `Set-ADDomainMode` is sent to the PDC emulator and
  `Set-ADForestMode` to the schema master. Here, both go to the controller
  that `-Server` names.
- The password replication policy belongs to read-only controllers. Given a
  writable one, each of the five cmdlets writes a non-terminating
  `ADException` and goes on to the next identity, as the Windows pages say:
  `The domain controller '<host name>' is not a read-only domain controller:
  only a read-only domain controller has a password replication policy.`
  Without `-Identity`, `Add-ADDomainControllerPasswordReplicationPolicy` acts
  on the controller that `-Server` names.
- `Get-ADAccountResultantPasswordReplicationPolicy` returns `DenyExplicit`
  when the account or a group of its token is on the denied list, `Allow` when
  one is on the allowed list, and `DenyImplicit` otherwise.

What these cmdlets do not do yet:

- The password replication policy cmdlets have not run against a read-only
  controller: the lab has none. They are checked against a writable one only.
- `Set-ADDomain`, `Set-ADForest`, `Set-ADDefaultDomainPasswordPolicy`,
  `Set-ADDomainMode` and `Set-ADForestMode` are checked with `-WhatIf` and
  with their refusals only, since the lab's domain must not change. The lab
  runs every level at Windows Server 2016, the highest samba-tool sets, so the
  refusal of a level above a controller or a domain, and the mixed-mode
  path, follow from the code only.
- A read whose `-Properties` names `msDS-ManagedPassword` fails as a whole
  when the caller is not allowed to retrieve that password: Samba refuses the
  search instead of leaving the attribute out.

### Topology

| Cmdlet | What is written |
|---|---|
| `New-ADReplicationSite` | Checked and created as `samba-tool sites create` does: the site under `CN=Sites` of the configuration partition, then its `CN=NTDS Site Settings` child (`nTDSSiteSettings`), then its `CN=Servers` child (`serversContainer`). The description and `ManagedBy` are written on the site; the thirteen Booleans, `InterSiteTopologyGenerator`, `ReplicationSchedule` and `UniversalGroupCachingRefreshSite` on the NTDS Site Settings object as it is created. Not protected from accidental deletion unless `-ProtectedFromAccidentalDeletion $true` |
| `Set-ADReplicationSite` | The description, `ManagedBy`, protection and the `-Remove`, `-Add`, `-Replace` and `-Clear` tables on the site; the replication settings on its NTDS Site Settings object, `options` read and written back with only the bits named changed; with `-Instance`, the properties changed since the site was read |
| `Remove-ADReplicationSite` | Checked as `samba-tool sites remove` does, then the site with its children in one tree delete |
| `New-ADReplicationSubnet` | The subnet under `CN=Subnets,CN=Sites`, its site in `siteObject`, its location and description; the site checked as `samba-tool sites subnet create` checks it |
| `Set-ADReplicationSubnet` | `-Site` checked as `samba-tool sites subnet set-site` checks it, `-Location`, `-Description` and the tables |
| `Remove-ADReplicationSubnet` | The subnet, which must exist, as `samba-tool sites subnet remove` checks |
| `New-ADReplicationSiteLink` | The link under `CN=IP,CN=Inter-Site Transports,CN=Sites`, or `CN=SMTP` with `-InterSiteTransportProtocol SMTP`; `siteList` the sites given, `cost` 100 and `replInterval` 180 unless `-Cost` and `-ReplicationFrequencyInMinutes` say otherwise, the values of the `DEFAULTIPSITELINK` of a new forest, and `schedule` |
| `Set-ADReplicationSiteLink` | `cost`, `replInterval`, `schedule`, the description, and `siteList` through a table of `Add`, `Remove` and `Replace` whose values name sites |
| `New-ADReplicationSiteLinkBridge`, `Set-ADReplicationSiteLinkBridge` | The bridge in the same transport containers, `siteLinkList` the links given, or a table that changes them |
| `Remove-ADReplicationSiteLink`, `Remove-ADReplicationSiteLinkBridge` | The object |
| `Set-ADReplicationConnection` | `fromServer`, the NTDS Settings object of the directory server `-ReplicateFromDirectoryServer` names, `schedule` and the tables |
| `Move-ADDirectoryServer` | The server object, with its NTDS Settings object and connections, moved to the `CN=Servers` container of the site given; nothing when it is there already |
| `Move-ADDirectoryServerOperationMasterRole` | With `-Force`, `fSMORoleOwner` of each role's object, set to the target's NTDS Settings object through the target's own Web Services; a role the target holds already is left as it is, and a transfer without `-Force` is refused (see below) |

The rules of these cmdlets:

- Sites and subnets are what `samba-tool sites` manages, so their writes
  follow it, as the domain-wide settings follow samba-tool (see
  [Policies, service accounts and the domain](#policies-service-accounts-and-the-domain)):
  each refuses, before anything is written, what samba-tool refuses, and
  writes through Web Services. The checks were read from `samba/sites.py`,
  `samba/subnets.py` and `samba/netcmd/sites.py` of Samba 4.22:
  - `New-ADReplicationSite` refuses a name that any site of the configuration
    partition has, with an `ADIdentityAlreadyExistsException`: `A site with
    the name Paris already exists in '<configuration partition>'; samba-tool
    sites create refuses it.` samba-tool creates the site, its NTDS Site
    Settings object and its Servers container in one transaction; Web
    Services has none, so when the second or third cannot be made the site is
    deleted again before the error is reported.
  - `Remove-ADReplicationSite` refuses a site whose Servers container holds a
    server object, with an `ADException`: `The site 'Paris' still has servers
    in it (DC2); move them before removal, as samba-tool sites remove
    requires.` As samba-tool, it does not look at subnets: those of the site
    keep no site once it is gone.
  - `New-ADReplicationSubnet` and `Set-ADReplicationSubnet -Site` need the
    site to be one site of that name, and the subnet must exist for
    `Set-ADReplicationSubnet` and `Remove-ADReplicationSubnet`: a missing one
    is the `ADIdentityNotFoundException` of any identity not found. The
    controller checks the name is a subnet, an `ADException` `An invalid dn
    syntax has been specified.` otherwise, and refuses one that exists with
    an `ADIdentityAlreadyExistsException`, as samba-tool relies on it to do.
    samba-tool always takes a site for a new subnet; `-Site` may be left out,
    as on Windows, and the subnet then has none.
- No samba-tool command writes site links, bridges or connections, or moves a
  server between sites, so those cmdlets have no samba-tool checks to follow.
- A site's replication settings are those of its NTDS Site Settings object
  ([MS-ADTS] 6.1.1.2.2.1.1): `InterSiteTopologyGenerator`
  (`interSiteTopologyGenerator`), `ReplicationSchedule` (`schedule`),
  `UniversalGroupCachingRefreshSite` (`msDS-Preferred-GC-Site`), and the
  bits of `options`: `AutomaticTopologyGenerationEnabled` 0x1,
  `TopologyCleanupEnabled` 0x2, `TopologyMinimumHopsEnabled` 0x4,
  `TopologyDetectStaleEnabled` 0x8 and
  `AutomaticInterSiteTopologyGenerationEnabled` 0x10, each `$true` when its
  bit is clear, then `UniversalGroupCachingEnabled` 0x20,
  `WindowsServer2003KCCBehaviorEnabled` 0x40,
  `WindowsServer2000KCCISTGSelectionBehaviorEnabled` 0x80,
  `WindowsServer2000BridgeheadSelectionMethodEnabled` 0x100,
  `ScheduleHashingEnabled` 0x200 and `RedundantServerTopologyEnabled` 0x400,
  each `$true` when its bit is set. `WindowsServer2003KCCIgnoreScheduleEnabled`
  0x800 and `WindowsServer2003KCCSiteLinkBridgingEnabled` 0x1000 are not in
  that table: their bits come from the public `ntdsapi.h`
  (`NTDSSETTINGS_OPT_W2K3_IGNORE_SCHEDULES`, `_W2K3_BRIDGES_REQUIRED`), and
  their polarity from the property names, not compared with a Windows
  controller. A site without that object reads them as `$null`, and a write of
  them stops with an `ADException` before anything is written.
- `-InterSiteTopologyGenerator` and `-ReplicateFromDirectoryServer` take a
  directory server by name, DNS host name, GUID, or the distinguished name of
  its server object, NTDS Settings object or computer account, and write its
  NTDS Settings object; a server object without one is not a directory server
  and is an `ADIdentityNotFoundException`.
- `ActiveDirectorySchedule` is `SambaAD.Management.ActiveDirectorySchedule`:
  `RawSchedule`, seven days from Sunday by 24 hours by four quarters,
  `ResetSchedule()`, `SetDailySchedule(from hour, from minute, to hour, to
  minute)` and `SetSchedule(day or days, ...)`, with the `HourOfDay` and
  `MinuteOfHour` enumerations, as Microsoft's example uses it:
  `SetDailySchedule('Twenty', 'Zero', 'TwentyTwo', 'Thirty')` turns on
  20:00 to 22:30, the end excluded, so the last quarter of a day, 23:45 to
  24:00, is turned on through `RawSchedule[day, 23, 3]`. It is written as the SCHEDULE structure
  of [MS-ADTS] (188 bytes, one byte an hour, the low four bits its quarters),
  hours in UTC as the structure holds them; whether the Windows class shifts
  them from local time has not been compared. Scripts written for Windows
  build `System.DirectoryServices.ActiveDirectory.ActiveDirectorySchedule`,
  which does not exist on Linux: they build the module's type instead.
- `ReplicationSchedule`, `InterSiteTopologyGenerator` and the other values of
  the NTDS Site Settings object, `InterSiteTransportProtocol` (the container
  a link or bridge lies in) and `ReplicateToDirectoryServer` (the NTDS
  Settings object a connection lies under) are not attributes of the object,
  so `-Filter` refuses them with a `FilterException` that says so.
  `AutoGenerated` is a test of bit 0x1 of the connection's `options`
  (`NTDSCONN_OPT_IS_GENERATED`), and `ReplicateFromDirectoryServer` in a
  filter takes a directory server by name, as Microsoft's example writes it,
  as well as its NTDS Settings object.
- `Move-ADDirectoryServerOperationMasterRole` checks the roles as
  `samba-tool fsmo transfer` and `seize` check them: the object that carries
  a role must exist, an `ADException` `The 'RIDMaster' role is not present in
  this domain ...` otherwise; a role the target already holds is left as it
  is; a role no controller holds cannot be transferred without `-Force`, an
  `ADException`; a read-only controller holds no role, an
  `ArgumentException`. The Windows module sends the `MoveADOperationMasterRole`
  action of [MS-ADCAP] 3.4.4.6 to the Web Services of the controller that is
  to hold the role, which transfers it through the rootDSE operation of
  [MS-ADTS] 3.1.1.3.3 (`becomeRidMaster`, `becomePdc` and the others) and,
  with `Seize` and only once a transfer has failed, writes `fSMORoleOwner`.
  samba-adws up to 1.0.6 cannot transfer: its `Put` takes the object
  reference as a distinguished name, so no rootDSE modify reaches the
  directory, and its `MoveADOperationMasterRole` handler writes
  `fSMORoleOwner` at once, whatever `Seize` says, for the first NTDS Settings
  object of the forest rather than its own, so the module does not use it.
  - Without `-Force`, a role that would move raises `ADNotSupportedException`
    before anything is sent: run `samba-tool fsmo transfer --role=<role>` on
    the controller that is to hold it.
  - With `-Force`, the role is seized as `samba-tool fsmo seize --force`
    seizes it: `fSMORoleOwner` of the role's object is replaced with the
    target's NTDS Settings object, through a `Put` sent to the Web Services
    of the target itself (samba-tool writes it on the controller that is to
    hold the role), then read back there; a value that differs is an
    `ADException`. Windows tries a transfer first; the module cannot, and
    writes a warning when another controller holds the role. Each role asks
    `ShouldProcess`. The target must run samba-adws.
  - A RID master is seized only by a controller whose computer object has a
    RID set (`rIDSetReferences`): `samba-tool fsmo seize --role=rid` makes a
    missing one with `create_own_rid_set`, which allocates a RID pool and has
    no ADWS operation, so the module raises `ADNotSupportedException`. A
    controller joined to the domain normally has one.
  - The DNS roles (`domaindns`, `forestdns`) are not operations master roles
    of the Windows module; `samba-tool fsmo` moves them.

What these cmdlets do not do yet:

- No live test moves a role or a domain controller: the lab's one controller
  holds every role, so only the roles already held, the refusals and
  `-WhatIf` run. A seizure has not been run against a second controller.
  The refusal of a role that would move follows from the code only.
- `Set-ADReplicationConnection` is checked through its refusals only: a
  single controller has no connection, and none is made to test it.
- Protection of a site, a subnet, a link or a bridge is written as for other
  objects, which denies the deletion of children on the container above it,
  such as `CN=Sites`; the live tests leave it out so as not to change those
  containers.
- The default property sets of the topology objects come from Microsoft's
  documentation and published output, not from a run against Windows; the
  values of `WindowsServer2003KCCBehaviorEnabled` and the two bits above
  0x400 have not been compared with one.

### Claims, central access and authentication policies

These objects live in the Services container of the configuration partition:
claim types, resource properties, their value types and lists, central access
rules and policies and claims transformation policies under
`CN=Claims Configuration,CN=Services`, authentication policies and silos under
`CN=AuthN Policy Configuration,CN=Services`. Samba AD 4.22 has their schema,
and its KDC applies authentication policies and silos at the 2016 functional
level.

The reads take the Identity and Filter parameter sets and `-LDAPFilter`, with
`-ResultPageSize` and `-ResultSetSize` where the Windows cmdlet has them; none
has `-SearchBase` or `-SearchScope`:

| Cmdlet | Returns | Objects searched | Under |
|---|---|---|---|
| `Get-ADClaimType` | `ADClaimType` | `(objectClass=msDS-ClaimType)` | `CN=Claim Types` |
| `Get-ADResourceProperty` | `ADResourceProperty` | `(objectClass=msDS-ResourceProperty)` | `CN=Resource Properties` |
| `Get-ADResourcePropertyValueType` | `ADResourcePropertyValueType` | `(objectClass=msDS-ValueType)` | `CN=Value Types` |
| `Get-ADResourcePropertyList` | `ADResourcePropertyList` | `(objectClass=msDS-ResourcePropertyList)` | `CN=Resource Property Lists` |
| `Get-ADClaimTransformPolicy` | `ADClaimTransformPolicy` | `(objectClass=msDS-ClaimsTransformationPolicyType)` | `CN=Claims Transformation Policies` |
| `Get-ADCentralAccessRule` | `ADCentralAccessRule` | `(objectClass=msAuthz-CentralAccessRule)` | `CN=Central Access Rules` |
| `Get-ADCentralAccessPolicy` | `ADCentralAccessPolicy` | `(objectClass=msAuthz-CentralAccessPolicy)` | `CN=Central Access Policies` |
| `Get-ADAuthenticationPolicy` | `ADAuthenticationPolicy` | `(objectClass=msDS-AuthNPolicy)` | `CN=AuthN Policies` |
| `Get-ADAuthenticationPolicySilo` | `ADAuthenticationPolicySilo` | `(objectClass=msDS-AuthNPolicySilo)` | `CN=AuthN Silos` |

`-Identity` takes the distinguished name, GUID or name, and for claim types,
resource properties and value types the display name too, as Microsoft's
examples name them (`Get-ADClaimType Title`). In `-Filter`, a property that
links to another object takes its name as well as its distinguished name
(`SharesValuesWith -eq 'Country'`, `UserAuthenticationPolicy -eq 'Tier0'`,
`SourceAttribute -eq 'title'`); `ValueType` and `RollingNTLMSecret` take the
names of their enumerations, and the TGT lifetimes minutes. `Rule` and the
`AllowedToAuthenticate` conditions are kept in documents and descriptors that
LDAP cannot compare, and are refused in `-Filter`.

On reading:

- `SuggestedValues` are the items of the `msDS-ClaimPossibleValues` document,
  each an `ADSuggestedValueEntry` of `Value`, `DisplayName` and
  `Description`.
- `Rule` is the text of the `Rules` element of the `msDS-TransformationRules`
  document.
- The `AllowedToAuthenticateFrom` and `AllowedToAuthenticateTo` conditions of
  a policy are binary security descriptors, returned as SDDL text converted
  with the domain's SID as Samba renders it, every operation of a condition in
  parentheses: `O:SYG:SYD:(XA;OICI;CR;;;WD;(Member_of_any {SID(AU)}))`.
  The attribute itself named in `-Properties` stays bytes.
- The TGT lifetimes are minutes, from the 100-nanosecond counts stored.
- `PolicyID` is a `SecurityIdentifier`.

The writes:

| Cmdlet | What is written |
|---|---|
| `New-ADClaimType` | `msDS-ClaimType` under `CN=Claim Types`, named by its ID; from an attribute (`-SourceAttribute`), a certificate OID (`-SourceOID`) or for a transformation policy to issue (`-SourceTransformPolicy -ValueType`), with the checks of `samba-tool domain claim claim-type create` below |
| `Set-ADClaimType` | The display name, checked unused, the description, `Enabled`, `RestrictValues`, `SuggestedValues`, `AppliesToClasses`, the source, and the tables |
| `Remove-ADClaimType` | The object; `-Force` asks no confirmation |
| `New-ADResourceProperty`, `Set-ADResourceProperty`, `Remove-ADResourceProperty` | `msDS-ResourceProperty` under `CN=Resource Properties`, named by its ID; its value type set once, at creation |
| `New-ADResourcePropertyList`, `Set-ADResourcePropertyList`, `Remove-ADResourcePropertyList` | `msDS-ResourcePropertyList` under `CN=Resource Property Lists` |
| `Add-ADResourcePropertyListMember`, `Remove-ADResourcePropertyListMember` | `msDS-MembersOfResourcePropertyList`, only the resource properties that change |
| `New-ADCentralAccessRule`, `Set-ADCentralAccessRule`, `Remove-ADCentralAccessRule` | `msAuthz-CentralAccessRule` under `CN=Central Access Rules`: `CurrentAcl` (`msAuthz-EffectiveSecurityPolicy`), `ProposedAcl` (`msAuthz-ProposedSecurityPolicy`) and `ResourceCondition` (`msAuthz-ResourceCondition`), each checked and stored as the text given |
| `New-ADCentralAccessPolicy`, `Set-ADCentralAccessPolicy`, `Remove-ADCentralAccessPolicy` | `msAuthz-CentralAccessPolicy` under `CN=Central Access Policies`, with a new `msAuthz-CentralAccessPolicyID` |
| `Add-ADCentralAccessPolicyMember`, `Remove-ADCentralAccessPolicyMember` | `msAuthz-MemberRulesInCentralAccessPolicy`, only the rules that change |
| `New-ADClaimTransformPolicy`, `Set-ADClaimTransformPolicy`, `Remove-ADClaimTransformPolicy` | `msDS-ClaimsTransformationPolicyType` under `CN=Claims Transformation Policies`; the rules in `msDS-TransformationRules` |
| `Set-ADClaimTransformLink`, `Clear-ADClaimTransformLink` | The policy applied to the claims that cross a trust, on its `trustedDomain` object |
| `New-ADAuthenticationPolicy`, `Set-ADAuthenticationPolicy`, `Remove-ADAuthenticationPolicy` | `msDS-AuthNPolicy` under `CN=AuthN Policies`, with the checks of `samba-tool domain auth policy` below |
| `New-ADAuthenticationPolicySilo`, `Set-ADAuthenticationPolicySilo`, `Remove-ADAuthenticationPolicySilo` | `msDS-AuthNPolicySilo` under `CN=AuthN Silos`, with the checks of `samba-tool domain auth silo` below |
| `Grant-ADAuthenticationPolicySiloAccess`, `Revoke-ADAuthenticationPolicySiloAccess` | One account added to or deleted from `msDS-AuthNPolicySiloMembers` |
| `Set-ADAccountAuthenticationPolicySilo` | `msDS-AssignedAuthNPolicySilo` and `msDS-AssignedAuthNPolicy` of the account; `$null` clears either |

Claim types, authentication policies and silos are what `samba-tool domain
claim claim-type`, `samba-tool domain auth policy`, `samba-tool domain auth
silo` and `samba-tool user auth silo` manage, so their writes refuse, before
anything is written, what samba-tool refuses, and write through Web Services.
The checks were read from `samba/netcmd/domain/claim/claim_type.py`,
`samba/netcmd/domain/auth/policy/policy.py`,
`samba/netcmd/domain/auth/silo/silo.py` and `member.py`,
`samba/netcmd/user/auth/silo.py`, and the models of `samba/domain/models/`
(`claim_type.py`, `value_type.py`, `auth_policy.py`, `auth_silo.py`,
`model.py`) of Samba 4.22:

- **Claim types.**
  - A display name is used by one claim type only:
    `ADIdentityAlreadyExistsException` `Claim type Title already exists.`,
    for `New-ADClaimType` and for `Set-ADClaimType -DisplayName`.
  - The attribute of `-SourceAttribute` and the classes of `-AppliesToClasses`
    are found by `lDAPDisplayName` or distinguished name in the schema:
    `Could not locate title2 in attribute schema.`, `Could not locate
    person2 in class schema.`
  - The value type comes from the attribute's syntax, through samba-tool's
    table: Object(DS-DN) 2.5.5.1, String(Object-Identifier) 2.5.5.2,
    String(Unicode) 2.5.5.12 and String(NT-Sec-Desc) 2.5.5.15 give
    `MS-DS-Text`; Boolean 2.5.5.8 `MS-DS-YesNo`; Integer 2.5.5.9 and
    LargeInteger 2.5.5.16 `MS-DS-Number`; `msDS-ClaimValueType` is then read
    from that object under `CN=Value Types`. Another syntax is an
    `ArgumentException` `Unable to process attribute syntax 2.5.5.17`, and a
    missing value type object `Could not find claim value type for title.`
  - `msDS-ClaimIsSingleValued` is the attribute's `isSingleValued`; an
    `-IsSingleValued` that says otherwise is refused rather than ignored.
  - Without `-ID`, the ID is `ad://ext/<display name>:<16 random lower-case
    hexadecimal digits>`, as samba-tool makes it. The ID is the claim type's
    `cn`, of 64 characters at most, so a display name longer than 38
    characters needs an `-ID`; it is refused before anything is sent.
  - Without `-Description`, the description is the attribute's
    `adminDescription`, or else the display name.
  - `msDS-ClaimSourceType` is `AD`, `msDS-ClaimIsValueSpaceRestricted`
    `FALSE` unless `-RestrictValues`, `Enabled` `TRUE` unless `-Enabled
    $false`.
  - samba-tool requires `--class`; the Windows cmdlet does not, so
    `-AppliesToClasses` stays optional.
- **Authentication policies.**
  - A name is used by one policy only: `Authentication policy Tier0 already
    exists.`
  - The TGT lifetimes are minutes from 45 to 2147483647, as samba-tool
    requires (`MIN_TGT_LIFETIME`, `MAX_TGT_LIFETIME`): `UserTGTLifetimeMins
    must be between 45 and 2147483647, as samba-tool domain auth policy
    requires.` They are stored as 100-nanosecond counts.
  - The `AllowedToAuthenticateFrom` and `AllowedToAuthenticateTo` conditions
    are SDDL, converted to a binary security descriptor with the domain's SID
    as samba-tool converts them (`security.descriptor.from_sddl`); text that
    does not convert stops with a `SddlException`, an `ArgumentException`,
    whose message gives Samba's reason and the position: `Unable to parse
    SDDL: could not parse access string, at position 6 of 'D:(A;;KA;;;WD)'.`
    An `AllowedToAuthenticateFrom` condition is evaluated against the device
    the account signs in from, so a device-relative expression
    (`Device_Member_of`, `@DEVICE.`) is refused there with Samba's message: `a
    device-relative expression will never evaluate to true in this context
    (did you intend a user-relative expression?)`. `$null` clears a
    condition.
  - `RollingNTLMSecret` is `Disabled` unless given, samba-tool's default.
  - `Enforce`: samba-tool enforces a new policy unless `--audit` is given; the
    Windows cmdlet audits unless `-Enforce` is given, and that default, a
    parameter of the Windows cmdlet rather than a check, is the one followed:
    `msDS-AuthNPolicyEnforced` is written `FALSE` without `-Enforce`.
  - The NTLM network authentication flags are written only when given.
    samba-tool 4.22's create passes them to its model as
    `user_allow_ntlm_auth`, a name the model does not have
    (`user_allow_ntlm_network_auth`), so it never writes them.
- **Silos.**
  - A name is used by one silo only: `Authentication silo Tier0 already
    exists.`
  - The user, service and computer policies are found by distinguished
    name or name, as samba-tool finds them, and here by GUID too:
    `Authentication policy Tier0 not found.`
  - `Enforce` follows the Windows default as for policies:
    `msDS-AuthNPolicySiloEnforced` is `FALSE` without `-Enforce`.
  - `Grant-` and `Revoke-ADAuthenticationPolicySiloAccess` add or delete the
    one account in `msDS-AuthNPolicySiloMembers` in one change, as
    samba-tool's `grant` and `revoke` do, so granting a member twice or
    revoking one that is not there fails as it does, with its message:
    `Failed to grant access to silo member: <the directory's error>`,
    `Failed to revoke silo member: <the directory's error>`.
  - `Set-ADAccountAuthenticationPolicySilo` assigns the silo as `samba-tool
    user auth silo assign` does. samba-tool reports an account assigned to a
    silo it is not a member of as `revoked`; the cmdlet writes a warning, since
    the KDC applies a silo to its members only.
- **Protection from accidental deletion.** `-ProtectedFromAccidentalDeletion
  $true` writes what samba-tool's `protect` writes, a deny of Delete and
  Delete Subtree to Everyone, `(D;;DTSD;;;WD)`, on the object only, and leaves
  the container above it as it is. The directory still lets an account that
  may delete the container's children delete such an object, as [MS-ADTS]
  allows either right; Windows also denies Delete Child on the container,
  which would change these shared built-in containers. So the `Remove-`
  cmdlets of these objects refuse a protected one themselves, before anything
  is sent: an `ADAccessDeniedException` `Access is denied: '<dn>' is
  protected from accidental deletion; set its ProtectedFromAccidentalDeletion
  property to $false first.` `Remove-ADObject` refuses such an object under
  `CN=Services` of the configuration partition the same way; another client
  can still delete it.

The other objects have no samba-tool command, and follow [MS-ADTS] and
[MS-ADA2]:

- **Resource properties.** `-ResourcePropertyValueType` names a value type
  under `CN=Value Types`, written in `msDS-ValueTypeReference`. A given
  `-ID` must be a prefix of 1 to 15 characters, an underscore and a suffix of
  1 to 16 characters, all valid in a file name, as Microsoft Learn describes
  it; without one, the ID is the first 15 letters and digits of the display
  name, an underscore and 16 random upper-case hexadecimal digits. `Enabled`
  is `TRUE` unless `-Enabled $false`; `IsSecured` is written only when given.
  No resource property list is changed.
- **Central access rules.** `CurrentAcl` and `ProposedAcl` must convert as
  SDDL (with the conversion above), and `ResourceCondition` as the condition
  of a conditional ACE ([MS-DTYP] 2.5.1.1): `The ResourceCondition 'x' is not
  a conditional expression ([MS-DTYP] 2.5.1.1) in parentheses.` Each is stored
  as the text given. Nothing is written for one not given.
- **Central access policies.** Samba does not make the central access policy
  ID, so `New-ADCentralAccessPolicy` does: `S-1-17-` and four random 32-bit
  numbers, the authority 17 of central access policy IDs, checked against
  those of the other policies.
- **Claims transformation policies.** `-Rule` is stored as given; `-AllowAll`,
  `-DenyAll`, `-AllowAllExcept` and `-DenyAllExcept` build the rules in the
  claims transformation rules language ([MS-CTA]): `C1:[] => Issue(claim =
  C1);`, no rule, `C1:[Type != "<ID>", Type != "<ID>"] => Issue(claim =
  C1);`, and one `C1:[Type == "<ID>"] => Issue(claim = C1);` for each claim
  type, each claim type by its ID. `New-ADClaimTransformPolicy` without any of
  them allows all. The rules are kept in
  `<ClaimsTransformationPolicy><Rules version="1"><![CDATA[...]]></Rules></ClaimsTransformationPolicy>`;
  rules that hold `]]>` are refused, and so is a claim type whose ID holds a
  double quote, which a string of the rules cannot hold.
- **Transformation links.** `-TrustRole Trusted` writes the trust's
  `msDS-EgressClaimsTransformationPolicy` and `Trusting` its
  `msDS-IngressClaimsTransformationPolicy`, the attributes the
  `TrustedPolicy` and `TrustingPolicy` properties of `Get-ADTrust` read.
  `Clear-ADClaimTransformLink` clears the role given, or both, and with
  `-Policy` only where that policy is linked.

Common to all of them:

- `msDS-ClaimValueType`, `msDS-ClaimIsSingleValued` and
  `msDS-ValueTypeReference` are system-only in the schema: the directory sets
  them when the object is created and refuses any change. `Set-` refuses
  `ValueType`, `IsSingleValued`, `ResourcePropertyValueType`, `ID` and
  `PolicyID`, through `-Instance` too, with an `ArgumentException` that says
  so. `Set-ADClaimType -SourceAttribute` takes an attribute only if it gives
  the claim type's value type and single-valuedness, and `-SourceOID` only for
  a single-valued Boolean claim type.
- A claim type sourced from a certificate OID is a single-valued Boolean,
  `msDS-ClaimSourceType` `Certificate` and the OID in `msDS-ClaimSource`. No
  published rule found gives the value type of such a claim: Boolean, the
  claim being whether the certificate carries the OID, is an assumption here.
- `AppliesTo`, `IncomingTrust`, `OutgoingTrust` and `ResourceProperties` are
  back links, which the directory computes: they are refused as properties to
  write.
- The SDDL conversion (`csharp/SambaAD/Data/Sddl.cs`) follows Samba's,
  conditional ACEs included, and `tests/test_sddl.ps1` checks it against 71
  conversions Samba 4.22 made. Resource attribute ACEs (`RA`) are refused:
  `resource attribute ACEs (RA) are not supported by SambaAD's SDDL
  conversion`. A domain-relative alias such as `DA` inside `SID()` of a
  condition is converted with the domain's SID; Samba's Python binding of the
  same conversion crashed on such text, so those cases have no Samba result to
  compare with.

What these cmdlets do not do yet:

- The rules of a claims transformation policy are not checked against the
  grammar of [MS-CTA], as a Windows controller checks them, and
  `msDS-TransformationRulesCompiled` is not written; Samba does not compile
  them either.
- `Set-` and `Clear-ADClaimTransformLink` are checked through their refusals
  only: the lab domain has no trust, and no trust is modified to test them.
- Protection is the weaker form described above.
- The live tests do not sign in with the accounts they assign to a silo, so
  the KDC's use of the policies and silos is not exercised.
- The default property sets come from Microsoft's documentation and published
  output, not from a run against Windows.

### The Recycle Bin and deleted objects

Wave W6. The three cmdlets, `Get-ADObject -IncludeDeletedObjects` and
`Remove-ADObject -IncludeDeletedObjects` need
samba-adws with the changes made after 1.0.7, and the Recycle Bin itself a
Samba that enables and restores as Windows does: the HardenSamba Samba build,
with `harden:recycle bin = yes` in `smb.conf` on every domain controller of
the forest. None of them has been run against a controller yet.

| Cmdlet | What is sent |
|---|---|
| `Get-ADObject -IncludeDeletedObjects` | The Show Deleted (`1.2.840.113556.1.4.417`) and Show Deactivated Links (`1.2.840.113556.1.4.2065`) controls on every `Pull` of a search and in the body of a `Get`, as MS-WSPELD places them, Show Deleted critical and Show Deactivated Links not, since a stock Samba refuses it critical; the objects carry the `Deleted` property |
| `Remove-ADObject -IncludeDeletedObjects` | The same two controls on the reads that find the object and in the body of the `Delete`, followed by the tree-delete control (`1.2.840.113556.1.4.805`) with `-Recursive`: it empties the Recycle Bin, the directory recycling a deleted object once the Recycle Bin is enabled |
| `Enable-ADOptionalFeature` | The `ChangeOptionalFeature` custom action of MS-ADCAP 3.4.4.1 on the `TopologyManagement` endpoint, with the `ca:Server` header: `DistinguishedName` the scope, `Enable` `true`, `FeatureId` the feature's `msDS-OptionalFeatureGUID` |
| `Disable-ADOptionalFeature` | The same action with `Enable` `false` |
| `Restore-ADObject` | A `Put` on the deleted object: `isDeleted` deleted, `ad:relativeDistinguishedName` and `ad:container-hierarchy-parent` replaced, the Show Deleted control in the `ModifyRequest` |

- **The feature.** `-Identity` takes the feature's name, such as `Recycle Bin
  Feature`, its distinguished name, or a GUID, looked for both as its
  `objectGUID` and as its `msDS-OptionalFeatureGUID`.
- **The scope.** `-Scope ForestOrConfigurationSet` writes to the partitions
  container, `CN=Partitions,<configuration naming context>`; `-Target` must
  name the forest: the DNS or NetBIOS name of its root domain, the root
  domain's distinguished name or the partitions container. `-Scope Domain`
  takes the naming context of the domain `-Target` names as `Get-ADDomain
  -Identity` takes it, which must be held by the controller `-Server` names.
  `Unknown` is refused. The feature must apply to the scope, as
  `msDS-OptionalFeatureFlags` says: 1 for the forest, 2 for a domain. The
  Recycle Bin is a forest feature.
- **Enabling.** Before anything is sent, `Enable-ADOptionalFeature` checks the
  forest functional level against `msDS-RequiredForestBehaviorVersion`, and
  for a domain scope the domain's against `msDS-RequiredDomainBehaviorVersion`
  (an `ADException` naming both levels), and that the scope is not among the
  objects of `msDS-EnabledFeatureBL` already (`The optional feature 'Recycle
  Bin Feature' is already enabled on '...'.`). A feature that cannot be
  disabled (flag 4 of `msDS-OptionalFeatureFlags` unset), such as the Recycle
  Bin, is announced with the warning of the Windows cmdlet, `Enabling
  'Recycle Bin Feature' on '...' is an irreversible action! ...`, and the
  cmdlet's `ConfirmImpact` is `High`: it asks for confirmation unless
  `-Confirm:$false`. The directory checks the right, *Manage Optional
  Features*, which the Enterprise Admins hold, and, in the HardenSamba build,
  turns every existing tombstone into a recycled object.
- **Disabling.** `Disable-ADOptionalFeature` checks the feature and the scope
  only, and reports the server's refusal: samba-adws refuses to disable any
  feature, and a directory refuses to disable the Recycle Bin.
- **Restoring.** `Restore-ADObject -Identity` takes a deleted object read by
  `Get-ADObject -IncludeDeletedObjects`, its distinguished name, or its GUID,
  looked for in `-Partition`, the domain by default; a name is refused as for
  the other `ADObject` cmdlets. Every read carries the controls of
  `-IncludeDeletedObjects`. The object must carry `isDeleted` (an
  `ADException` otherwise). `isRecycled` is not checked: Samba sets it on
  every tombstone made while the Recycle Bin is disabled, and those are
  restored as a Windows controller reanimates a tombstone; once the Recycle
  Bin is enabled a recycled object is not returned under Show Deleted (only
  Show Recycled shows it), so it is not found
  (`ADIdentityNotFoundException`). The relative name keeps the
  deleted object's naming attribute, with the value of `-NewName`, else
  `msDS-LastKnownRDN`; the parent is `-TargetPath`, found as
  `Move-ADObject -TargetPath` is, else `lastKnownParent`, and an object
  without one needs `-TargetPath`. The directory refuses a parent that does
  not exist or is itself deleted. `-PassThru` reads the restored object back.
- **Against older software.** samba-adws up to 1.0.7 applies none of the
  controls on a `Get` or a `Pull`, so `-IncludeDeletedObjects` returns no
  deleted object, and only tree delete on a `Delete`, so `Remove-ADObject
  -IncludeDeletedObjects` does not find the deleted object; its
  `ChangeOptionalFeature` writes `msDS-EnabledFeature`, which every controller
  refuses as `can only be modified as system`; and it
  renames the deleted object of a restore, which the directory refuses. A
  stock Samba refuses `enableOptionalFeature` from any account but its own
  system account, `rootdse: Insufficient rights for enableoptionalfeature`.

What these cmdlets do not do yet:

- None of them, nor `-IncludeDeletedObjects`, is covered by the live tests:
  enabling the Recycle Bin cannot be undone, and the lab forest must not
  change. `tests/test_requests.ps1` checks the request bodies offline.
- Which form of the restore `Put` the Windows cmdlet sends was not observed:
  samba-adws takes the relative name and parent sent here, a
  `distinguishedName`, or neither.
- The errors of the checks made before sending were not compared with the
  Windows cmdlet's; the warning text follows its published output.

Every other cmdlet is exported, binds its parameters as on Windows, and stops.

## Not implemented and not supported

The two errors mean different things, and a script can tell them apart.

**Not implemented yet.** 6 cmdlets that a Samba controller can back stop with
a terminating `System.NotImplementedException`, category `NotImplemented`,
whose message names the cmdlet: `Sync-ADObject is not implemented in
SambaAD yet.` They stop once their parameters are bound, before a server is named or
contacted, so they raise this error with or without `-Server`. They are the
work of the [waves still to come](#still-to-come).

They are `Sync-ADObject`, and the replication reads `Get-ADReplicationAttributeMetadata`,
`Get-ADReplicationFailure`, `Get-ADReplicationPartnerMetadata`,
`Get-ADReplicationQueueOperation` and
`Get-ADReplicationUpToDatenessVectorTable`.

Authentication policies and silos, claim types, resource properties and
central access policies were never in the next group: Samba AD 4.22 holds
them, and they are implemented (see
[Claims, central access and authentication policies](#claims-central-access-and-authentication-policies)).

**Not supported.** 11 cmdlets act on something a Samba controller does not
have. They stop with a terminating `SambaAD.Management.ADNotSupportedException`,
category `NotImplemented`, whose message gives the reason:

| Cmdlet | Reason |
|---|---|
| `Get-ADDCCloningExcludedApplicationList` | cloning a domain controller is a Windows Server virtualization feature |
| `New-ADDCCloneConfigFile` | cloning a domain controller is a Windows Server virtualization feature |
| `Install-ADServiceAccount` | it configures the local Windows computer's LSA |
| `Uninstall-ADServiceAccount` | it configures the local Windows computer's LSA |
| `Test-ADServiceAccount` | it tests the local Windows computer's LSA |
| `Reset-ADServiceAccountPassword` | it resets the secret held by the local Windows computer's LSA |
| `Start-ADServiceAccountMigration` | delegated managed service accounts are absent from the Samba schema |
| `Complete-ADServiceAccountMigration` | delegated managed service accounts are absent from the Samba schema |
| `Reset-ADServiceAccountMigration` | delegated managed service accounts are absent from the Samba schema |
| `Undo-ADServiceAccountMigration` | delegated managed service accounts are absent from the Samba schema |
| `Show-ADAuthenticationPolicyExpression` | it opens a Windows dialog box |

The list is `OUT_OF_REACH` in `csharp/codegen/generate.py`. Parameters of
implemented cmdlets raise the same exception: `-AuthType Basic` and
`Move-ADObject -TargetServer` naming another server; and so does
`Move-ADDirectoryServerOperationMasterRole` for a role to transfer without
`-Force`, which samba-adws cannot transfer yet, and for a RID master seized by
a controller without a RID set (see [Topology](#topology)).

## -Server

Every cmdlet takes `-Server`, and every cmdlet added later must: the module
never looks for a domain controller on its own. The Windows cmdlets find theirs
through the locator, by asking for a controller that advertises Active
Directory Web Services, and a stock Samba controller does not announce itself
that way. Here the controller is always named, which works against any Samba
controller running samba-adws.

The name comes, in this order:

1. from `-Server`, given on the command or through `$PSDefaultParameterValues`,
   where `$PSDefaultParameterValues['*-AD*:Server'] = 'dc1.example.com'` names
   it once for a session;
2. from the `SAMBA_AD_SERVER` environment variable.

A value of only whitespace counts as none. With none, an implemented cmdlet
contacts nothing and stops with a terminating error whose
`FullyQualifiedErrorId` begins `ActiveDirectoryCmdlet:SambaAD.ServerRequired`,
category `InvalidArgument`. A pipeline does not carry the name from one
command to the next: each command takes it from its own sources.

The value is a DNS host name or an IPv4 address, optionally followed by
`:port`. The port selects the directory instance, as on Windows: none or 389
the domain, 3268 the global catalog. The Web Services themselves are reached
on TCP 9389, or on the port the `SAMBAAD_ADWS_PORT` environment variable gives.
Kerberos asks for the service principal `host/<name>`, so name the controller
by the DNS name its host principal carries; an IP address usually has no such
principal. Any other value stops with `System.ArgumentException`, `The server
'<value>' is not a host name or host:port.`, before anything is sent. The
global catalog instance has not been exercised against the lab controller.

Where the Windows cmdlet has no `-Server`, the module adds one. That is a
deliberate deviation from the parity rule, so that every cmdlet names its
controller:

- `Get-ADDCCloningExcludedApplicationList`, `New-ADDCCloneConfigFile`
- `Install-ADServiceAccount`, `Uninstall-ADServiceAccount`,
  `Test-ADServiceAccount`, `Reset-ADServiceAccountPassword`
- `Get-ADReplicationFailure`, `Get-ADReplicationPartnerMetadata`,
  `Get-ADReplicationUpToDatenessVectorTable`

`Sync-ADObject` keeps the parameter Windows gives it: `-Destination`, whose
alias is `Server`. `Get-ADDomainController` has `-Server` in its Identity and
Filter sets on Windows and none in its `DiscoverByService` set (`-Discover`);
here it has `-Server` in all three. The generator adds `-Server` to every
parameter set that lacks it, and `tests/test_cmdlet_surface.ps1` checks it set
by set. The cmdlet is not implemented yet.

## -AuthType and -Credential

`-AuthType Negotiate`, the default, authenticates with Kerberos through the
caller's ticket. `-AuthType Basic` stops with `ADNotSupportedException`: the
server offers Negotiate/Kerberos only.

`-Credential` is passed to WCF as a Windows credential, on a session of its own
([architecture.md](architecture.md#session-pooling)). It has not been tested,
on Linux or elsewhere; obtain a ticket with `kinit` before starting `pwsh`
instead.

## Identity resolution

`-Identity` has the Windows module's type for each cmdlet: `ADUser`,
`ADComputer`, `ADGroup`, `ADObject`, `ADOrganizationalUnit`. PowerShell
converts the value through that type's constructors, from a string, a
`Guid`, a `SambaAD.Management.SecurityIdentifier`, or another object of the
module, which brings its distinguished name. A string is classified by its
shape, after the whitespace around it is dropped:

| Form | Recognised by |
|---|---|
| GUID | any form `Guid.TryParse` reads, braces or not |
| SID | `S-1-` followed by numeric parts |
| Distinguished name | a leading `attribute=` |
| Name | anything else |

The server finds an object only by its distinguished name, so every other form
costs a search. The search runs in `-Partition`, by default the domain's
`defaultNamingContext`, and is limited to the cmdlet's class:

| Form | How it is found |
|---|---|
| Distinguished name | a `Base` search of that name |
| GUID | a `Subtree` search for `objectGUID`, as escaped bytes |
| SID, for `Get-ADUser`, `Get-ADComputer`, `Get-ADGroup` | a `Subtree` search for `objectSid` |
| Name, for `Get-ADUser`, `Get-ADComputer`, `Get-ADGroup` | a `Subtree` search for `sAMAccountName`; `Get-ADComputer` also matches the name with a trailing `$` |
| Anything else, for `Get-ADObject` and `Get-ADOrganizationalUnit` | a `Subtree` search for `name` |

Windows' `Get-ADObject` and `Get-ADOrganizationalUnit` take a distinguished
name or a GUID only; the search by `name` is a leniency of this module. A SID
given to them is searched as a `name` and is not found.

No object, an object of another class (`Get-ADUser` on a group or on a
computer), or a distinguished name the server reports as missing, stop with a
terminating `ADIdentityNotFoundException` in Windows' wording:

```text
Cannot find an object with identity: 'nobody-here' under: 'DC=example,DC=com'.
```

More than one match stops with `ADMultipleMatchingIdentitiesException` rather
than choosing one.

## -Filter

`-Filter` is the Windows module's expression language, not PowerShell code. The
module translates it into an LDAP filter on the client
(`csharp/SambaAD/Query/FilterTranslator.cs`) and joins it to the cmdlet's class
filter; a filter that does not translate stops before anything is sent, even
before `-Server` is looked at.

An expression is comparisons, `<property> <operator> <value>`, joined by
`-and` and `-or`, negated by `-not`, grouped by parentheses. `-not` binds
tightest, then `-and`, then `-or`. `*` alone matches every object of the
cmdlet's class.

| Operator | LDAP form |
|---|---|
| `-eq` | `(attr=value)`, or `(!(attr=*))` when the value is `$null` |
| `-ne` | `(!(attr=value))`, or `(attr=*)` when the value is `$null` |
| `-lt` | `(!(attr>=value))` |
| `-le` | `(attr<=value)` |
| `-gt` | `(!(attr<=value))` |
| `-ge` | `(attr>=value)` |
| `-like` | `(attr=pattern)`, `*` kept as the wildcard |
| `-notlike` | `(!(attr=pattern))` |
| `-approx` | `(attr~=value)` |
| `-band` | `(attr:1.2.840.113556.1.4.803:=value)` |
| `-bor` | `(attr:1.2.840.113556.1.4.804:=value)` |
| `-recursivematch` | `(attr:1.2.840.113556.1.4.1941:=value)` |
| `-and` | `(&...)` |
| `-or` | `(\|...)` |
| `-not` | `(!...)` |

LDAP offers no strict comparison, so `-lt` and `-gt` are the negation of the
inclusive form, which an object without the attribute also satisfies. The three
matching-rule identifiers are the ones published in MS-ADTS 3.1.1.3.4.4; none is
invented here. `$null` is accepted with `-eq` and `-ne` only.

Values:

| Written | Read as |
|---|---|
| `'text'` or `"text"` | text; a doubled quote stands for one |
| a number | a 64-bit integer |
| `$null`, `$true`, `$false` | null, true, false |
| `$name`, `$name.Property` | the variable, or its property, read from the scope the cmdlet runs in |
| any other word | text |

A value is written as the attribute stores it: `$true` as `TRUE`; a `DateTime`
as a 100-nanosecond count since 1601 for `accountExpires`, `pwdLastSet`,
`lastLogon`, `lastLogonTimestamp`, `badPasswordTime` and `lockoutTime`, and as
a generalized time for `whenCreated`, `whenChanged`, `createTimeStamp` and
`modifyTimeStamp`; a SID as its `S-1-...` text; an enumeration value as its
number; a `Guid` as escaped bytes, with `-eq` and `-ne` only. Every value is
escaped per RFC 4515 section 3, `\`, `*`, `(`, `)` and NUL becoming hex
escapes, so a value holding `*)` matches literally and cannot close its own
assertion; under `-like` and `-notlike`, `*` stays the wildcard and its
neighbours are still escaped.

Property names are read for the cmdlet's object type. A Windows property name
of that type stands for the attribute behind it, such as `EmailAddress` for
`mail`, `Surname` for `sn`, `SamAccountName` for `sAMAccountName`, `Created`
for `whenCreated`, `SID` for `objectSid`; the tables under
[Default property sets](#default-property-sets) list them. Any other name is
taken as an LDAP attribute name, which must start with a letter and hold only
letters, digits and hyphens. Some properties are bits of a flags attribute,
compared with `-eq` and `-ne` only:

| Property | Test |
|---|---|
| `Enabled` | bit `0x2` of `userAccountControl` clear |
| `PasswordNeverExpires` | bit `0x10000` of `userAccountControl` set |
| `PasswordNotRequired` | bit `0x20` |
| `SmartcardLogonRequired` | bit `0x40000` |
| `TrustedForDelegation` | bit `0x80000` |
| `AccountNotDelegated` | bit `0x100000` |
| `DoesNotRequirePreAuth` | bit `0x400000` |
| `GroupCategory` | `Security` or 1: bit `0x80000000` of `groupType` set; any other value: clear |
| `GroupScope` | `Global` or 1: bit `0x2`; `DomainLocal` or 0: bit `0x4`; `Universal` or 2: bit `0x8` |

```powershell
Get-ADUser -Filter 'Enabled -eq $true -and Surname -like "D*"' -Server dc1.example.com
$name = 'alice'
Get-ADUser -Filter 'SamAccountName -eq $name' -Server dc1.example.com
Get-ADGroup -Filter 'GroupScope -eq "Universal"' -Server dc1.example.com
```

A construct the translator does not read stops with
`SambaAD.Query.FilterException`, an `ArgumentException`, naming it: an unknown
operator, a missing value, a group or a quote never closed, `$null` with an
ordering operator, a word after the end of the expression, a property name
that cannot be an attribute, an empty filter. `tests/test_filter.ps1` checks
49 translations and refusals offline. The translator follows Microsoft's
documentation of the language; it has not been compared with the Windows
module expression by expression.

## -Properties

Each entry is a Windows property name of the cmdlet's type, an LDAP display
name, or `*`, without regard to case. `-Properties` adds to the default set; it
does not replace it.

- A name that is a property of the type is shown under the Windows name, even
  when it was given as the LDAP name of the same spelling: `memberOf` is shown
  as `MemberOf`, `description` as `Description`.
- Any other name is shown under the attribute's name as the server spells it,
  and is fetched as that attribute. `whenCreated` stays `whenCreated`, beside
  the property `Created` when both are asked for.
- Every name asked for is present on every object, `$null` when the object
  holds no value, so one result set has one shape for `Select-Object *` and
  `Export-Csv`.
- The module does not check names against the schema. How the server answers
  a name the schema does not define has not been tested; Windows refuses it.

`-Properties *` reads each object whole with its own WS-Transfer `Get`, one
exchange per object returned. The object then carries every property of its
type and every attribute the server returned, under its LDAP name, unless a
property of the same name, compared without regard to case, is already there:
`sn` appears beside `Surname`, while `objectGUID` is the `ObjectGUID` property.
Which constructed attributes the server includes in a whole-object read is the
server's choice; the module asks for none by name.

## Default property sets

Returned when `-Properties` is absent, as the Windows module returns them. The
sets and property tables are in `csharp/SambaAD/Data/ADTypes.cs`.

| Type | Default properties |
|---|---|
| `ADObject` | DistinguishedName, Name, ObjectClass, ObjectGUID; and Deleted with `Get-ADObject -IncludeDeletedObjects` |
| `ADOrganizationalUnit` | City, Country, DistinguishedName, LinkedGroupPolicyObjects, ManagedBy, Name, ObjectClass, ObjectGUID, PostalCode, State, StreetAddress |
| `ADGroup` | DistinguishedName, GroupCategory, GroupScope, Name, ObjectClass, ObjectGUID, SamAccountName, SID |
| `ADComputer` | DistinguishedName, DNSHostName, Enabled, Name, ObjectClass, ObjectGUID, SamAccountName, SID, UserPrincipalName |
| `ADUser` | DistinguishedName, Enabled, GivenName, Name, ObjectClass, ObjectGUID, SamAccountName, SID, Surname, UserPrincipalName |
| `ADReplicationSite` | AutomaticInterSiteTopologyGenerationEnabled, AutomaticTopologyGenerationEnabled, Description, DistinguishedName, InterSiteTopologyGenerator, ManagedBy, Name, ObjectClass, ObjectGUID, RedundantServerTopologyEnabled, ReplicationSchedule, ScheduleHashingEnabled, TopologyCleanupEnabled, TopologyDetectStaleEnabled, TopologyMinimumHopsEnabled, UniversalGroupCachingEnabled, UniversalGroupCachingRefreshSite, WindowsServer2000BridgeheadSelectionMethodEnabled, WindowsServer2000KCCISTGSelectionBehaviorEnabled, WindowsServer2003KCCBehaviorEnabled, WindowsServer2003KCCIgnoreScheduleEnabled, WindowsServer2003KCCSiteLinkBridgingEnabled |
| `ADReplicationSubnet` | DistinguishedName, Location, Name, ObjectClass, ObjectGUID, Site |
| `ADReplicationSiteLink` | Cost, DistinguishedName, Name, ObjectClass, ObjectGUID, ReplicationFrequencyInMinutes, SitesIncluded |
| `ADReplicationSiteLinkBridge` | Description, DistinguishedName, Name, ObjectClass, ObjectGUID, SiteLinksIncluded |
| `ADReplicationConnection` | AutoGenerated, DistinguishedName, Name, ObjectClass, ObjectGUID, ReplicateFromDirectoryServer, ReplicateToDirectoryServer |
| `ADClaimType` | AppliesToClasses, Description, DisplayName, DistinguishedName, Enabled, ID, IsSingleValued, Name, ObjectClass, ObjectGUID, RestrictValues, SourceAttribute, SourceOID, SourceTransformPolicy, SuggestedValues, ValueType |
| `ADResourceProperty` | AppliesToResourceTypes, Description, DisplayName, DistinguishedName, Enabled, ID, IsSecured, Name, ObjectClass, ObjectGUID, ResourcePropertyValueType, SharesValuesWith, SuggestedValues |
| `ADResourcePropertyValueType` | Description, DisplayName, DistinguishedName, IsSingleValued, Name, ObjectClass, ObjectGUID, ResourceProperties, RestrictValues, ValueType |
| `ADResourcePropertyList` | Description, DistinguishedName, Members, Name, ObjectClass, ObjectGUID |
| `ADClaimTransformPolicy` | Description, DistinguishedName, IncomingTrust, Name, ObjectClass, ObjectGUID, OutgoingTrust, Rule |
| `ADCentralAccessRule` | CurrentAcl, Description, DistinguishedName, Name, ObjectClass, ObjectGUID, ProposedAcl, ResourceCondition |
| `ADCentralAccessPolicy` | Description, DistinguishedName, Members, Name, ObjectClass, ObjectGUID, PolicyID |
| `ADAuthenticationPolicy` | AppliesTo, ComputerAllowedToAuthenticateTo, ComputerTGTLifetimeMins, Description, DistinguishedName, Enforce, Name, ObjectClass, ObjectGUID, RollingNTLMSecret, ServiceAllowedNTLMNetworkAuthentication, ServiceAllowedToAuthenticateFrom, ServiceAllowedToAuthenticateTo, ServiceTGTLifetimeMins, UserAllowedNTLMNetworkAuthentication, UserAllowedToAuthenticateFrom, UserAllowedToAuthenticateTo, UserTGTLifetimeMins |
| `ADAuthenticationPolicySilo` | AppliesTo, ComputerAuthenticationPolicy, Description, DistinguishedName, Enforce, Members, Name, ObjectClass, ObjectGUID, ServiceAuthenticationPolicy, UserAuthenticationPolicy |

The other properties each type knows by its Windows name, read with
`-Properties`:

| Type | Properties, with the attribute behind each where it differs |
|---|---|
| every type | CN, CanonicalName, Created (`whenCreated`), Modified (`whenChanged`), Deleted (`isDeleted`), ProtectedFromAccidentalDeletion |
| `ADOrganizationalUnit` | City (`l`), Country (`c`), ManagedBy, PostalCode, State (`st`), StreetAddress (`street`), LinkedGroupPolicyObjects (`gPLink`), Description, DisplayName |
| `ADGroup`, `ADComputer`, `ADUser` | SamAccountName, SID (`objectSid`), SIDHistory |
| `ADGroup` | Description, DisplayName, ManagedBy, Members (`member`), MemberOf, HomePage (`wWWHomePage`) |
| `ADComputer`, `ADUser` | AccountExpirationDate (`accountExpires`), AccountLockoutTime (`lockoutTime`), AccountNotDelegated, BadLogonCount (`badPwdCount`), CannotChangePassword, Description, DisplayName, DoesNotRequirePreAuth, Enabled, HomePage, LastBadPasswordAttempt (`badPasswordTime`), LastLogonDate (`lastLogonTimestamp`), LockedOut, MemberOf, PasswordExpired, PasswordLastSet (`pwdLastSet`), PasswordNeverExpires, PasswordNotRequired, PrimaryGroup, ServicePrincipalNames (`servicePrincipalName`), SmartcardLogonRequired, TrustedForDelegation |
| `ADComputer` | DNSHostName, UserPrincipalName, OperatingSystem, OperatingSystemVersion, OperatingSystemServicePack, Location, ManagedBy, IPv4Address |
| `ADReplicationSite` | Description, ManagedBy, and from the NTDS Site Settings object InterSiteTopologyGenerator, ReplicationSchedule (`schedule`), UniversalGroupCachingRefreshSite (`msDS-Preferred-GC-Site`) and the Booleans of `options` (see [Topology](#topology)) |
| `ADReplicationSubnet` | Location, Site (`siteObject`), Description |
| `ADReplicationSiteLink` | Cost, ReplicationFrequencyInMinutes (`replInterval`), SitesIncluded (`siteList`), Description, InterSiteTransportProtocol (the container it lies in), ReplicationSchedule (`schedule`) |
| `ADReplicationSiteLinkBridge` | Description, SiteLinksIncluded (`siteLinkList`), InterSiteTransportProtocol |
| `ADReplicationConnection` | AutoGenerated (bit 0x1 of `options`), ReplicateFromDirectoryServer (`fromServer`), ReplicateToDirectoryServer (the NTDS Settings object above it), ReplicationSchedule (`schedule`) |
| `ADClaimType` | AppliesToClasses (`msDS-ClaimTypeAppliesToClass`), Enabled, ID (`cn`), IsSingleValued (`msDS-ClaimIsSingleValued`), RestrictValues (`msDS-ClaimIsValueSpaceRestricted`), SourceAttribute (`msDS-ClaimAttributeSource`), SourceOID (`msDS-ClaimSource` of a claim whose `msDS-ClaimSourceType` is `Certificate`), SourceTransformPolicy (`msDS-ClaimSourceType` `TransformPolicy`), SuggestedValues (`msDS-ClaimPossibleValues`), ValueType (`msDS-ClaimValueType`) |
| `ADResourceProperty` | AppliesToResourceTypes (`msDS-AppliesToResourceTypes`), Enabled, ID (`cn`), IsSecured (`msDS-IsUsedAsResourceSecurityAttribute`), ResourcePropertyValueType (`msDS-ValueTypeReference`), SharesValuesWith (`msDS-ClaimSharesPossibleValuesWith`), SuggestedValues |
| `ADResourcePropertyValueType` | IsSingleValued, ResourceProperties (`msDS-ValueTypeReferenceBL`), RestrictValues, ValueType |
| `ADResourcePropertyList`, `ADCentralAccessPolicy` | Members (`msDS-MembersOfResourcePropertyList`, `msAuthz-MemberRulesInCentralAccessPolicy`); PolicyID (`msAuthz-CentralAccessPolicyID`) |
| `ADClaimTransformPolicy` | IncomingTrust (`msDS-TDOIngressBL`), OutgoingTrust (`msDS-TDOEgressBL`), Rule (`msDS-TransformationRules`) |
| `ADCentralAccessRule` | CurrentAcl (`msAuthz-EffectiveSecurityPolicy`), ProposedAcl (`msAuthz-ProposedSecurityPolicy`), ResourceCondition (`msAuthz-ResourceCondition`) |
| `ADAuthenticationPolicy` | AppliesTo (`msDS-AssignedAuthNPolicyBL`), Enforce (`msDS-AuthNPolicyEnforced`), RollingNTLMSecret (`msDS-StrongNTLMPolicy`), the TGT lifetimes (`msDS-UserTGTLifetime`, `msDS-ServiceTGTLifetime`, `msDS-ComputerTGTLifetime`), the NTLM flags and the `AllowedToAuthenticate` conditions (the attributes of the same names with `msDS-`) |
| `ADAuthenticationPolicySilo` | AppliesTo (`msDS-AssignedAuthNPolicySiloBL`), Enforce (`msDS-AuthNPolicySiloEnforced`), Members (`msDS-AuthNPolicySiloMembers`), the user, service and computer policies (`msDS-UserAuthNPolicy`, `msDS-ServiceAuthNPolicy`, `msDS-ComputerAuthNPolicy`) |
| `ADUser` | GivenName, Surname (`sn`), UserPrincipalName, City (`l`), Company, Country (`c`), Department, Division, EmailAddress (`mail`), EmployeeID, EmployeeNumber, Fax (`facsimileTelephoneNumber`), HomeDirectory, HomeDrive, HomePhone, Initials, Manager, MobilePhone (`mobile`), Office (`physicalDeliveryOfficeName`), OfficePhone (`telephoneNumber`), Organization (`o`), OtherName (`middleName`), POBox (`postOfficeBox`), PostalCode, ProfilePath, ScriptPath, State (`st`), StreetAddress, Title, LogonWorkstations (`userWorkstations`) |

`ProtectedFromAccidentalDeletion`, `CannotChangePassword`, `PrimaryGroup` and
`IPv4Address` are declared and not computed yet: they are always `$null`.
`LockedOut` and `PasswordExpired` are read from the constructed
`msDS-User-Account-Control-Computed`; whether the server returns it in a
search has not been checked.

## Value conversions

Each attribute carries the LDAP syntax the server names for it, and its values
are decoded by that syntax (`csharp/SambaAD/Data/ValueCodec.cs`):

| Syntax or attribute | Returned as |
|---|---|
| `objectSid`, and any `SidString` attribute | `SambaAD.Management.SecurityIdentifier` |
| `objectGUID`, `schemaIDGUID`, `attributeSecurityGUID`, when 16 bytes | `Guid` |
| Any other binary value | `byte[]` |
| `Integer`, `Enumeration` | `Int32`, or `Int64` when the value does not fit |
| `LargeInteger` | `Int64` |
| `Boolean` | `Boolean` |
| `GeneralizedTimeString`, `UTCTimeString` | `DateTime` in local time; the fraction of a second of a generalized time is kept |
| Anything else | `String` |

A value that does not parse under its syntax stays text. Times are local
`DateTime` values, as Windows shows `whenCreated`.

The extended properties computed from a 100-nanosecond count since 1601,
`PasswordLastSet`, `AccountExpirationDate`, `AccountLockoutTime`,
`LastBadPasswordAttempt` and `LastLogonDate`, are local `DateTime` values, and
`$null` for 0 and for `0x7FFFFFFFFFFFFFFF`, which mean "never". The attributes
themselves, asked for by their LDAP names, are decoded by their syntax like any
other attribute.
`Enabled` and the other account flags are booleans read from
`userAccountControl`; `GroupCategory` and `GroupScope` are values of the
enumerations `SambaAD.Management.ADGroupCategory` and `ADGroupScope`, read from
`groupType`. `ObjectClass` is the object's own class, the last value of
`objectClass`.

The multi-valued properties known by a Windows name, `MemberOf`, `Members`,
`ServicePrincipalNames`, `SIDHistory` and `LinkedGroupPolicyObjects`, are always
lists. An attribute shown under its LDAP name is `$null` with no value, the
value itself with one, and an array with several: its shape depends on how
many values the object holds, where Windows returns a collection.

`SambaAD.Management.SecurityIdentifier` stands for .NET's
`System.Security.Principal.SecurityIdentifier`, which exists only on Windows.
It offers `Value`, `AccountDomainSid`, `BinaryLength` and `GetBinaryForm`,
compares by value, and converts to its `S-1-...` text.

## Objects and type names

The object cmdlets return instances of the module's types, in the namespace
`SambaAD.Management`, in the hierarchy of `about_ActiveDirectory_ObjectModel`:
`ADEntity`, `ADObject`, `ADPrincipal`, `ADAccount`, then `ADUser`,
`ADComputer`, `ADGroup`, `ADOrganizationalUnit` and the others of
`Generated/Types.cs`. Each object's `PSTypeNames` lists that chain, then the
same chain under `Microsoft.ActiveDirectory.Management`, so a format file or a
script that checks a type name finds the Windows name:

```text
SambaAD.Management.ADUser
SambaAD.Management.ADAccount
SambaAD.Management.ADPrincipal
SambaAD.Management.ADObject
Microsoft.ActiveDirectory.Management.ADUser
Microsoft.ActiveDirectory.Management.ADAccount
Microsoft.ActiveDirectory.Management.ADPrincipal
Microsoft.ActiveDirectory.Management.ADObject
```

`$user -is [SambaAD.Management.ADUser]` is true. A type literal of the Windows
module, `[Microsoft.ActiveDirectory.Management.ADUser]`, does not exist here;
test `$user.PSObject.TypeNames` instead.

The properties are note properties, ordered by name without regard to case, as
Windows lists them. Each object also carries `PropertyNames`, `PropertyCount`,
and `AddedProperties`, `RemovedProperties` and `ModifiedProperties`, empty
while nothing can modify an object. The default display is the object's
properties. An object converts to its distinguished name, so `"$user"` is the
DN, and it binds to `-Identity` of the next cmdlet by value:

```powershell
Get-ADUser jdoe -Server dc1.example.com | Get-ADObject -Properties whenChanged -Server dc1.example.com
```

`Get-ADRootDSE` returns a `PSCustomObject` whose type names are
`SambaAD.Management.ADRootDSE` and `Microsoft.ActiveDirectory.Management.ADRootDSE`,
not an instance of the `ADRootDSE` class.

The module has no format data yet. PowerShell's own rule picks the view: a
table for an object of up to four displayed properties, such as a default
`ADObject`, and a list for more.

## Errors

Every failure of an implemented cmdlet is a terminating error, as the Windows
cmdlets stop on a missing identity. The exception is the one that the Windows
pages call non-terminating: a writable controller given to a password
replication policy cmdlet. `-ErrorAction SilentlyContinue` does not
suppress a terminating error, there as here; catch it with `try`/`catch`. The
exceptions are in `SambaAD.Management`:

| Exception | Base | When | Category |
|---|---|---|---|
| `ADIdentityNotFoundException` | `ADException` | No object of the cmdlet's class answers to `-Identity` | `ObjectNotFound` |
| `ADMultipleMatchingIdentitiesException` | `ADException` | More than one object answers to `-Identity` | `InvalidResult` |
| `ADServerDownException` | `ADException` | The controller cannot be reached, or the connection fails or times out | `ResourceUnavailable` |
| `ADAccessDeniedException` | `UnauthorizedAccessException` | The server refuses for lack of rights, a protected object included | `PermissionDenied` |
| `ADIdentityAlreadyExistsException` | `ADException` | The name or account name to create or give is taken: 1316 `The specified account already exists`, 1318 `The specified group already exists`, 8305 for any other name | `ResourceExists` |
| `ADPasswordComplexityException` | `ADException` | The password does not meet the domain's policy (1325), or a new user is to be enabled without one | `InvalidData` |
| `ADInvalidPasswordException` | `ADException` | The current password given is wrong (86) | `InvalidData` |
| `ADNotSupportedException` | `NotSupportedException` | A cmdlet or parameter a Samba controller cannot back | `NotImplemented` |
| `ADException` | `Exception` | Any other fault the server answers with; `ErrorCode` is the Windows error code of a refused write, else the LDAP result code when known, else 0 | `NotSpecified` |
| `SambaAD.Data.SddlException` | `ArgumentException` | SDDL text given to an authentication policy or a central access rule does not convert; the message gives Samba's reason and the position | `InvalidArgument` |

The `FullyQualifiedErrorId` has the Windows module's shape,
`ActiveDirectoryCmdlet:<exception full name>`, which PowerShell completes with
the cmdlet's class:

```text
ActiveDirectoryCmdlet:SambaAD.Management.ADIdentityNotFoundException,SambaAD.Commands.GetADUserCommand
```

The Windows module names its own namespace there,
`Microsoft.ActiveDirectory.Management`. A script that should work against both
matches the end, as in `-like 'ActiveDirectoryCmdlet:*ADIdentityNotFoundException,*'`.
The other identifiers are `ActiveDirectoryCmdlet:SambaAD.ServerRequired` for a
missing server, `ActiveDirectoryCmdlet:System.ArgumentException` for an invalid
`-Server` value, `ActiveDirectoryCmdlet:SambaAD.Query.FilterException` for a
`-Filter` that does not translate, and
`ActiveDirectoryCmdlet:System.NotImplementedException` for a cmdlet not
implemented yet. An operation the directory refuses with a Windows error code
gets the Windows module's other shape, `ActiveDirectoryServer:<code>`, as in
`ActiveDirectoryServer:8213,SambaAD.Commands.RemoveADOrganizationalUnitCommand`
for an organizational unit that is not empty. The `TargetObject` is the
identity or the filter given.

A fault becomes `ADIdentityNotFoundException` when it carries LDAP result 32,
or says "no such object" or "no such base DN"; `ADAccessDeniedException` when
it carries result 50, says "access denied" or "insufficient access", or has
the `AccessDenied` subcode; and `ADException` otherwise. A failed write is
translated further, from the LDAP result code and the Windows error code that
Samba writes in front of its text, as in `0000052D: Constraint violation`:
`0000052D` gives `ADPasswordComplexityException`, `00000056`
`ADInvalidPasswordException`, result 68 `ADIdentityAlreadyExistsException`,
result 50 `ADAccessDeniedException`, result 32 `Directory object not found`, and
the other results the Windows message and code of the same failure, such as
8213 `The directory service can perform the requested operation only on a leaf
object.` for result 66. The server's own text stays in `ServerErrorMessage`. The server sends no
result code in its faults, so the code is read from the fault text when it is
there, as in `(32, 'No such Base DN: ...')`. A connection that cannot be opened
gives Windows' wording, with the cause appended:

```text
Unable to contact the server. This may be because this server does not exist, it is currently down, or it does not have the Active Directory Web Services running: 'dc1.example.com'. (...)
```

The exception and the wording follow the Windows module for these cases only,
each a check of `tests/test_live.ps1` against the lab controller: a missing
name or distinguished name, an object of another class, an unknown host, a
missing `-Server`, a cmdlet not implemented, a cmdlet Samba cannot back. Other
failures keep the server's text. No failure has been compared with a run of the
Windows module.

## Still to come

The implementation proceeds in waves, each one a group of cmdlets moved from
`NotImplementedException` to working code:

| Wave | Content | Condition |
|---|---|---|
| W1 | The core reads that remain | Done, except `Get-ADPrincipalGroupMembership -ResourceContextServer` |
| W2 | The core writes | Done, with the limits listed under [Writes](#writes) |
| W3 | Policies, service accounts and the domain | Done, with the limits listed under [Policies, service accounts and the domain](#policies-service-accounts-and-the-domain) |
| W4 | Topology | Done, with the limits listed under [Topology](#topology); moving an operations master role waits for samba-adws |
| W5 | Claim types, resource properties, central access policies and rules, authentication policies and silos | Done, with the limits listed under [Claims, central access and authentication policies](#claims-central-access-and-authentication-policies); `Show-ADAuthenticationPolicyExpression` is not supported |
| W6 | The Recycle Bin and deleted objects | Done, with the limits listed under [The Recycle Bin and deleted objects](#the-recycle-bin-and-deleted-objects); needs samba-adws after 1.0.7, and the HardenSamba Samba build to enable the Recycle Bin |
| W7 | Replication state | Data that Samba or the server does not expose yet |

Besides the cmdlets:

- format data (`Format.ps1xml`) for the default views of the Windows module;
- the `AD:` drive provider;
- a test of `-Credential`;
- error parity with Windows beyond the cases listed under [Errors](#errors);
- a read or write of a directory from Windows: the `windows` CI job only builds
  the module there and runs the cmdlet surface, help and installer tests.
