Tests must run on a plain Debian system, without the HardenSamba image.

Every PowerShell test loads the module `tools/build_module.sh` built, in
`build/module/SambaAD`, unless it takes `-ModulePath`; build it first. That
needs the .NET 8 SDK, and nuget.org the first time; `docs/packaging.md` says how
to install both it and PowerShell 7.4 or later. PowerShell 7.7 on Linux has run
them all; the `windows` CI job runs `test_cmdlet_surface.ps1`, `test_help.ps1`
and `test_install.ps1` in the PowerShell of the `windows-latest` image.

## Offline

`test_cmdlet_surface.ps1` compares the cmdlets the module exports with the
inventory of the Windows ActiveDirectory module in
`csharp/codegen/cmdlets.json`, taken from Microsoft Learn: all 151 cmdlets, and
for each its parameter sets, and in each set every parameter's name, type,
mandatory flag, position, pipeline binding and aliases. It also checks that
every cmdlet takes `-Server`, as a parameter or, for `Sync-ADObject`, as the
alias of `-Destination`. `test_filter.ps1` translates `-Filter` expressions into
LDAP filters and compares each with the one expected: every operator, the
precedence of `-not`, `-and` and `-or`, `$null`, escaping, Windows property names,
the flag properties such as `Enabled`, variables, and the constructs refused.
`test_requests.ps1` builds the bodies the Recycle Bin cmdlets send and checks
each element: the `ChangeOptionalFeature` request of `Enable-` and
`Disable-ADOptionalFeature`, the `Put` of `Restore-ADObject` with its Show
Deleted control, and the controls of `-IncludeDeletedObjects` on a `Pull`;
then that these cmdlets stop with `SambaAD.ServerRequired` without a server,
and that only `Enable-ADOptionalFeature` asks for confirmation by default.
`test_sddl.ps1` converts the 71 SDDL texts of `sddl_cases.tsv` into binary
security descriptors and back, conditional ACEs included, and compares each
with the bytes and the text Samba 4.22's own conversion gave for it
(`samba.security.descriptor.from_sddl` and `as_sddl`, with the domain SID
`S-1-5-21-1000-2000-3000`), including the device-relative expressions it
refuses for the `AllowedToAuthenticateFrom` conditions; then it checks the
suggested-values document of claim types and the four forms of
transformation rules. `test_help.ps1` reads the help of every cmdlet through
`Get-Help`: a synopsis, a description, a text for each of its parameters and
none other, a syntax that matches its parameter sets, Microsoft's attribution
and at least one example. It parses every example and checks each call of a
SambaAD cmdlet in it: it names a controller with `-Server`, as a host name,
with port 389 or 3268 if any, and uses only parameters of one of the cmdlet's
parameter sets, splatted ones included; and the example calls no command that
does not exist. None of them contacts a server, writes anything or needs
privileges. The package build runs all five.

```bash
pwsh -NoProfile -File tests/test_cmdlet_surface.ps1 [-ModulePath build/module/SambaAD/SambaAD.psd1]
pwsh -NoProfile -File tests/test_filter.ps1 [-ModulePath build/module/SambaAD/SambaAD.psd1]
pwsh -NoProfile -File tests/test_sddl.ps1 [-ModulePath build/module/SambaAD/SambaAD.psd1]
pwsh -NoProfile -File tests/test_requests.ps1 [-ModulePath build/module/SambaAD/SambaAD.psd1]
pwsh -NoProfile -File tests/test_help.ps1 [-ModulePath build/module/SambaAD/SambaAD.psd1]
```

## Installation

`test_install.ps1` runs `Install-SambaAD.ps1` into throwaway directories and
checks the standalone folder it leaves: that a fresh `pwsh` imports it and its
cmdlets stop a read with no server with `SambaAD.ServerRequired`, that the
installer is idempotent, installs from a staged folder, keeps a working module
when the new one does not import, changes nothing under `-WhatIf`, refuses what
it must not replace or cannot name safely, installs into names that need
quoting and for one user under a throwaway home, and removes what it installed.
It needs PowerShell and the built module only, runs unprivileged and writes
nowhere else. It is written for Linux and for Windows, where the cases that need
a POSIX file system or a redirected home are skipped; the `windows` CI job runs
it on `windows-latest`, and it passes there.

```bash
pwsh -NoProfile -File tests/test_install.ps1
```

