# Harden Box for Samba AD

> The Active Directory cmdlets of the Windows module, on Linux, for Samba AD.

The PowerShell module is named **Harden Box for Samba AD** and is imported as
`SambaAD`: `Import-Module SambaAD`. The Debian package and the ecosystem
manifest, `MODULE.yaml`, keep the name `samba-powershell`.

Administering a Samba Active Directory domain from a terminal today means
`samba-tool`, `ldbsearch` and raw LDAP filters. Every administrator who came
from Windows already knows a different vocabulary: `Get-ADUser`, `New-ADGroup`,
`Set-ADAccountPassword`. Those cmdlets do not exist outside Windows, so a
Windows machine ends up wired into workflows that otherwise have no reason to
need one, and years of existing administration scripts cannot be reused. This
module aims to close that gap: the cmdlets of Microsoft's `ActiveDirectory`
module, with the same names and parameters, running on Debian, speaking to a
Samba domain controller.

It is a compiled binary PowerShell module, `SambaAD.dll`, written in C# for
.NET 8. Like the Windows module, it talks to the Active Directory Web Services
(ADWS) of the domain controller, on TCP 9389. On a Samba controller that service
is [samba-adws](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS).
The module uses the WCF net.tcp client that PowerShell 7 ships, and
authenticates with the caller's Kerberos ticket.

## Status

**38 read cmdlets work against a live Samba domain controller through ADWS:**
`Get-ADRootDSE`, `Get-ADObject`, `Get-ADUser`, `Get-ADComputer`, `Get-ADGroup`,
`Get-ADOrganizationalUnit`, `Get-ADServiceAccount`,
`Get-ADFineGrainedPasswordPolicy`, `Get-ADOptionalFeature`, `Get-ADTrust`,
`Get-ADDomain`, `Get-ADForest`, `Get-ADDomainController`,
`Get-ADDefaultDomainPasswordPolicy`, `Get-ADGroupMember`,
`Get-ADPrincipalGroupMembership`, `Get-ADAccountAuthorizationGroup`,
`Get-ADFineGrainedPasswordPolicySubject`, `Get-ADUserResultantPasswordPolicy`,
`Get-ADComputerServiceAccount`, `Search-ADAccount`,
`Get-ADDomainControllerPasswordReplicationPolicy`,
`Get-ADDomainControllerPasswordReplicationPolicyUsage`,
`Get-ADAccountResultantPasswordReplicationPolicy`, `Get-ADReplicationSite`,
`Get-ADReplicationSubnet`, `Get-ADReplicationSiteLink`,
`Get-ADReplicationSiteLinkBridge`, `Get-ADReplicationConnection`,
`Get-ADClaimType`, `Get-ADResourceProperty`, `Get-ADResourcePropertyValueType`,
`Get-ADResourcePropertyList`, `Get-ADClaimTransformPolicy`,
`Get-ADCentralAccessRule`, `Get-ADCentralAccessPolicy`,
`Get-ADAuthenticationPolicy` and `Get-ADAuthenticationPolicySilo`.
`tests/test_live.ps1` passed 186 of 186 checks against a lab controller
running Samba AD 4.22 and samba-adws 1.0.6, without writing anything.

**96 write cmdlets work too:** `New-`, `Set-` and `Remove-` for `ADUser`,
`ADComputer`, `ADGroup`, `ADOrganizationalUnit` and `ADObject`;
`Rename-ADObject` and `Move-ADObject`; `Add-` and `Remove-ADGroupMember`, `Add-`
and `Remove-ADPrincipalGroupMembership`; `Enable-ADAccount`,
`Disable-ADAccount`, `Unlock-ADAccount`, `Set-ADAccountPassword`,
`Set-ADAccountExpiration`, `Clear-ADAccountExpiration` and
`Set-ADAccountControl`; `New-`, `Set-` and `Remove-ADFineGrainedPasswordPolicy`,
`Add-` and `Remove-ADFineGrainedPasswordPolicySubject` and
`Set-ADDefaultDomainPasswordPolicy`; `New-`, `Set-` and `Remove-ADServiceAccount`,
`Add-` and `Remove-ADComputerServiceAccount`; `Set-ADDomain`, `Set-ADForest`,
`Set-ADDomainMode` and `Set-ADForestMode`; `Add-` and
`Remove-ADDomainControllerPasswordReplicationPolicy`; `New-`, `Set-` and
`Remove-` for `ADReplicationSite`, `ADReplicationSubnet`,
`ADReplicationSiteLink` and `ADReplicationSiteLinkBridge`,
`Set-ADReplicationConnection`, `Move-ADDirectoryServer` and
`Move-ADDirectoryServerOperationMasterRole`; `New-`, `Set-` and `Remove-` for
`ADClaimType`, `ADResourceProperty`, `ADResourcePropertyList`,
`ADClaimTransformPolicy`, `ADCentralAccessRule`, `ADCentralAccessPolicy`,
`ADAuthenticationPolicy` and `ADAuthenticationPolicySilo`, `Add-` and
`Remove-ADResourcePropertyListMember`, `Add-` and
`Remove-ADCentralAccessPolicyMember`, `Set-` and
`Clear-ADClaimTransformLink`, `Grant-` and
`Revoke-ADAuthenticationPolicySiloAccess`,
`Set-ADAccountAuthenticationPolicySilo`; `Enable-` and
`Disable-ADOptionalFeature` and `Restore-ADObject`. Sites and subnets are checked as
`samba-tool sites` checks them; claim types, authentication policies and
silos as `samba-tool domain claim`, `samba-tool domain auth` and `samba-tool
user auth silo` check them. `Move-ADDirectoryServerOperationMasterRole`
seizes roles with `-Force`, as `samba-tool fsmo seize --force` does, but
cannot transfer one: samba-adws cannot send the rootDSE operation the
protocol requires, so a transfer raises `ADNotSupportedException`, and
`samba-tool fsmo transfer` does it meanwhile. The Recycle Bin cmdlets of W6,
and `Get-ADObject -IncludeDeletedObjects`, need a samba-adws release after
1.0.7 and, for the Recycle Bin itself, the HardenSamba Samba build with
`harden:recycle bin = yes`; they have not been run against a controller yet,
and no live test covers them. `tests/test_live_write.ps1` passed 186
of 186 checks against the same controller, all inside an organizational unit
it creates and removes, on a password policy of its own, on sites, links, a
bridge, a server object and subnets of its own, and on claim types, resource
properties, a list, central access rules and policies, transformation
policies, authentication policies and a silo of its own, the silo granted to
and assigned only to a user and a computer of its organizational unit.
`tests/test_live.ps1` checks the domain, forest, functional level, password
replication policy, operations master role and domain controller writes, and
the links of transformation policies to trusts, with `-WhatIf` and with their
refusals only: the lab's domain must not change, and it has no read-only
controller and no trust.

