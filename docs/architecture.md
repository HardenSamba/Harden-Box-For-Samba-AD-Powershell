# Architecture

## Constraints

This module runs on a plain Debian domain controller or workstation. It is a
compiled PowerShell module, `SambaAD.dll`, written in C# for .NET 8 and loaded
by PowerShell 7.4 or later. It reaches the directory only through the Active
Directory Web Services (ADWS) of a domain controller, TCP 9389, which the
owner's [samba-adws](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS)
service serves on a Samba controller. `MODULE.yaml` declares that service as a
`depends` of the controller, not of the machine the cmdlets run on. The module
opens no Samba database, loads no Samba library, and reads no file of the
controller.

The machine running the cmdlets needs PowerShell and the system GSSAPI
library, `libgssapi-krb5-2`, through which .NET obtains Kerberos tickets on
Linux. Nothing else: no interpreter, no other package from outside Debian, no
service. `MODULE.yaml` declares C# as the primary language; PowerShell is the
exception for the tests and the installer, Python for the code generator and
the package checks, which run at build time only.

PowerShell itself is not in the official Debian stable archive. It remains a
hard dependency because the module has no useful cmdlet surface without it.
The conflict between that fact and contracts 7.2 and 11.3 is tracked in
[modulekit issue #6](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication/issues/6).
That question stays open, and this repository publishes its own archive meanwhile;
it does not silently weaken the relationship to `Recommends`.

The caller's identity is the Kerberos ticket in their credential cache,
`KRB5CCNAME` or the default one. The module takes no password on the command
line, in a variable or in a file; `-Credential` is the one exception, and it
is untested (see [cmdlets.md](cmdlets.md#-authtype-and--credential)).

## Why a compiled module over the WCF client

PowerShell 7 ships the client half of Windows Communication Foundation,
including `System.ServiceModel.NetTcp`, the `net.tcp` transport that ADWS
speaks. The module uses that client directly:

- **No runtime dependency.** The module compiles against the reference
  packages of PowerShell 7.4 (`System.Management.Automation` 7.4.0) and of WCF
  6.2 (`System.ServiceModel.NetTcp` and `System.ServiceModel.Primitives`
  6.2.0), with `ExcludeAssets="runtime"`, and ships none of them: the `pwsh`
  that loads the module provides them. The module folder is `SambaAD.psd1`,
  `SambaAD.dll` and `LICENSE`. Only PowerShell 7.7 on Linux has run it against
  a directory, whose `System.ServiceModel.NetTcp` is assembly version 10.0. The
  `windows` CI job imports it, for the cmdlet surface, help and installer
  tests, which open no connection, in the PowerShell of the `windows-latest`
  image: 7.6.10 in the image of 29 November 2026. That 7.4 to 7.6 reach a
  directory through it as well follows from the manifest's minimum and has not
  been tried.
- **The same protocol stack as Microsoft's module.** The Windows
  `ActiveDirectory` module talks to ADWS over `net.tcp`, SOAP 1.2 and
  WS-Addressing 1.0, with Windows (Negotiate) stream security. This module
  uses the same stack and builds its messages from the same published
  specifications, so samba-adws serves both with one implementation, and a
  difference in behaviour can be traced to a message rather than to a second
  protocol. Its messages have not been compared with the Windows module's on
  the wire.
- **Typed objects and parameters.** The cmdlets are .NET classes with the
  parameter types of the Windows module (`-Identity` is an `ADUser`, `-SearchScope`
  an `ADSearchScope`), and they return instances of the module's object types.
  PowerShell's parameter binder does the conversions, as it does for the
  Windows module.
- **One session per server.** The assembly stays loaded for the life of the
  `pwsh` process, so the connection one cmdlet opens serves the next ones: a
  script of a hundred reads pays the TCP connection and the Kerberos exchange
  once. See [Session pooling](#session-pooling).

## Layers

| Layer | Path | Role |
|---|---|---|
| Generated cmdlets | `csharp/SambaAD/Generated/` | One class per cmdlet of the Windows module, its parameters, the enumerations and the object types, written by the generator |
| Cmdlet bases | `csharp/SambaAD/Cmdlets/` | What the cmdlets do: `-Server`, the session, the error translation, the `Get-AD*` logic |
| Transport | `csharp/SambaAD/Transport/` | The ADWS session over WCF `net.tcp`, the operations, the faults, the `-Server` value |
| Data | `csharp/SambaAD/Data/` | Entries as ADWS sends them, value decoding, the object types and their properties, the exceptions, the SID type |
| Query | `csharp/SambaAD/Query/` | The `-Filter` translation into LDAP, and LDAP filter escaping |

### Cmdlets

`Generated/Cmdlets.cs` holds one `public sealed partial class
<Verb><Noun>Command` per cmdlet, in the namespace `SambaAD.Commands`. Each
declares the parameters of the Windows cmdlet with the Windows module's
attributes, including its own `-Server`, `-Credential` and `-AuthType`, and
derives from one of the hand-written bases:

- `ADCmdlet`, the root: resolves the controller from `-Server` or its
  fallbacks, opens the session on first use, refuses `-AuthType Basic`, turns
  transport failures and SOAP faults into the module's exceptions, and gives
  every failure the error identifier shape of the Windows module. The 17
  cmdlets not implemented derive from it directly and stop in
  `ProcessRecord`, either with `NotImplementedException` or with
  `ADNotSupportedException`.
- `ADGetCmdlet`, for `Get-ADObject`, `Get-ADUser`, `Get-ADComputer`,
  `Get-ADGroup`, `Get-ADOrganizationalUnit`, `Get-ADServiceAccount`,
  `Get-ADFineGrainedPasswordPolicy` and `Get-ADOptionalFeature`: the Identity,
  Filter and LdapFilter parameter sets, `-Properties`, `-SearchBase`,
  `-SearchScope`, `-ResultPageSize` and `-ResultSetSize`, identity resolution
  and the building of the returned objects. A generated subclass adds only its
  object type, its typed `-Identity`, `-Partition` where the Windows cmdlet
  has it, and the common `-Server`, `-Credential` and `-AuthType`.
- `ADRootDseCmdlet`, for `Get-ADRootDSE`.

The cmdlets in `PARTIAL` in the generator derive from `ADCmdlet` and get every
parameter from the generator, but no `ProcessRecord`: a hand-written part of
the same partial class supplies it. `Cmdlets/TopologyCmdlets.cs` holds the
domain, forest, domain controller, default password policy and trust reads,
`Cmdlets/MembershipCmdlets.cs` the membership reads and `Search-ADAccount`.
The writes are in `Cmdlets/ObjectWriteCmdlets.cs` (the `New-`, `Set-` and
`Remove-` cmdlets, rename and move), `Cmdlets/AccountWriteCmdlets.cs` (the
account cmdlets and passwords) and `Cmdlets/MembershipWriteCmdlets.cs` (group
membership, and the other linked lists written the same way). Wave W3 adds
`Cmdlets/PolicyWriteCmdlets.cs` (fine-grained and default password policies),
`Cmdlets/ServiceAccountWriteCmdlets.cs` (managed service accounts and the
computers that host them), `Cmdlets/DomainWriteCmdlets.cs` (the domain, the
forest and their functional levels) and `Cmdlets/ReplicationPolicyCmdlets.cs`
(the password replication policy of read-only controllers). Wave W4 adds
`Cmdlets/SiteCmdlets.cs` (sites, subnets, site links, bridges and connections,
read and written) and `Cmdlets/ServerMoveCmdlets.cs` (a server moved between
sites, and the operations master roles), over `ADCmdlet.Sites.cs` (the
directory servers that parameters name, and a site's NTDS Site Settings
object, which holds some of its properties: a type's companion object, read
with it when one of those properties is shown). Wave W5 adds
`Cmdlets/ClaimCmdlets.cs` (claim types, resource properties, their value
types and lists, claims transformation policies and their links to trusts),
`Cmdlets/AccessPolicyCmdlets.cs` (central access rules and policies) and
`Cmdlets/AuthenticationPolicyCmdlets.cs` (authentication policies and silos,
silo access and assignment), over `ADCmdlet.Services.cs` (the properties,
filters and Get-, New-, Set- and Remove- flows these objects of the Services
container share). Wave W6 adds `Cmdlets/RecycleBinCmdlets.cs` (optional
features enabled and disabled, deleted objects restored). All of them are
over `ADCmdlet.Writing.cs` (parameters and properties turned into
attribute changes, account bits and descriptor edits applied to the object's
current state, values encoded by syntax). The shared reading code is in `ADCmdlet.Reading.cs` (identity resolution,
paged searches streamed as they arrive, `-Properties` checked against the
schema) and `ADCmdlet.Topology.cs` (cross-references, role owners, the domain,
forest and domain controller objects). `Query/LdapMatcher.cs` evaluates a
translated `-Filter` on the client for objects the module assembles, such as
domain controllers.

The classes are `partial` so that hand-written code can add to one cmdlet
without editing generated code: `GetCmdlets.cs` gives `GetADObjectCommand` the
controls of `-IncludeDeletedObjects`, which every read helper of
`ADCmdlet.Reading.cs` sends when a cmdlet's `ReadControls` names them, and
`RemoveObject` on the `Delete` too. Show Deactivated Links is sent
non-critical, the others critical.

### Transport

`AdwsSession` is one connection to the Web Services of one controller. It
builds a `NetTcpBinding` with `SecurityMode.Transport` and the `Windows` client
credential type, which negotiates Kerberos through GSSAPI with the caller's
ticket for the service principal `host/<server>`. The binding's protection
level is left at its default, `EncryptAndSign`. Messages are SOAP 1.2 with
WS-Addressing 1.0, received up to 256 MiB. The session opens one duplex
session channel per endpoint under
`net.tcp://<server>:9389/ActiveDirectoryWebServices/Windows/`, on first use.

Every request carries the `ad:instance` header, `ldap:<port>`, which selects
the directory instance as the Windows module does: `ldap:389` for the domain,
`ldap:3268` for the global catalog. A `Get` also carries
`ad:objectReferenceProperty`, the object it reads.

The operations used today:

| Operation | Endpoint | Used for |
|---|---|---|
| WS-Transfer `Get`, reference `11111111-1111-1111-1111-111111111111` | `Resource` | `Get-ADRootDSE`, and the default naming context a `Get-AD*` reads when no `-SearchBase` or `-Partition` is given |
| WS-Transfer `Get`, reference a distinguished name, no selection | `Resource` | `-Properties *`: the whole object, one `Get` per object returned; the same controls as the `Pull` form its body when deleted objects are read |
| WS-Enumeration `Enumerate`, `LdapQuery` dialect | `Enumeration` | Every search, identity resolution included |
| WS-Enumeration `Pull`, `MaxElements` the page size | `Enumeration` | Paging through a search; with `-IncludeDeletedObjects`, and in `Restore-ADObject`, each `Pull` carries the Show Deleted and Show Deactivated Links controls in an `ad:controls` element after `MaxElements`, where MS-WSPELD places the controls of an enumeration |
| WS-Enumeration `Release` | `Enumeration` | Ending a search that reached `-ResultSetSize` before its last page |

An `Enumerate` carries an `adlq:LdapQuery` with the LDAP `Filter`, the
`BaseObject` and the `Scope`, spelled `Base`, `OneLevel` or `Subtree`, and an
`ad:Selection` in the `XPath-Level-1` dialect whose `SelectionProperty`
entries are `ad:distinguishedName` and `addata:<attribute>` for each attribute
the cmdlet needs, as MS-WSDS 3.1.4.1 spells them. The namespaces and action
URIs are those of MS-ADDM, MS-WSDS, MS-WSTIM and MS-ADCAP, in `Adws.cs`. The
`TopologyManagement` endpoint carries `ChangeOptionalFeature` only.

The writes, in `DirectoryClient.Writing.cs`:

| Operation | Endpoint | Used for |
|---|---|---|
| WS-Transfer `Create`, an IMDA `AddRequest` | `ResourceFactory` | The `New-AD*` cmdlets: the attributes with their values, `ad:relativeDistinguishedName` (the escaped RDN with its type) and `ad:container-hierarchy-parent` |
| WS-Transfer `Put`, an IMDA `ModifyRequest` | `Resource` | Every change: `Change` elements with `Operation` `add`, `delete` or `replace`; no value clears the attribute |
| WS-Transfer `Put` of `ad:relativeDistinguishedName` and `ad:container-hierarchy-parent` | `Resource` | `Rename-ADObject` and `Move-ADObject`, in a request of its own |
| WS-Transfer `Delete` | `Resource` | The `Remove-AD*` cmdlets, with the tree-delete control in the body for `-Recursive`; `Remove-ADObject -IncludeDeletedObjects` puts the Show Deleted and Show Deactivated Links controls before it |
| WS-Transfer `Put` on a deleted object: `isDeleted` deleted, `ad:relativeDistinguishedName` and `ad:container-hierarchy-parent` replaced, the Show Deleted control in the `ModifyRequest` | `Resource` | `Restore-ADObject`; samba-adws after 1.0.7 turns it into the one modify of an undelete, MS-ADTS 3.1.1.5.3.7.2 |
| MS-ADCAP `SetPassword`, `ChangePassword` | `AccountManagement` | Passwords, with the `ca:Server` header |
| MS-ADCAP `ChangeOptionalFeature` (3.4.4.1): `DistinguishedName`, `Enable`, `FeatureId` | `TopologyManagement` | `Enable-` and `Disable-ADOptionalFeature`, with the `ca:Server` header; the scope is the partitions container or a domain's naming context, the feature its `msDS-OptionalFeatureGUID` |

Both IMDA requests carry the `IdentityManagementOperation` header the
specification requires and spell attribute types `addata:<name>`, the text the
server matches. Values are `xsd:string`, or `xsd:base64Binary` for bytes. The
server lets a second change of the same attribute in one `Put` replace the
first, so `Modify` starts a new `Put` when an attribute comes back. Before
that, the cmdlets check such changes against the values the object holds, so
that the requests do not stop halfway on a value missing or already there,
and write an attribute that is also replaced or cleared once, with its
resulting values. The server
rebuilds a missing half of a new name from the unescaped value of the old one,
so a rename or a move always sends both halves. `ADCmdlet.Writing.cs` turns
parameters and properties into those changes, and `SecurityDescriptor` reads
and rebuilds the descriptors that `ProtectedFromAccidentalDeletion` and
`CannotChangePassword` edit.

`DirectoryClient` asks the directory questions over a session: the RootDSE,
read once per cmdlet invocation and kept for its naming contexts; one object
read whole; and a paged search. The cmdlets built on `ADGetCmdlet`, such as
`Get-ADUser` and `Get-ADObject`, and `Search-ADAccount` write each object of a
search as its page arrives and ask for the next page only once the pipeline has
taken the last object of the current one; the membership and topology cmdlets
read their whole answer before they write. A pipeline that takes its time over
each object, such as `Get-ADUser -Filter * | Set-ADUser ...`, or
`-Properties *`, which reads each object whole before writing it, keeps the
search waiting meanwhile. The enumeration lives in the server's session on the
enumeration endpoint, which samba-adws ends once it has had no request for 5
minutes by default (10 seconds before 1.0.4; from 1.0.5 the setting
`ADWS_IDLE_TIMEOUT`): a search whose next page is asked for later
than that stops with the server's fault `Invalid or expired enumeration
context`, as `tests/test_live.ps1 -IdleSeconds 310` observed against
samba-adws 1.0.5.

A SOAP fault becomes an `AdwsFaultException` carrying the fault code and
subcode, the reason text, and the directory error details of MS-WSDS (LDAP
result code, short and extended error) when the server sends them.
[cmdlets.md](cmdlets.md#errors) says how those become the module's exceptions.

`ServerName` parses a `-Server` value: a host name or an IPv4 address,
optionally `:port`. The port selects the instance; the ADWS port is 9389, or
the value of the environment variable `SAMBAAD_ADWS_PORT`.

### Data

`DirectoryEntry` and `DirectoryAttribute` hold an object as ADWS sent it:
attributes in the `addata` namespace keyed by LDAP display name without regard
to case, each with the syntax the server names in its `LdapSyntax` attribute
and its values as text, or as bytes when the value is typed `base64Binary`; the
synthetic `ad:` values (distinguished name, object reference, parent, RDN) are
kept apart. `ValueCodec` decodes values by that syntax. `ADTypes` describes the
implemented object types: their LDAP class filter, the identity forms they
accept, and their properties with the attributes behind each and whether it is
in the default set. `ADEntity` is the root of the object types, both an
identity a caller gives and an object a cmdlet returns. `SecurityIdentifier`
is a portable SID type, since .NET's exists only on Windows. `Sddl` converts
SDDL text to a binary security descriptor and back, conditional ACEs
included, as Samba's `security.descriptor.from_sddl` and `as_sddl` do, for
the conditions of authentication policies and the permissions of central
access rules; `ClaimDocuments` reads and writes the XML documents of
suggested values and transformation rules. `Exceptions.cs` holds the module's
exceptions. [cmdlets.md](cmdlets.md) describes the values,
objects and errors a caller sees.

### Query

`FilterTranslator` parses the `-Filter` language and writes an RFC 4515 LDAP
filter; `FilterTerms` maps the property names of one object type to the
attributes behind them and writes values as the attribute stores them;
`LdapEscape` escapes values. The translation runs on the client before
anything is sent. Identity resolution is in `ADGetCmdlet.Resolve`, and the
classification of an identity string in the `ADEntity` constructors.

## Session pooling

Sessions live in a process-wide pool keyed by host, ADWS port and instance,
compared without regard to case. The first cmdlet to name a controller opens
its session; every later cmdlet of the same `pwsh` process that names the same
controller, port and instance reuses it. Within a session, each endpoint's
channel is opened on first use and reused, and replaced as the next paragraphs
say. Calls on one session are serialised by a lock.

samba-adws ends a session that has had no request for 5 minutes by default
(1.0.2 and 1.0.3 after 10 seconds; from 1.0.5 the setting `ADWS_IDLE_TIMEOUT`
of the controller, from 1 second to a day), with the enumerations it holds, and a client learns
it only when its next request fails: the channel still reports itself open
until then, as observed against 1.0.3. The next request then fails to be sent,
or is met by the session closing without an answer, or by a reset of the
connection when the server's side of it is gone, for instance after the client
slept through the server's close or after the controller restarted. The module
does not take a closing or reset session as proof that the server left the
request unread: a session also ends without an answer when the server's
process stops after reading a request, for instance if it fails or is killed
before it replies.

So the module treats reads and writes apart. The reads, `Get`, `Enumerate`,
`Pull` and `Release`, keep their channel whatever its age, since a search in
progress has its context in the server's session on that channel; a read that
cannot be sent, or whose session closes or is reset without an answer, is sent
once more on a new channel, which is safe because a read changes nothing. A
`Pull` sent again reaches a session that never held its enumeration and stops
with the server's `Invalid or expired enumeration context`. A write on a
channel idle for more than 5 seconds goes on a new channel instead, which costs
one reconnection, so that a write does not meet a session the server has
ended. This holds while the server keeps an idle session for 10 seconds or
more, as every samba-adws release does by default: a controller whose
`ADWS_IDLE_TIMEOUT` is set below that can end a session a write is sent on,
and the write then fails with `ADServerDownException`. A write that cannot be sent is sent
once more on a new channel, since the connection was closed before it. A write
whose session closes or is reset without an answer is not sent again, since
the server may have applied it; the cmdlet reports `ADServerDownException`. The
idle time is read on the wall clock, so time the computer spent asleep counts.
Reads, writes and a held search after a pause longer than the server keeps a
session were run against samba-adws 1.0.5 at its default
(`tests/test_live.ps1` and `tests/test_live_write.ps1` with `-IdleSeconds
310`); the reset, the crash and the setting below 10 seconds follow from the
code of the module and of samba-adws and have not been run.

Any other communication failure or timeout during an exchange removes the
session from the pool and disposes of it, aborting its connections rather than
waiting on a server that may be gone, and the cmdlet reports
`ADServerDownException`; the next cmdlet connects again. A cmdlet still using
a session disposed that way, such as a search earlier in the same pipeline,
reports `ADServerDownException` too. Opening a channel, sending a request and
receiving its answer are each bounded by two minutes.

`-Credential` gives a session of its own, outside the pool.

Kerberos authenticates a channel when it opens. A channel kept open keeps the
identity it opened with: obtaining another principal's ticket in the same
`pwsh` process does not change the identity of a controller already
connected to until that channel is reopened. A write after 5 idle seconds, and
any request after a failure or after the server ended the session, opens a new
channel with the ticket current at that moment, while reads keep their
channels: a new ticket can therefore reach writes before reads. This follows
from the design and has not been tested; start a new `pwsh` to change
identity.

## Code generation

`csharp/codegen/cmdlets.json` is the inventory of the 151 cmdlets of
Microsoft's `ActiveDirectory` module, taken from Microsoft Learn
(`view=windowsserver2025-ps`), with its source, date and method recorded at
its top: for each cmdlet its parameter sets and, in each set, every parameter
with its type, mandatory flag, position, pipeline binding, aliases and accepted
values, plus whether the cmdlet supports `-WhatIf` and `-Confirm`.

`python3 csharp/codegen/generate.py` reads it and writes:

| Output | Content |
|---|---|
| `csharp/SambaAD/Generated/Cmdlets.cs` | The 151 cmdlet classes |
| `csharp/SambaAD/Generated/Enums.cs` | The 19 enumerations the parameters use, numbered as the Windows module numbers them where the generator records it |
| `csharp/SambaAD/Generated/Types.cs` | The 40 object types, in the hierarchy of `about_ActiveDirectory_ObjectModel` |
| `csharp/SambaAD/Generated/CmdletNames.txt` | The cmdlet names |
| `csharp/module/SambaAD.psd1` | The manifest, from `SambaAD.psd1.in`, with the 151 names in `CmdletsToExport` |
| `csharp/module/en-US/SambaAD.dll-Help.xml` | The help `Get-Help` shows, written by `helpgen.py`, which the generator runs last ([Help](#help)) |

The generator's own tables decide the rest. `IMPLEMENTED` names the cmdlets
that derive from a hand-written base and the parameters that base declares;
`OUT_OF_REACH` names the cmdlets no Samba controller can back, with the reason
each one's error gives. Every other cmdlet stops with `NotImplementedException`.
Besides the `Remove-` cmdlets, `HIGH_IMPACT_NOUNS` and `HIGH_IMPACT_CMDLETS`
name the cmdlets whose `ConfirmImpact` is `High`, which ask for confirmation by
default: the functional levels, the operations master roles, and
`Enable-ADOptionalFeature`.
A cmdlet whose Windows counterpart has no `-Server` gets one; `Sync-ADObject`
keeps its `-Destination`, whose alias is `Server` on Windows too. A cmdlet
that has `-Server` in some of its sets only gets it in the others too:
`Get-ADDomainController` in its `DiscoverByService` set
([cmdlets.md](cmdlets.md#-server)).
Implementing
a cmdlet means writing its logic in a base class or a partial class, listing
it in `IMPLEMENTED`, and running the generator.

The generated files are committed and never edited by hand. The `module` job
of `.github/workflows/ci.yml` copies `csharp/`, runs the generator and compares
the result with the copy, so a hand edit or an inventory change without
regeneration fails CI. The same job builds the module and runs
`tests/test_cmdlet_surface.ps1`, which compares the exported cmdlets with the
inventory; [cmdlets.md](cmdlets.md#the-parity-rule) says what it checks.

## Help

`Get-Help` reads the help of a compiled module from a MAML file in a folder
named after a culture, beside the assembly: `en-US/SambaAD.dll-Help.xml`.
PowerShell falls back to `en-US` in any other culture, so one file serves
every system.

Its text is adapted from Microsoft's documentation of the `ActiveDirectory`
module, under the terms and with the attribution [`NOTICE`](../NOTICE) gives:
one page per cmdlet in `csharp/help/en-US/<cmdlet>.md`, in the layout of
Microsoft's pages (synopsis, description, examples, parameters, inputs,
outputs, notes, related links), with the path of the page it comes from in its
header. `csharp/help/en-US/common-parameters.md` describes `-AuthType`,
`-Credential`, `-Partition` and `-Server` as SambaAD has them, for every page
that leaves them out.

`csharp/codegen/helpgen.py`, with the modules of `csharp/codegen/helpdoc/`,
writes the MAML file from the pages and from the inventory: the syntax and each parameter's type, mandatory flag, position,
pipeline binding, aliases and accepted values come from `cmdlets.json`, with
`-Server` as the generator adds it, never from the pages, so the help
describes the cmdlets the module exports. It stops on a page that describes a
parameter the cmdlet lacks, a parameter no text describes, a missing synopsis
or description, and a cmdlet without an example. A cmdlet that is not
implemented or that a Samba controller cannot back says so first in its
description, and its example shows the error it raises. Every cmdlet's notes
name the source page and the licences, and its related links lead to
Microsoft's page and to [cmdlets.md](cmdlets.md).

The examples are Microsoft's, adapted: each names a controller with
`-Server`, uses only parameters the cmdlet has, and does nothing SambaAD or
Samba does not do; where SambaAD behaves differently, a note that begins with
`SambaAD:` says how. The pages are the source: edit them, never the MAML
file, and run `generate.py`. `tests/test_help.ps1` checks the result through
`Get-Help` itself: every cmdlet has a synopsis, a description, a text for each
of its parameters and none other, a syntax that matches its parameter sets,
the attribution and at least one example; every example parses, and each call
of a SambaAD cmdlet in it names a controller and only parameters of one of the
cmdlet's parameter sets, and calls no command that does not exist.

## Server facts that constrain the module

Found against the installed samba-adws 1.0.2 on the lab controller:

| Fact | Consequence here |
|---|---|
| A stock Samba controller does not advertise ADWS through the domain controller locator; the owner has a patch, not part of Samba | Every cmdlet takes `-Server`, and no cmdlet looks for a controller on its own |
| The server finds an object only by its distinguished name | A GUID, SID or account-name identity costs a search of the partition before the object is read |
| The search `Scope` must be spelled `Base`, `OneLevel` or `Subtree` | The scope is sent by name; another spelling made the server search the whole subtree |
| Controls such as show-deleted, permissive modify and the security descriptor flags are ignored; a delete honours only tree delete. The samba-adws changes after 1.0.7 apply show-deleted, show-recycled and show deactivated links on a `Get` and on the first `Pull` of an enumeration, and forward them on a `Delete` | `Get-ADObject -IncludeDeletedObjects`, `Restore-ADObject` and `Remove-ADObject -IncludeDeletedObjects` need those changes, and find no deleted object without them; the membership cmdlets compare with the group's members before writing; a descriptor is written back whole |
| Up to 1.0.7, `ChangeOptionalFeature` writes `msDS-EnabledFeature` of the scope, a system-only attribute every controller refuses, and a `Put` that removes `isDeleted` renames the deleted object first, which the directory refuses; the changes after 1.0.7 write `enableOptionalFeature` on the rootDSE and make the undelete one modify. A stock Samba refuses `enableOptionalFeature` from any account but its system account, and once the Recycle Bin is enabled fails to restore; the HardenSamba Samba build with `harden:recycle bin = yes` does both as Windows does | `Enable-ADOptionalFeature` and `Restore-ADObject` send what the specifications describe and report the server's refusal |
| A second change of the same attribute in one `Put` replaces the first | Such changes go in successive `Put` requests, checked first against the values held |
| A move without the RDN rebuilds it unescaped | A rename or move always sends the RDN and the parent |
| `ChangePassword` fails: Samba wants the client's address, which the server's connection does not carry | `Set-ADAccountPassword -OldPassword` fails; `-Reset` works |
| Faults carry no LDAP error code | The code is read from the fault text when it is there, as in `(32, 'No such Base DN: ...')`; otherwise `ADException.ErrorCode` is 0 |
| Requests run as the caller, but reads are not filtered by attribute ACLs | Writes are checked against the caller's token. A caller can read attributes the directory would hide from their own account ([ADWS issue #17](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS/issues/17)), and the client cannot correct that |
| Authentication is Negotiate/Kerberos only | `-AuthType Basic` raises `ADNotSupportedException` |
| The `LdapSyntax` of an attribute comes from a fixed list of names in samba-adws, not from the schema: a Boolean attribute missing from it, such as `isCriticalSystemObject`, `msDS-ExpirePasswordsOnSmartCardOnlyAccounts` or `msDS-PasswordComplexityEnabled`, comes as `UnicodeString` (seen against 1.0.5) | The properties the module defines from such an attribute, such as the password policy flags, are read from their text as Booleans; the attribute itself named in `-Properties` stays text. A Windows client receives the same syntax |
| The server's WCF binary encoding picks a record for each text from what the text looks like, which changes some values on the way: `TRUE` and `False` arrive as `true` and `false`, `01234` as `1234`, `1.50` as `1.5`, an upper-case GUID in lower case and `ab==` as `aQ==`, and a text such as `INFOS` makes the read fail with `could not convert string to float` (seen against 1.0.5 on a test user's `description`, which the directory held as written) | The module cannot restore what the encoding changed, and a Windows client receives the same values: the fix belongs to samba-adws. Writes are not affected |
| The `MoveADOperationMasterRole` custom action ([MS-ADCAP] 3.4.4.6) never transfers a role through the rootDSE as the specification requires: it writes `fSMORoleOwner` of the role's object at once, whatever `Seize` says, for the first NTDS Settings object of the forest that has `options` rather than for its own controller, refuses a request without `OperationMasterRole` instead of taking `PDCEmulator`, answers without `WasSeized`, and makes no RID set for a seized RID master (read in the handler of 1.0.6) | `Move-ADDirectoryServerOperationMasterRole` does not use the action: it checks the roles as samba-tool does, raises `ADNotSupportedException` for a transfer, and with `-Force` seizes a role as `samba-tool fsmo seize --force` does, writing `fSMORoleOwner` through a `Put` to the target's own Web Services; see [Topology](cmdlets.md#topology) for what samba-adws would need |
| A security descriptor attribute such as `msDS-UserAllowedToAuthenticateFrom` written as SDDL text is stored as those bytes, not converted (seen against 1.0.6) | The module converts the SDDL of an authentication policy to the binary descriptor itself, as samba-tool does before writing, and converts it back to text on reading |
| Samba stores `msDS-TransformationRules` as written and makes no `msDS-TransformationRulesCompiled`; it makes no `msAuthz-CentralAccessPolicyID` for a new central access policy (seen on Samba 4.22) | The rules are not checked against [MS-CTA] (see [cmdlets.md](cmdlets.md#claims-central-access-and-authentication-policies)); `New-ADCentralAccessPolicy` makes the ID |
| `msDS-ClaimValueType`, `msDS-ClaimIsSingleValued` and `msDS-ValueTypeReference` are system-only: they can be written when the object is created, and a later change is refused with `A constraint violation occurred.` | The `Set-` cmdlets refuse those properties before anything is sent, saying why |
| An object whose descriptor denies Everyone Delete and Delete Subtree, samba-tool's protection, is still deleted for an account that may delete the children of its container, as [MS-ADTS] allows either right | The `Remove-` cmdlets of claims, central access and authentication policy objects refuse a protected object themselves, rather than deny Delete Child on the shared built-in containers |
| `Put` takes the object reference as a distinguished name, so the rootDSE, `11111111-1111-1111-1111-111111111111` in [MS-ADDM], cannot be modified: no `becomeRidMaster` or other rootDSE operation can be sent that way either (read in 1.0.6) | Same as above |
| A session with no request for 10 seconds is ended, with the enumerations it holds; 1.0.4 waits 5 minutes, and 1.0.5 makes it the setting `ADWS_IDLE_TIMEOUT` (300 seconds by default) | A read the ended session could not answer is sent again on a new channel, and a write on a channel idle for more than 5 seconds goes on a new one ([Session pooling](#session-pooling)); a search whose next page is asked for after the server has ended the session stops with `Invalid or expired enumeration context`, as the live tests with `-IdleSeconds 310` observed against 1.0.5 |

## Repository layout

| Path | Role |
|---|---|
| `csharp/SambaAD/SambaAD.csproj` | The module's project: `net8.0`, reference packages only, warnings as errors |
| `csharp/SambaAD/Cmdlets/` | Hand-written cmdlet bases |
| `csharp/SambaAD/Transport/` | ADWS over WCF `net.tcp` |
| `csharp/SambaAD/Data/` | Entries, values, object types, exceptions, SIDs |
| `csharp/SambaAD/Query/` | `-Filter` translation |
| `csharp/SambaAD/Generated/` | Generator output, committed |
| `csharp/codegen/cmdlets.json` | The inventory of the Windows module's cmdlets |
| `csharp/codegen/generate.py` | The generator |
| `csharp/codegen/helpgen.py`, `csharp/codegen/helpdoc/` | The help generator, which `generate.py` runs, and its parts |
| `csharp/help/en-US/` | The help pages, adapted from Microsoft's documentation |
| `csharp/module/en-US/SambaAD.dll-Help.xml` | The help, generated from them |
| `NOTICE` | The attribution and licences of the material the help adapts |
| `csharp/module/SambaAD.psd1.in` | The manifest template; `SambaAD.psd1` is generated from it |
| `tools/build_module.sh` | Builds the module into `build/module/SambaAD` |
| `tools/build_deb.sh` | Builds the Debian package into `dist/` |
| `tools/build_gallery_module.sh` | Stages the module for the PowerShell Gallery |
| `Install-SambaAD.ps1` | Installs the built module as one standalone folder, and removes it |
| `debian/` | Debian packaging |
| `tests/test_cmdlet_surface.ps1` | The cmdlet surface against the inventory, offline |
| `tests/test_filter.ps1` | The `-Filter` translation, offline |
| `tests/test_requests.ps1` | The Recycle Bin request bodies and controls, offline |
| `tests/test_help.ps1` | The help of every cmdlet and its examples, offline |
| `tests/test_install.ps1` | The installer, unprivileged |
| `tests/test_live.ps1` | The module against a real controller, read-only |
| `tests/test_package.sh`, `tests/package/` | The package, on a disposable system |
| `tests/test_gallery.ps1` | Publication to and installation from a throwaway repository |
| `.github/workflows/ci.yml` | The `module`, `windows` and `package` jobs |
| `.github/workflows/release.yml` | Publishing a tagged version |

## Building and trying it from a checkout

`tools/build_module.sh` needs the .NET 8 SDK, package `dotnet-sdk-8.0` from
Microsoft's APT repository, and access to nuget.org on the first build for the
reference packages. [packaging.md](packaging.md) says how to install both. On a
machine with a Kerberos ticket for the domain:

```bash
sh tools/build_module.sh
pwsh -NoProfile
```

```powershell
Import-Module ./build/module/SambaAD/SambaAD.psd1
$PSDefaultParameterValues['*-AD*:Server'] = 'dc1.example.com'
Get-ADUser Administrator | Get-Member
```

What has run: `tests/test_live.ps1` passes its 66 read-only checks against the
lab controller, from PowerShell 7.7 on Linux; the offline tests pass on Linux.
On Windows, the `windows` CI job builds the module and passes the cmdlet
surface, help and installer tests; no directory has been read or written from
Windows. The offline tests do not stand for a live run, which is reported
separately.