`test_gallery.ps1` stages the module with `tools/build_gallery_module.sh`,
publishes it to a throwaway local repository and installs it from there with
`Install-PSResource` and with `Install-Module`, each in a throwaway home, then
checks in a fresh `pwsh` that the module imports from that home, shows its help
and holds its `NOTICE`, and asks for a server. Given `-Server` and `-SamAccountName`, with a Kerberos ticket, it also
reads that user. It registers the throwaway repository for the calling user
while it runs and unregisters it at the end.

## Package

`test_package.sh` installs, exercises and removes the package and the
standalone module on a disposable Debian system, as root, with PowerShell and
`python3-yaml` installed, from a checkout where the module is built. Its modes
are `deb FILE.deb`, `coexist FILE.deb` and `standalone`; its header says what
each does, and `docs/packaging.md` says what each checks. It writes to the
system, so run it only where that is the point, as CI does in a fresh container
through `package/ci_install.sh`, after `package/ci_build.sh` built the package.
`package/check_module.ps1` is the check it runs in a fresh `pwsh`, as root and
as `nobody`, and `package_paths.py` compares the paths an installation wrote
with `MODULE.yaml`.

`package/test_apt_archive.sh` publishes the package into an archive signed with
a throwaway key and installs it through apt alone. It too writes to the system,
so CI runs it in a fresh container.

## Live

`test_live.ps1` is the acceptance boundary: the module against a real Samba AD
domain controller that runs samba-adws on TCP 9389. It writes nothing to the
directory. It needs:

- the built module, or `-ModulePath` naming another `SambaAD.psd1`;
- a Kerberos ticket, obtained with `kinit` before starting PowerShell; the
  script deliberately has no password parameter;
- the controller's DNS host name for `-Server`, whose `host/` principal the
  ticket can be used for;
- for `-SamAccountName`, a user of at least three characters who belongs to at
  least one group, such as `Administrator`, and for `-ComputerName`, the name of
  a computer account, such as the controller's own;
- a domain holding at least two users, `Domain Admins`, the built-in
  `Administrators`, a universal group and an organizational unit, as a newly
  provisioned domain does;
- DNS that does not resolve `no-such-host.invalid`.

```bash
kinit administrator@EXAMPLE.COM
pwsh -NoProfile -File tests/test_live.ps1 -Server dc1.example.com \
  -SamAccountName Administrator -ComputerName DC1
```

Where samba-adws listens on another port, set `SAMBAAD_ADWS_PORT` first.

It checks the root DSE; a user's type, default property set, SID, GUID,
`Enabled` and text form; identities given as a distinguished name, a SID, SID
text, a GUID, a name and through the pipeline; the server taken from
`SAMBA_AD_SERVER` and from `$PSDefaultParameterValues`; typed and extended
properties, `memberOf` and `-Properties *`; `-Filter` with `*`, `Enabled`,
`-like` and a variable, `-LDAPFilter`, `-ResultPageSize`, `-ResultSetSize`,
`-SearchBase` and `-SearchScope`; groups, their scope and category, a built-in
group by SID and a filter on `GroupScope`; computers with and without `$`,
organizational units, the domain root and a configuration object; and the
failures a domain gives on demand: a missing name, a missing distinguished name,
an object of another class, an unknown host, a cmdlet not implemented yet, a
cmdlet a Samba controller cannot back, and no server. It reports every failed
check and fails if there is one. Its check of a cmdlet not implemented yet uses
a read, so that the script stays read-only whatever is implemented later.

The writes of wave W3 that would change the domain are checked there without
writing: `Set-ADDomain`, `Set-ADForest` and `Set-ADDefaultDomainPasswordPolicy`
with `-WhatIf`, then read again to see nothing changed, and with an unknown
identity or a value refused; the checks they take from samba-tool, each a
refusal before anything is written and with `-WhatIf` as well: for the
password policy, a value just below and just above each bounded setting, a
minimum age not below the maximum, given or the domain's, and a flag given as
`$null`; for the suffixes, one that
begins with `*.`, one both added and removed, one removed that the forest
does not have, and one given twice; for `Set-ADDomainMode` and
`Set-ADForestMode`, the current level and a lower one when the lab has one,
levels samba-tool does not set (Windows 2000, the 2003 interim level and
Windows Server 2025 for the forest; Windows 2000, the interim level and
Windows Server 2025 for the domain), `UnknownDomain` and `UnknownForest`, and a level above what the
controllers or the domains run at when the lab's levels leave one to try;
then the levels read again. On a writable controller, each password
replication policy cmdlet must write one non-terminating error and return
nothing. `New-ADServiceAccount -CreateDelegatedServiceAccount` must raise
`ADNotSupportedException`. A run against a lab controller running Samba AD
4.22 and samba-adws 1.0.5 reported 115 of 115 checks passed.