**All 151 cmdlets of the Windows module are exported, with its parameters.**
`tests/test_cmdlet_surface.ps1` compares each one with the inventory taken from
Microsoft Learn: parameter sets, names, types, mandatory flags, positions,
pipeline bindings and aliases. Of the 17 that are not implemented:

- 6 can be backed by a Samba controller. They are not implemented yet and
  stop with `System.NotImplementedException`, naming themselves:
  `Sync-ADObject` and five replication reads.
- 11 cannot be backed by a Samba controller. They stop with
  `SambaAD.Management.ADNotSupportedException`, saying why. `OUT_OF_REACH` in
  `csharp/codegen/generate.py` lists them: domain controller cloning, the
  service account cmdlets that act on the local Windows computer's LSA, the
  delegated managed service account migration cmdlets, and
  `Show-ADAuthenticationPolicyExpression`, which opens a Windows dialog box.

The rest is planned in waves, in this order:

| Wave | Scope |
|---|---|
| W1 | The remaining core reads (done) |
| W2 | Core writes (done) |
| W3 | Policies, service accounts and the domain (done) |
| W4 | Topology (done) |
| W5 | Claim types, resource properties, central access policies and rules, authentication policies and silos (done) |
| W6 | The Recycle Bin and deleted objects (done; needs samba-adws after 1.0.7, and the HardenSamba Samba build to enable the Recycle Bin) |
| W7 | Replication state, which needs data from Samba and the server |

Samba AD 4.22 has the schema for authentication policies and silos, claim
types, resource properties and central access policy objects, and W5
implements them; only `Show-ADAuthenticationPolicyExpression`, a Windows
dialog box, is out of reach.

What is in this repository today:

| Present | Absent |
|---|---|
| The `SambaAD` binary module, with the 151 cmdlets of the Windows module and their parameters | 6 cmdlets, implemented by the waves above |
| 38 read cmdlets: the typed `Get-AD*` reads with the `Identity`, `Filter` and `LDAPFilter` parameter sets, the domain, forest and domain controllers, group membership, `Search-ADAccount`, the password replication policy, the sites, subnets, site links, bridges and connections, and the claim types, resource properties, central access rules and policies, transformation policies, authentication policies and silos; 96 write cmdlets: creation, change, removal, rename and move of the core objects, group membership, passwords and account control, password policies, managed service accounts, the domain, the forest, functional levels, the password replication policy, the sites, subnets, site links, bridges and connections, a server moved between sites, the claims, central access and authentication policy objects with silo access and assignment, optional features such as the Recycle Bin, and the restore of deleted objects | Format data (`Format.ps1xml`): PowerShell's default rule picks each view, a list for an object of more than four properties |
| `-Filter` translated to LDAP on the client | The `AD:` drive |
| Offline PowerShell tests, an installer test, package tests, a read-only live acceptance test and a live write test | Any read or write of a directory from Windows: CI only builds the module there and runs the cmdlet surface, help and installer tests |
| Debian packaging under `debian/`, built by `tools/build_deb.sh`; `Install-SambaAD.ps1` for a standalone module; releases since 0.3.0, published in a signed APT archive and on the PowerShell Gallery; this version is 0.6.0 | The package in the ecosystem's archive, `hardensamba-apt` |
| A CI workflow: the module on `debian:stable`, the package in fresh `debian:stable` containers, and a Windows job | Any contract or coding standard check in CI |
| `MODULE.yaml`, declaring the surface, the dependency on `samba-adws` and the paths written | A configuration file, or code that reads one |

[`docs/architecture.md`](docs/architecture.md) records how the module talks to
the server, and [`docs/cmdlets.md`](docs/cmdlets.md) what each cmdlet accepts
and returns. Work is tracked in the
[issue tracker](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell/issues).

## What it does