The topology of wave W4 is read there: the site of the `-Server` controller,
its default property set, its Booleans against the `options` of its NTDS Site
Settings object, the site by name, distinguished name and GUID, by `-Filter`,
and its schedule decoded and encoded back to the bytes the directory holds;
the site links, their default set, transport and a filter on `Cost`; bridges,
subnets and connections, with filters on `AutoGenerated` and on
`ReplicateFromDirectoryServer` given by name. Their writes are checked without
writing, each a refusal before anything is sent and with `-WhatIf` as well: a
site name taken and a site that holds servers, as samba-tool refuses them; a
subnet of a missing site, and a missing subnet set or removed; a link to a
missing site and a bridge of a missing link; a missing connection; the
settings of the NTDS Site Settings object and the transport refused in a
filter; `Move-ADDirectoryServer` to a missing site, of a missing server, and of
the controller to its own site, which must change nothing; and
`Move-ADDirectoryServerOperationMasterRole` with the roles the controller
holds, which must change nothing, with and without `-Force`; with those it
does not hold, which must raise `ADNotSupportedException` without `-Force`
and seize nothing with `-Force -WhatIf`; and to a missing controller. No site, link,
subnet, server or role of the domain is written. With wave W4, a run against
Samba AD 4.22.11 and samba-adws 1.0.6 reported 147 of 147 checks passed.

Wave W5 adds the claims, central access and authentication policy objects of
the Services container: claim types, resource properties, value types and
lists, central access rules and policies, transformation policies,
authentication policies and silos read, with their types and default property
sets; claim types found by display name, ID and GUID and by value type in a
filter; value types by value type, and resource properties by the value type
they link to, named or by distinguished name. The built-in objects are only
read. The writes are refused before anything is sent, with `-WhatIf` as
well: a claim type's display name taken, a missing attribute or class, an
attribute of no claim syntax, a single-valued attribute made multi-valued, an
ID not of the form, a value type `Invalid`, as samba-tool refuses them; a
resource property of a missing value type or an ID not of the form; a missing
list; SDDL that does not convert, a condition that is not one, and rules that
would end their CDATA section; a policy's TGT lifetime under 45 minutes, a
device-relative expression where the device signs in, and a silo of a missing
policy, as samba-tool refuses them; silo access and assignment of a missing
silo or account, naming no account that exists; transformation links of a
missing trust, so that no trust is modified; and
`Show-ADAuthenticationPolicyExpression`, which is not supported. With wave W5,
a run against Samba AD 4.22.11 and samba-adws 1.0.6 reported 186 of 186
checks passed.

`-IdleSeconds` adds two checks after a pause that long, which must be longer
than the server keeps an idle session: `-IdleSeconds 310` for samba-adws 1.0.4,
or 1.0.5 left at its default `ADWS_IDLE_TIMEOUT`, which end a session after 5
minutes, or 12 for 1.0.2 and 1.0.3, which end it
after 10 seconds. Reads after the pause must reconnect by themselves. A search
whose first page a pipeline holds as long must return that page, then stop with
the server's `Invalid or expired enumeration context`, since the server ended
the enumeration with the session, and never as a server that cannot be reached.
The run takes about twice the pause longer. With `-IdleSeconds 310`, a run
against samba-adws 1.0.5 at its default reported 68 of 68 checks passed.

`test_live_write.ps1` checks the write cmdlets against the same kind of
controller, with a ticket of an account that may create objects at the top of
the domain, such as `Administrator`:

```bash
pwsh -NoProfile -File tests/test_live_write.ps1 -Server dc1.example.com
```

It creates `OU=SambaAD-Test` at the top of the domain, unprotected so that the
domain's own security descriptor is not changed, writes everything under it,
and removes it with everything under it at the end, whatever happened; it
refuses to start if that OU already exists. The one object that cannot live
there, a fine-grained password policy, is created in the domain's Password
Settings Container as `SambaAD-Test-PSO`, unprotected, and removed at the end
in the same way; the test refuses to start if a policy named
`SambaAD-Test-PSO*` exists. It checks the creation, change
and removal of users, computers, groups, organizational units and contacts;
the escaping of names; `-WhatIf`; `-Add`, `-Remove`, `-Replace`, `-Clear` and
`-Instance`; `-Reset` passwords, a weak password refused, account bits,
`CannotChangePassword`, expiration and unlocking; the enabled state and
`ChangePasswordAtLogon` of new users and computers; group scope and category
changes; membership added and removed twice, quietly and with
`-DisablePermissiveModify`; accidental deletion protection, a protected object
refused removal and move, and a tree delete over protected children; rename
and move; empty values refused, one attribute removed and added in one write,
unknown attributes, values given as text through `-Instance`, lists edited in
place, templates, objects not found by name, and the Windows error ids. It
also checks managed service accounts: a group account enabled with 4096, its
default password interval and the principals allowed to retrieve its
password, one created disabled with its own interval, an outbound-only one, a
standalone one with a password, `Set-ADServiceAccount`, and
`Add-`/`Remove-ADComputerServiceAccount` with the account's `HostComputers`;
and the fine-grained password policy: the settings it takes from the domain, a
precedence already held refused, `Set-`, `-WhatIf`, subjects added twice and
removed, the policy that `Get-ADUserResultantPasswordPolicy` then gives, and
its removal. A run against samba-adws 1.0.2 reported 65 of 65 checks passed,
with the wrong-current-password check skipped because that server cannot
change a password with the current one; with wave W3, a run against
samba-adws 1.0.5 reported 88 of 88.

With wave W4 it also writes topology objects in the configuration partition,
which no OU can hold: sites, site links, a bridge and a server object named
`SambaAD-Test-*`, and subnets in the documentation ranges of RFC 5737
(192.0.2.0/24, 198.51.100.0/24, 203.0.113.0/24). It refuses to start if any
of them exists, and removes them at the end whatever happened; it writes no
other site, link, subnet or server, and protects none of them, which would
change the containers above them. It checks a site created with its NTDS Site
Settings object and Servers container, its settings in the `options` bits, a
name taken, `-WhatIf`, a schedule written and read back, the refresh site,
`Set-ADReplicationSite` on both objects, with `-Instance` and with a schedule
changed in place; subnets with and without a site, a subnet taken, of a
missing site and not a subnet, `-Site` changed and refused, `-Instance`, a
filter on `Site` and removal; site links with their default cost and
interval, cost, interval, schedule and sites changed through a table and
`-Instance`, a link to a missing site refused, and an SMTP link; a bridge
created, changed through a table and removed; and the test's server object
moved between its sites, a site that holds it refused removal, as samba-tool
refuses it, and a site removed with its tree, which leaves its subnet without
a site. A run against Samba AD 4.22.11 and samba-adws 1.0.6 reported 131 of
131 checks passed.

With wave W5 it also writes claims, central access and authentication policy
objects in the Services container of the configuration partition, named or
displayed as `SambaAD-Test-*`. It refuses to start if any of them exists, and
removes them at the end whatever happened, unprotecting them first where they
are; it writes no other object of the Services container, and leaves the
containers above them as they are. Only a user and a computer it creates under
`OU=SambaAD-Test` are granted access to the silo or assigned one, and they
are unassigned and revoked before anything is removed. It checks claim types
from an attribute, as samba-tool makes them (ID, value type,
single-valuedness, description), from a certificate OID and for a
transformation policy, a display name taken, `-WhatIf`, suggested values
written, read and cleared, the display name and source changed, a source of
another single-valuedness and a certificate source refused, single-valuedness
refused through `-Instance`, and filters; resource properties with a
generated and a given ID, their value type back link, list members added and
removed, and a value type refused through `-Instance`; central access rules
with their permissions and condition, and policies with distinct policy IDs
and members; the four forms of transformation rules and `-Rule`; an
authentication policy with its TGT lifetimes and conditions, its name taken,
`Enforce`, `RollingNTLMSecret`, NTLM and a condition cleared, filters, and a
lifetime refused; a protected policy refused removal, by `Remove-ADObject` too, with its container left
as it was; and a silo with its policies, its name taken, access granted to
the user and the computer and granted twice refused, the user assigned the
silo and a policy, the back links, an account assigned without being a member
warned of, access revoked twice refused, `Set-ADAuthenticationPolicySilo`, a
filter, and a back link refused. A run against Samba AD 4.22.11 and
samba-adws 1.0.6 reported 186 of 186 checks passed.

`-IdleSeconds`, as for `test_live.ps1`, adds a
check that writes after such a pause reconnect by themselves; with
`-IdleSeconds 310`, a run against samba-adws 1.0.5 reported 67 of 67 checks
passed.

No CI job runs it: none provisions a controller with samba-adws. It does not
replace the offline tests.