`Get-ADRootDSE` returns every attribute the controller's RootDSE publishes.
`Get-ADObject`, `Get-ADUser`, `Get-ADComputer`, `Get-ADGroup` and
`Get-ADOrganizationalUnit`, `Get-ADServiceAccount`,
`Get-ADFineGrainedPasswordPolicy` and `Get-ADOptionalFeature` take the
`Identity`, `Filter` and `LDAPFilter` parameter sets of the Windows module,
with `-Properties`, `-SearchBase`, `-SearchScope`, `-ResultPageSize`,
`-ResultSetSize` and, where Windows has it, `-Partition`. The domain, forest,
domain controller, trust, membership and account-search cmdlets are described
in [`docs/cmdlets.md`](docs/cmdlets.md#what-is-implemented).

- **Identity.** A distinguished name is read with a base search. A GUID, a SID,
  or an account name is found by a search of the partition, because the ADWS
  server finds objects by distinguished name only. A computer is found with or
  without the trailing `$` of its account name. An identity that matches nothing
  is a terminating error with the Windows wording: `Cannot find an object with
  identity: 'x' under: 'DC=...'.`
- **Filter.** `-Filter` is translated into an LDAP filter on the client:
  `-eq`, `-ne`, `-lt`, `-le`, `-gt`, `-ge`, `-like`, `-notlike`, `-approx`,
  `-band`, `-bor` and `-recursivematch`; `-and`, `-or`, `-not` and parentheses;
  `$null`, `$true` and `$false`; `$variable` and `$variable.Property` from the
  caller's scope; Windows property names mapped to attributes; `Enabled`,
  `PasswordNeverExpires` and the other account flags, and `GroupScope` and
  `GroupCategory`, as bit tests; and `*` for every object.
- **Properties.** `-Properties` takes Windows property names, LDAP attribute
  names, or `*`. Each type returns the default property set the Windows module
  returns.
- **Objects.** Results are instances of `SambaAD.Management.ADUser`,
  `ADComputer` and the other types of the hierarchy in
  `about_ActiveDirectory_ObjectModel`. Their type names also list
  `Microsoft.ActiveDirectory.Management.<Type>`, so a script or a format that
  checks the type by name works. They carry `PropertyNames`, `PropertyCount`,
  `AddedProperties` and the other members of the Windows types, and their text
  form is the distinguished name. SIDs are
  `SambaAD.Management.SecurityIdentifier`, with `Value`, `AccountDomainSid`,
  `BinaryLength` and `GetBinaryForm`, because .NET's own type exists only on
  Windows. Times are local `DateTime` values. Extended properties such as
  `PasswordLastSet` are computed from the FILETIME attributes.
- **Errors.** Failures raise the exceptions of the Windows module, in the
  `SambaAD.Management` namespace: `ADException`, `ADIdentityNotFoundException`,
  `ADMultipleMatchingIdentitiesException`, `ADServerDownException`,
  `ADAccessDeniedException` and `ADNotSupportedException`. The
  `FullyQualifiedErrorId` has the Windows shape,
  `ActiveDirectoryCmdlet:<exception full name>,<cmdlet class>`. The exception
  and the wording follow the Windows module only for the cases
  `tests/test_live.ps1` covers; no failure has been compared with a run of the
  Windows module.

`Get-ADObject -IncludeDeletedObjects` sends the Show Deleted and Show
Deactivated Links controls, as the Windows cmdlet does, and returns deleted
objects with their `Deleted` property; samba-adws applies them from its
release after 1.0.7. `Restore-ADObject` restores what it returns.

What the module will **not** do is reimplement Kerberos or the ADWS server.
Kerberos comes from the system libraries through .NET, and the server is
samba-adws.

## Why it exists

There is no open source equivalent. This is not a claim that the existing tools
are bad; it is a claim about what they are for.

`samba-tool` is Samba's own administration command and it is capable, but its
model is Samba's, not Active Directory's. Commands are subcommand trees, output
is text meant for a human, and composing several operations means parsing that
text. `ldbsearch` and the LDAP command line tools go the other way: full
control, at the cost of writing raw filters and distinguished names by hand for
routine work.

So what administrators do today is one of three things. They keep a Windows
machine, joined to the domain, purely as an administration console, which means
maintaining a Windows licence and a Windows host in order to administer a Linux
server. They rewrite their existing `ActiveDirectory` module scripts against
`samba-tool` or python-ldap, which is a rewrite per script with no reuse. Or
they administer the domain by hand and accept that the work is not repeatable.

None of that is satisfactory for an organisation whose reason for running Samba
in the first place was to stop depending on Windows. The cmdlet surface is a de
facto standard that a large population already knows. Reimplementing it on
Linux, over a protocol implementation that is already working, removes the last
routine reason to keep a Windows box in the room.

## Requirements

Taken from `MODULE.yaml`, which is the authoritative declaration, and
`debian/control`.

| Requirement | Value | Why |
|---|---|---|
| Operating system | Debian, plain | The module must install and run without the HardenSamba image; only Debian 13 has been tried |
| PowerShell | 7.4 or later, package `powershell` | The minimum the manifest declares; only PowerShell 7.7 on Linux has run the module against a directory, and the `windows` CI job runs the cmdlet surface, help and installer tests in the PowerShell of `windows-latest` |
| Kerberos | `libgssapi-krb5-2`; `krb5-user` recommended, for `kinit` | Kerberos from .NET on Linux, and a ticket to authenticate with |
| Samba AD domain | Required | The module administers a directory; it has nothing to do without one |
| Module dependencies | `samba-adws`, on the domain controller | The cmdlets speak ADWS on TCP 9389, which samba-adws serves; the machine running the cmdlets needs nothing of it |
| Build | The .NET 8 SDK, package `dotnet-sdk-8.0`, and nuget.org on the first build | Building only; nothing of the SDK is installed with the module |

The module compiles against the reference assemblies of PowerShell 7.4 and of
WCF 6.2 and ships neither: the `pwsh` that loads it provides them.

**Installs on:** domain controller or workstation. It is a client-side tool, so
a workstation is the usual place. Installing it on the controller is supported,
for administering the machine you are logged into.

`powershell` and `dotnet-sdk-8.0` are not in Debian stable. The package depends
on `powershell` all the same, and the documented source of both is Microsoft's
APT repository; [`docs/packaging.md`](docs/packaging.md) gives the commands and
the reasoning. Whether that satisfies contract rule 7.2 is open in
[modulekit issue #6](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication/issues/6).

## Installation

[`docs/packaging.md`](docs/packaging.md) covers every way in full, and compares
them. Use one per system: the package, the standalone module or the gallery's.

### The package

Since release 0.3.0 the package is published in a signed APT archive, for
Debian 12 (bookworm) and 13 (trixie). With PowerShell's repository added as
[`docs/packaging.md`](docs/packaging.md) describes, add the archive once, then
install:

```bash
curl -fsSL https://hardensamba.github.io/Harden-Box-For-Samba-AD-Powershell/hardensamba-samba-powershell.gpg \
  | sudo install -m 0644 /dev/stdin /usr/share/keyrings/hardensamba-samba-powershell.gpg
echo "deb [signed-by=/usr/share/keyrings/hardensamba-samba-powershell.gpg] https://hardensamba.github.io/Harden-Box-For-Samba-AD-Powershell $(. /etc/os-release; echo "$VERSION_CODENAME") main" \
  | sudo tee /etc/apt/sources.list.d/samba-powershell.list
sudo apt update
sudo apt install samba-powershell
```

The archive is signed by the key `7BC6EBCAB158C158AFCE97D2EB2B7A8C386D7A61`.

The package, `samba-powershell` 0.6.0-1, is `Architecture: all`. It depends on
`powershell (>= 7.4)` and `libgssapi-krb5-2`, and recommends `krb5-user`. It
installs `SambaAD.dll`, `SambaAD.psd1`, the help in `en-US/SambaAD.dll-Help.xml`
and `NOTICE` under `/usr/share/samba-powershell/Modules/SambaAD`, and its
`postinst` links `/usr/local/share/powershell/Modules/SambaAD` to that folder,
so a new `pwsh` finds the cmdlets, with `Import-Module SambaAD` or without it.
That link is a deliberate exception to Debian Policy 9.1.2, recorded in
[`docs/packaging.md`](docs/packaging.md). `postrm` removes it, and `sudo apt
purge samba-powershell` removes everything the package installed.
[`docs/packaging.md`](docs/packaging.md#first-use) covers first use.

### The PowerShell Gallery

Since release 0.3.0 the module is on the
[PowerShell Gallery](https://www.powershellgallery.com/packages/SambaAD):

```powershell
Install-Module SambaAD
Import-Module SambaAD
```

A gallery cannot install a Debian package, so `libgssapi-krb5-2` and
`krb5-user` must be installed first. `tools/build_gallery_module.sh` stages the
folder the gallery ships: `SambaAD.psd1`, `SambaAD.dll`, the help in
`en-US/SambaAD.dll-Help.xml`, `LICENSE` and `NOTICE`.

### The standalone module, on Linux or Windows

`Install-SambaAD.ps1` installs the module as one standalone folder, `SambaAD`,
holding `SambaAD.psd1`, `SambaAD.dll`, the help in `en-US/SambaAD.dll-Help.xml`,
`LICENSE` and `NOTICE`. It runs under PowerShell 7.4 or later, and contacts no
server: no domain controller, ADWS service or Kerberos ticket is needed to
install. It installs the module `tools/build_module.sh` left in
`build/module/SambaAD`, so build it first, or a staged folder given with
`-Source`:

```powershell
sh tools/build_module.sh                       # once, in the checkout
sudo pwsh ./Install-SambaAD.ps1                # every user; on Windows, an elevated pwsh
pwsh ./Install-SambaAD.ps1 -Scope CurrentUser  # the calling user only
pwsh ./Install-SambaAD.ps1 -Destination ./dist # stage dist/SambaAD to deploy by hand
sudo pwsh ./Install-SambaAD.ps1 -Source ./dist/SambaAD
sudo pwsh ./Install-SambaAD.ps1 -Uninstall
```

The staged `dist/SambaAD` folder is the whole module. With the script copied
beside it, it is all another machine needs, and that machine needs no .NET SDK.
The installer assembles the module beside its final place, imports it in a
fresh `pwsh`, and only then gives it the module's name, so a module that fails
to install or does not import never replaces one that does. It refuses to
replace what is not its own, such as the package's link or a module that
`Install-Module` installed.

On Windows, only the build and tests that contact no directory have run. The
`windows` CI job builds the module on `windows-latest` and runs the cmdlet
surface, help and installer tests there, and it passes. Reading or writing a
directory from Windows has not been tried. The files are not signed, so the
execution policy must let local scripts run, and a downloaded copy must be
unblocked first.
[`docs/packaging.md`](docs/packaging.md#the-standalone-module) has the details.

### Building

```bash
sh tools/build_module.sh    # leaves build/module/SambaAD: SambaAD.psd1, SambaAD.dll, en-US/, LICENSE, NOTICE
sh tools/build_deb.sh       # leaves dist/samba-powershell_<version>_all.deb
```

`tools/build_module.sh` needs the .NET 8 SDK, and nuget.org the first time, for
the reference packages it compiles against. `tools/build_deb.sh` builds the
package from a checkout, without root and without leaving anything else in it;
the build runs `tests/test_cmdlet_surface.ps1`, `tests/test_filter.ps1`,
`tests/test_sddl.ps1`, `tests/test_requests.ps1` and `tests/test_help.ps1` when
`pwsh` is installed, unless
`DEB_BUILD_OPTIONS=nocheck` is set. `sudo apt install
./dist/samba-powershell_*_all.deb` installs the result.

## Usage

With a Kerberos ticket for the calling user, obtained before starting `pwsh`:

```bash
kinit administrator@EXAMPLE.COM
pwsh
```

```powershell
Get-ADRootDSE -Server dc1.example.com
Get-ADUser jdoe -Server dc1.example.com
Get-ADUser 'CN=Jane Doe,OU=Staff,DC=example,DC=com' -Properties mail, memberOf -Server dc1.example.com
Get-ADComputer PC01 -Server dc1.example.com
Get-ADGroup 'Domain Admins' -Properties member -Server dc1.example.com
Get-ADOrganizationalUnit -Filter * -Server dc1.example.com
```

To name the controller once for the session:

```powershell
$PSDefaultParameterValues['*-AD*:Server'] = 'dc1.example.com'

Get-ADUser -Filter 'Enabled -eq $true' -Properties PasswordLastSet
Get-ADUser -Filter "SamAccountName -like 'j*'" -SearchBase 'OU=Staff,DC=example,DC=com'
Get-ADUser -LDAPFilter '(mail=*@example.com)' -ResultPageSize 100
Get-ADGroup -Filter 'GroupScope -eq "Universal"'
Get-ADGroup 'S-1-5-32-544'
Get-ADObject -Filter * -SearchBase 'DC=example,DC=com' -SearchScope OneLevel
Get-ADObject 'OU=Staff,DC=example,DC=com' -Properties *
Get-ADUser jdoe | Get-ADObject -Properties whenChanged
```

Every other cmdlet is exported with its parameters and stops with an error
naming itself, so a script that reaches one fails clearly instead of doing
nothing.

### Help

Every cmdlet has its help, adapted from Microsoft's documentation of the
Windows module, with examples that name a controller with `-Server` and use
only what SambaAD and Samba do:

```powershell
Get-Help Set-ADGroup -Examples
Get-Help New-ADUser -Full
Get-Help Get-ADUser -Parameter Server
```

Notes that begin with `SambaAD:` say where the module behaves differently from
the Windows one; [`docs/cmdlets.md`](docs/cmdlets.md) gives the details. The
help is in English, in `en-US`, which PowerShell shows in every culture.

### -Server is required

Every cmdlet takes `-Server`, and the module never looks for a controller by
itself. A stock Samba controller does not advertise ADWS through the domain
controller locator the Windows cmdlets rely on; the owner has a patch to Samba
for that, which stock Samba does not include. The cmdlet takes the controller
from, in order:

1. `-Server` on the command;
2. `$PSDefaultParameterValues['*-AD*:Server']`;
3. the environment variable `SAMBA_AD_SERVER`.

With none of them it stops with the terminating error
`ActiveDirectoryCmdlet:SambaAD.ServerRequired` and contacts nothing.

Where the Windows cmdlet has no `-Server`, this module adds it, a documented
deviation from the Windows surface. `Sync-ADObject` keeps `-Server` as the alias
of `-Destination` that it already is on Windows. Where the Windows cmdlet has
`-Server` in some parameter sets only, as `Get-ADDomainController`, which lacks
it with `-Discover`, this module adds it to the others.

As on Windows, `-Server host:port` selects the directory instance, not the ADWS
port: 389, the default, is the domain, and 3268 the global catalog; the live
test exercises only the default. The ADWS
port is 9389; the environment variable `SAMBAAD_ADWS_PORT` names another one.
Give the controller's DNS host name: the service principal asked for is `host/`
followed by that name, and an address or an alias usually has no such
principal.

### Authentication and access

The cmdlets authenticate with Negotiate, which uses the caller's Kerberos ticket
here. `-AuthType Basic` stops with `ADNotSupportedException`, because the
server offers Negotiate and Kerberos only. `-Credential` is handed to WCF as a
Windows credential; it has not been tested.

What a cmdlet may read or write is decided by the server, not by the module.
Against the samba-adws release tried, 1.0.2:

- requests run as the caller: Samba checks every write against the caller's
  token, but reads are not filtered by attribute access controls, so a ticket
  can read attributes the directory would refuse that user over LDAP
  ([samba-adws#17](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS/issues/17));
- the search scope must be spelled `Base`, `OneLevel` or `Subtree`;
- controls such as show-deleted, permissive modify and the security descriptor
  flags are ignored; a delete honours only the tree-delete control (the
  samba-adws changes after 1.0.7 apply show-deleted, show-recycled and show
  deactivated links to a Get and a Pull, and forward them on a Delete);
- changing a password with the current one (`Set-ADAccountPassword
  -OldPassword`) fails on the server, which cannot give Samba the client's
  address; `-Reset` works;
- faults carry no error code; the module reads the LDAP result code, and the
  Windows error code Samba puts in front of its text, from the fault's text;
- some values are changed on their way back, by the server's binary encoding
  and by the syntax it gives each attribute: text such as `TRUE`, `01234` or
  `1.50` comes back as `true`, `1234` or `1.5`, a text such as `INFOS` makes
  the read fail, and a Boolean attribute such as `isCriticalSystemObject`
  comes back as text; seen against 1.0.5, and the same for a Windows client
  ([Server facts](docs/architecture.md#server-facts-that-constrain-the-module));
- a session that has had no request for 10 seconds is ended, with the searches
  it holds, so a search whose next page is asked for later than that, behind a
  slow pipeline or `-Properties *` beyond one page, stops with `Invalid or
  expired enumeration context`. samba-adws 1.0.4 waits 5 minutes, and 1.0.5
  makes it the setting `ADWS_IDLE_TIMEOUT`, which this module needs at 10
  seconds or more. The module reconnects by itself for the next request
  ([Session pooling](docs/architecture.md#session-pooling)).

No write surface is considered safe or complete until it has a live allow and
deny proof.

## Configuration

`/etc/hardensamba/samba-powershell/` is declared as the module's
`writes.config_dir` in `MODULE.yaml`. Per the ecosystem contract, the module
owns that directory and writes no configuration outside it (contract 3.3); every
other path it writes is declared under `writes.paths` (contract 2.3).

**Nothing reads a configuration file today**, and the package installs nothing
in that directory. The controller is named by `-Server`,
`$PSDefaultParameterValues` or `SAMBA_AD_SERVER`, and the ADWS port by
`SAMBAAD_ADWS_PORT`.

The default property set is deliberately not a configuration key. It is the
decided contract of `docs/cmdlets.md`: the defaults administrators know from
Windows, with `-Properties` adding to the set rather than replacing it. A knob
that changes it per machine would make the same script return different columns
on different controllers.

When configuration becomes real, the file will be marked as a Debian conffile so
administrator edits survive package upgrades, and every key will be documented
in `docs/` with its default.

## How it fits the ecosystem

HardenSamba is a set of independent modules rather than a monolith. Each one
installs on a plain Debian system, and each one declares what it needs and what
it touches in its `MODULE.yaml`.

**This module depends on `samba-adws`.** The cmdlets speak Active Directory Web
Services, as the Windows `ActiveDirectory` module does, and samba-adws serves
them on the domain controller. `MODULE.yaml` declares that dependency. It is a
dependency of the controller, not of the machine running the cmdlets, so the
Debian package does not depend on samba-adws and installs nothing of it. A
controller without samba-adws answers none of the cmdlets.

**Nothing currently declares a dependency on this module.** It sits at the edge
of the ecosystem, facing the operator.

**Deliberately out of scope**, because a sibling module owns it:

| Concern | Owner |
|---|---|
| Serving Active Directory Web Services, to these cmdlets and to Windows clients | `samba-adws` |
| Provisioning the domain controller, and `smb.conf` | `samba-dc-role` |
| Replication and database health checks | `samba-domain-health` |
| Group Policy authoring, and applying policy on Linux | `samba-gpo-engine`, `gpo-agent-linux` |
| Certificate services and enrolment | `samba-adcs` |
| A graphical administration console | `hardensamba-webui` |
| Joining a Debian machine to the domain | `linux-domain-join` |
| Migration from a Microsoft forest | `ad-migration-toolkit` |
| Backup and restore of the domain | `samba-domain-backup` |
| Cross-module interoperability testing | `interop-test-suite` |
| The ecosystem's APT repository, the package's future home | `hardensamba-apt` |

Some cmdlets need behaviour the server does not have yet: replication state,
W7, needs data from Samba and the server. The Recycle Bin, W6, needs a
samba-adws release after 1.0.7, and a Samba that enables and restores as
Windows does: the HardenSamba build with `harden:recycle bin = yes`.

This module must never depend on `hardensamba`, the image itself. That direction
is forbidden by the contract: the image depends on modules, not the reverse. If
this module ever stops working on plain Debian, it is broken.

## Development

```bash
git clone https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell.git
cd Harden-Box-For-Samba-AD-Powershell
```

Install PowerShell and the .NET 8 SDK from Microsoft's repository as
[`docs/packaging.md`](docs/packaging.md) describes, then:

```bash
sh tools/build_module.sh                               # warnings are errors
pwsh -NoProfile -File tests/test_cmdlet_surface.ps1    # the 151 cmdlets and their parameters
pwsh -NoProfile -File tests/test_filter.ps1            # -Filter translation
pwsh -NoProfile -File tests/test_sddl.ps1              # SDDL conversion, claim documents
pwsh -NoProfile -File tests/test_requests.ps1          # Recycle Bin request bodies
pwsh -NoProfile -File tests/test_install.ps1           # Install-SambaAD.ps1, unprivileged
```

None of these contacts a server or needs privileges.
[`tests/README.md`](tests/README.md) describes every test, including the ones
that need root on a disposable system and the live test.

### Generated code

`csharp/codegen/cmdlets.json` is the inventory of the 151 cmdlets of the Windows
module, with their parameter metadata as Microsoft Learn publishes it.
`csharp/codegen/generate.py` reads it and writes `csharp/SambaAD/Generated/`:
the cmdlet classes, the object types and the enumerations. Implementing a
cmdlet means adding it to `IMPLEMENTED` in `generate.py`, with the hand-written
base class that carries its logic, and running the generator again:

```bash
python3 csharp/codegen/generate.py
```

The generator needs `python3` and nothing else; it runs at build time only, and
nothing in Python runs when a cmdlet does. Never edit
`csharp/SambaAD/Generated/` by hand. CI runs the generator and fails
when its output differs from what is committed.

The generator also runs `csharp/codegen/helpgen.py`, which writes the help,
`csharp/module/en-US/SambaAD.dll-Help.xml`, from the pages in
`csharp/help/en-US/` and the parameters in the inventory. Change the help in a
page, never in the generated file; `tests/test_help.ps1` checks every cmdlet's
help and the parameters of every example
([`docs/architecture.md`](docs/architecture.md#help)).

### The live test

`tests/test_live.ps1` runs 186 read-only checks against a real controller that
runs samba-adws, with a Kerberos ticket obtained beforehand:

```bash
kinit administrator@EXAMPLE.COM
pwsh -NoProfile -File tests/test_live.ps1 -Server dc1.example.com \
  -SamAccountName Administrator -ComputerName DC1
```

It writes nothing to the directory: the domain, forest, functional level,
site, operations master role and domain controller writes are tried with
`-WhatIf` and with refusals only.
`tests/test_live_write.ps1` runs 186 checks of the write cmdlets; every object it
writes is under `OU=SambaAD-Test`, which it creates at the top of the domain,
refuses to reuse, and removes at the end, except a password policy named
`SambaAD-Test-PSO`, which can only live in the domain's Password Settings
Container, the topology objects of the configuration partition: sites,
links, a bridge and a server object named `SambaAD-Test-*`, and subnets in the
documentation ranges of RFC 5737, and the claims, central access and
authentication policy objects of the Services container named or displayed as
`SambaAD-Test-*`. Only the test's own accounts are granted access to or
assigned a silo, and they are revoked and unassigned before anything is
removed. They are removed the same way:

```bash
pwsh -NoProfile -File tests/test_live_write.ps1 -Server dc1.example.com
```

No CI job runs either, because none provisions a controller with samba-adws.

### Contract checks

`modulekit validate .` checks the manifest, the declared write surface and the
provenance rule, and must pass before a commit where modulekit is available:

```bash
modulekit validate .
```

If `modulekit` is not installed, run it from a checkout:

```bash
# The contract and modulekit remain at commit 38518f4 of
# Harden-Box-For-Samba-AD-Sysvol-Replication, formerly hardensamba-modulekit,
# whose main branch now holds another module.
git clone https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication /tmp/mk
git -C /tmp/mk checkout --quiet 38518f4332f589700ff21bf0a2b7d97b769e7557
PYTHONPATH=/tmp/mk/src python3 -m modulekit.cli validate .
```

`python3-yaml` and `python3-jsonschema` are needed by `modulekit`, and are not
otherwise dependencies of this module.

### CI

CI runs on `debian:stable`, never on a HardenSamba image. A test that only
passes with extra software installed is a defect in the test.

`.github/workflows/ci.yml` holds three jobs, each failing when any step fails:

- `module`, in a `debian:stable` container, installs the .NET SDK and
  PowerShell from Microsoft's repository, checks that the generated code is
  current, builds the module, and runs `tests/test_cmdlet_surface.ps1`,
  `tests/test_filter.ps1`, `tests/test_sddl.ps1`, `tests/test_requests.ps1`,
  `tests/test_help.ps1` and `tests/test_install.ps1`.
- `windows`, on `windows-latest`, builds the module and runs
  `tests/test_cmdlet_surface.ps1`, `tests/test_help.ps1` and
  `tests/test_install.ps1`. It passes, and it reads and writes no directory.
- `package` builds the `.deb` and runs lintian in one `debian:stable`
  container, then installs, exercises and removes the package, the standalone
  module and the gallery layout in a fresh one, and installs from a throwaway
  signed archive through apt alone in another, as
  [`docs/packaging.md`](docs/packaging.md#what-ci-checks) describes.

What no job does is check the contract. `modulekit validate .` is not run in
CI. The manifest and the write surface are verified locally only, by `modulekit`
on a developer machine and by the `check-standard` skill in `.claude/skills/`.
The validator is public now, at commit 38518f4 of
Harden-Box-For-Samba-AD-Sysvol-Replication, so a CI job could check it out.

No check gates a merge: the default branch has no protection, so a green tick
is not a condition of merging here.

What has been verified, outside CI: the live tests passed 186 of 186 and 186 of
186 against the lab controller; in a Debian 13 container the package builds, passes lintian and
its tests, and installs, works and removes for root and for `nobody`; and the
installer tests pass. On Windows, only the `windows` CI job has run: no
directory has been read or written from Windows.

### Layout

| Path | Contents |
|---|---|
| `MODULE.yaml` | The manifest. Authoritative for dependencies and the write surface |
| `CLAUDE.md` | Project instructions, restating the parts of the contract that bind here |
| `csharp/SambaAD/Transport/` | The ADWS client over WCF net.tcp: session, endpoints, faults, `-Server` parsing |
| `csharp/SambaAD/Data/` | Object types, default property sets, value conversion, the portable SID, exceptions |
| `csharp/SambaAD/Query/` | Translation of `-Filter` into LDAP |
| `csharp/SambaAD/Cmdlets/` | Hand-written cmdlet logic: the shared base and its reading, writing and topology helpers, the `Get-AD*` reads, `Get-ADRootDSE`, the domain, forest, controller and membership cmdlets, the writes, the password policies, service accounts and password replication policy |
| `csharp/SambaAD/Generated/` | Cmdlet classes, types and enumerations written by `generate.py`; never edited by hand |
| `csharp/codegen/` | `cmdlets.json`, the inventory of the Windows module, `generate.py`, and `helpgen.py` with its parts in `helpdoc/` |
| `csharp/module/SambaAD.psd1` | The module manifest, written by `generate.py` from `SambaAD.psd1.in` |
| `csharp/help/en-US/` | The help pages, one per cmdlet, adapted from Microsoft's documentation |
| `csharp/module/en-US/` | The help `Get-Help` reads, written by `helpgen.py` from those pages |
| `NOTICE` | The attribution and licences of the Microsoft documentation the help adapts |
| `Install-SambaAD.ps1` | Installation of the standalone module on Linux or Windows, and its removal |
| `tools/` | Building the module, the package and the gallery folder; publishing the archive |
| `tests/` | Offline, installer, package, gallery and live tests |
| `docs/` | English architecture, behaviour and packaging documentation |
| `debian/` | Packaging. The reference installation method |
| `.github/workflows/` | CI and the release workflow |
| `.claude/` | Agents and a skill for assisted development |

### Claude agents

Three agents in `.claude/agents/`, each read-only and each with one job:

- **`code-style-auditor`** checks changed code against the HardenSamba coding
  standard and reports violations with `file:line` and a fix. It never edits.
- **`doc-sync-auditor`** decides which changes in a diff are observable from
  outside the code, and whether the matching documentation moved with them. A
  new parameter means `README.md` and `docs/`. A new written path means
  `MODULE.yaml` as well, or `modulekit validate` fails. Refactoring that changes
  nothing observable is explicitly not its business.
- **`test-runner`** runs the test ladder in order and stops at the first
  failure, because a failure low down makes everything above it meaningless. It
  leads its report with regressions, reports skips with their reason, and never
  reports green on a run that was incomplete.

There is also a `check-standard` skill in `.claude/skills/`, the short path to
the `modulekit` checks. The coding-standard checks of `code-style-auditor` and
of the skill apply to the Python build tools that remain, `csharp/codegen`;
the C# code is held by the build, with warnings as errors, and by the tests.

## Contributing

The aim is parity with Microsoft's `ActiveDirectory` module: the same cmdlets,
parameters, objects and errors, over ADWS. A cmdlet is done when it behaves as
the Windows one does against a Samba controller, not when it returns something
plausible.

- **Generated code comes from `generate.py`.** The cmdlet surface lives in
  `csharp/codegen/cmdlets.json` and is written into
  `csharp/SambaAD/Generated/` by `csharp/codegen/generate.py`. Change the
  inventory or the generator, run it, and commit both.
- **Every cmdlet has `-Server`.** `tests/test_cmdlet_surface.ps1` holds the
  module to it, and to the Windows module's parameters.
- **The build treats warnings as errors.** `tools/build_module.sh` must build
  clean, and the offline tests must pass.
- **Nothing is shipped but the module.** The module compiles against
  PowerShell and WCF and ships neither; a new runtime dependency is not added.
- **A comment above every class and every member that is not self-evident**,
  as the existing code has, saying what it is for, not how it works. The names
  and the types carry the detail.
- **No invented Active Directory attributes, classes or object identifiers.**
  A Windows controller refuses to replicate with a divergent schema.

**Everything is in English**: code, identifiers, comments, documentation, commit
messages and issues. The one exception is a verbatim error message from a
client, which keeps its original language.

A behaviour change updates the documentation in the same change. That is what
`doc-sync-auditor` exists to catch.

Protocol work is grounded in published specifications: Microsoft Open
Specifications, RFCs, W3C recommendations. Contributions must not derive from
disassembled or otherwise obscure sources, and identifiers must not mirror the
internal naming of any proprietary implementation.

<!-- modulekit: allow-provenance-marker -->

The paragraph above states the provenance rule, and stating it trips the
scanner that enforces it. The marker on the line above is the exemption
`modulekit validate` provides for a file that discusses the rule rather than
breaks it. `CLAUDE.md` carries the same marker for the same reason.

## Licence

Proprietary. The terms are the HardenSamba Proprietary Software License,
version 1.0, in [`LICENSE`](LICENSE), which `debian/copyright` carries in full.

This is a greenfield module, not a fork. There is no upstream project, no
inherited licence and no divergence to describe. The closest reference points
are the published cmdlet surface of the Windows `ActiveDirectory` module, the
published Active Directory Web Services specifications (MS-ADDM, MS-WSDS,
MS-WSTIM, MS-ADCAP) and the LDAP specifications, and none of them is a code
ancestor of anything here.

The help is the exception: it is adapted from Microsoft's documentation of the
`ActiveDirectory` module, whose text Microsoft licenses under Creative Commons
Attribution 4.0 International and whose code examples under the MIT License.
That material keeps those licences, which `LICENSE` does not restrict.
[`NOTICE`](NOTICE), shipped with the module, gives the attribution, both
licences and what HardenSamba changed, and `debian/copyright` carries them.
