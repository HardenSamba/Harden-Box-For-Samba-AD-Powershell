# Packaging and installation

The module is one folder: `SambaAD.psd1`, its manifest, `SambaAD.dll`, the
compiled cmdlets, and `en-US/SambaAD.dll-Help.xml`, the help `Get-Help` shows,
with `NOTICE`, the attribution of the Microsoft documentation that help adapts.
The cmdlets talk to the Active Directory Web Services (ADWS) of a
Samba domain controller, served by
[samba-adws](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS), through
the WCF net.tcp client that PowerShell 7 ships, authenticated with the caller's
Kerberos ticket. Nothing else runs on the machine that uses them. This document
records how the module is built, where each way of installing it puts it and
why, how to install it each way, and what the package and CI check.

## Requirements

| Requirement | Where it comes from | Needed for |
|---|---|---|
| Debian 12 or later | the module targets Debian stable; only Debian 13 has been tried | everything |
| PowerShell 7.4 or later, package `powershell` | Microsoft's APT repository, see below | running and testing |
| `libgssapi-krb5-2` | Debian | Kerberos from .NET on Linux |
| `krb5-user`, for `kinit` | Debian; the package recommends it, every other way must install it | obtaining a ticket |
| The .NET 8 SDK, package `dotnet-sdk-8.0` | Microsoft's APT repository, see below | building only |
| A Samba AD domain controller running samba-adws, reachable on TCP 9389 | the domain | running |

`PowerShellVersion = '7.4'` in the manifest is the minimum the module declares.
It compiles against the reference assemblies of PowerShell 7.4 and of WCF 6.2;
only PowerShell 7.7 on Linux has run it against a directory. The `windows` CI
job imports it, for the cmdlet surface, help and installer tests, in the
PowerShell of the `windows-latest` image.

## PowerShell and the .NET SDK are not in Debian stable

`apt-cache policy powershell` in a plain `debian:stable` container prints no
candidate: Debian carries neither PowerShell nor the .NET 8 SDK. Contract rule
7.2 requires runtime dependencies to be Debian stable packages; whether an
external repository satisfies it is open in
[modulekit issue #6](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication/issues/6).
The .NET SDK is a build dependency only, and nothing of it is installed with the
package.

The decision taken here is a hard `Depends: powershell (>= 7.4)`, the version
the module's manifest requires, and a documented third-party repository. A
`Recommends` would let the package install without the only host its module
has, and leave a system that looks installed and cannot run a single cmdlet.
Microsoft publishes PowerShell and the .NET SDK for Debian in its own
repository, set up by the package it ships for that purpose. A default Debian
install has neither `curl` nor the CA certificates, so they come first. On a
system without `sudo`, run these as root and drop it:

```bash
sudo apt install ca-certificates curl
. /etc/os-release
curl -fsSLo /tmp/packages-microsoft-prod.deb \
  "https://packages.microsoft.com/config/debian/${VERSION_ID}/packages-microsoft-prod.deb"
sudo dpkg -i /tmp/packages-microsoft-prod.deb
sudo apt update
sudo apt install powershell              # to run the module
sudo apt install dotnet-sdk-8.0          # to build it
```

This is the same sequence the CI workflow runs, in a fresh `debian:stable`
container. Where a system cannot add a repository, the `.deb` Microsoft
publishes with each PowerShell release installs the same package through
`apt install ./powershell_*.deb`.

On Ubuntu the repository package is under `config/ubuntu/${VERSION_ID}/`
instead. Nothing has been tried on Ubuntu.

## Building it

From the repository root, with the .NET 8 SDK installed:

```bash
sh tools/build_module.sh            # leaves build/module/SambaAD
```

`tools/build_module.sh` runs `dotnet build` on `csharp/SambaAD/SambaAD.csproj`
and assembles the module in `build/module/SambaAD`, or in the directory given as
its argument: `SambaAD.psd1`, `SambaAD.dll`, `en-US/SambaAD.dll-Help.xml`,
`LICENSE` and `NOTICE`. The project
references `System.Management.Automation` 7.4.0 and `System.ServiceModel.NetTcp`
and `System.ServiceModel.Primitives` 6.2.0 for compilation only; the module
ships none of them, and the `pwsh` that loads it provides them. The first build
downloads those reference packages from nuget.org into the user's NuGet cache;
later builds by the same user reuse the cache.

The Debian package, on Debian, from the repository root, with Microsoft's
repository added as above:

```bash
sudo apt install build-essential lintian
sudo apt build-dep ./
sh tools/build_deb.sh
lintian dist/samba-powershell_*.deb
sudo apt install ./dist/samba-powershell_*_all.deb
```

`debian/control` declares `Build-Depends: debhelper-compat (= 13),
dotnet-sdk-8.0, powershell <!nocheck>`. `tools/build_deb.sh` needs no root. It
names any missing build dependency before it builds, copies the checkout to a
temporary directory under `dist/`, on the checkout's own file system whatever
`/tmp` allows, runs `dpkg-buildpackage -us -uc -b` there and moves the package
into `dist/`. The checkout itself is neither built in nor cleaned, so nothing
else is left in it or beside it, also when the build fails, and the work files a
Debian clean removes, such as `*.orig`, `*.rej` and editor backups, stay where
they are. The Debian tools cannot build under a path that holds a space.

`debian/rules` builds the module with `tools/build_module.sh`, with the NuGet
cache and the .NET home inside the build tree. The copy starts without them, so
every package build downloads the reference packages from nuget.org and fails
without access to it.

The build then runs the offline tests, `tests/test_cmdlet_surface.ps1`,
`tests/test_filter.ps1`, `tests/test_sddl.ps1`, `tests/test_requests.ps1` and
`tests/test_help.ps1`, against
the built module, unless `DEB_BUILD_OPTIONS=nocheck` is set. When `pwsh` is not
installed it says so and skips them; `powershell` is a build dependency only for
them, which the `<!nocheck>` profile marks.

The module is compiled IL, the same on every architecture, so the package is
`Architecture: all`.

## Where the module goes

PowerShell looks for modules installed for every user in
`/usr/local/share/powershell/Modules`, which is on every `pwsh`'s default
`PSModulePath`. Debian policy keeps packages from shipping files under
`/usr/local`, so the package installs the module under `/usr/share` and its
maintainer scripts link it into that directory:

| Path | What | Placed by |
|---|---|---|
| `/usr/share/samba-powershell/Modules/SambaAD/` | the module: `SambaAD.psd1`, `SambaAD.dll`, `en-US/SambaAD.dll-Help.xml` and `NOTICE` | `debian/rules` |
| `/usr/local/share/powershell/Modules/SambaAD` | a link to the directory above | `postinst`, removed by `postrm` |
| `/usr/share/doc/samba-powershell/` | changelog and copyright | debhelper |

The other option the ticket offered, a `profile.d` fragment adding
`/usr/share/samba-powershell/Modules` to `PSModulePath`, only reaches login
shells. A command run over `ssh host pwsh -c ...`, a cron job, a systemd unit,
or `sudo`, which resets the environment, would not find the module. The link is
on the path `pwsh` itself searches, so every one of those finds it, and the
package checks that.

The link is a deliberate deviation from Debian Policy 9.1.2, which keeps
packages from placing files under `/usr/local`, "either by putting them in the
file system archive to be unpacked by dpkg or by manipulating them in their
maintainer scripts". lintian cannot see what a maintainer script does, so its
silence says nothing about this. The trade-off is taken because the
alternative misses every non-login use of `pwsh`, and it is acceptable because
the package is published to the HardenSamba repository, not to Debian's. It is
the package's only footprint under `/usr/local`, and it is kept small:

- `postinst` creates the link and the directories leading to it, with mode
  0755 whatever the administrator's umask.
- It never replaces what an administrator put there. A real directory, such as
  a standalone module, and a link pointing anywhere else are left alone and
  reported.
- `postrm` removes the link on remove and on purge, only while it still points
  at the package's module, and removes the directories if nothing else is in
  them.

Every path either one writes is declared in `MODULE.yaml` under `writes.paths`,
as contract 2.3 requires.

`/etc/hardensamba/samba-powershell/` is the declared configuration directory.
Nothing reads a configuration file yet, so the package installs nothing there
and has no conffile to register.

## Installing the package

The archive holds every release since 0.3.0. It is signed and served from the
`gh-pages` branch of this repository, through GitHub Pages. With PowerShell's
repository added as above, add it once and install; apt pulls in PowerShell and
`libgssapi-krb5-2`, and `krb5-user` as a recommendation:

```bash
curl -fsSL https://hardensamba.github.io/Harden-Box-For-Samba-AD-Powershell/hardensamba-samba-powershell.gpg \
  | sudo install -m 0644 /dev/stdin /usr/share/keyrings/hardensamba-samba-powershell.gpg
echo "deb [signed-by=/usr/share/keyrings/hardensamba-samba-powershell.gpg] https://hardensamba.github.io/Harden-Box-For-Samba-AD-Powershell $(. /etc/os-release; echo "$VERSION_CODENAME") main" \
  | sudo tee /etc/apt/sources.list.d/samba-powershell.list
sudo apt update
sudo apt install samba-powershell
```

The suites are `bookworm` and `trixie`. The archive is signed by the key
`7BC6EBCAB158C158AFCE97D2EB2B7A8C386D7A61`, which
`gpg --show-keys /usr/share/keyrings/hardensamba-samba-powershell.gpg` prints;
the notes of each release give it too. To install a package built by hand
instead, `sudo apt install ./dist/samba-powershell_*_all.deb` resolves the same
dependencies.

A new `pwsh` then finds the cmdlets, with `Import-Module SambaAD` or without it:

```powershell
Get-Command Get-ADUser            # Source: SambaAD
Get-Module -ListAvailable SambaAD # ModuleBase: /usr/local/share/powershell/Modules/SambaAD
```

`sudo apt purge samba-powershell` removes everything, the link included.

## First use

The cmdlets need four things, none of which the package can set up:

- **samba-adws on the controller.** The cmdlets speak ADWS on TCP 9389 and
  nothing else; a controller without samba-adws answers none of them. The
  variable `SAMBAAD_ADWS_PORT` names another port where the service listens
  elsewhere.
- **Kerberos configuration.** `krb5-user` asks for the realm and the KDC when it
  installs, unless the installation is noninteractive; otherwise write
  `/etc/krb5.conf` yourself.
- **DNS.** The controller's DNS host name must resolve, and clocks must be within
  Kerberos's tolerance, five minutes by default.
- **A ticket.** Obtain it before starting `pwsh`; the cmdlets authenticate with
  Negotiate, which uses Kerberos here, as the ticket's principal. `-AuthType
  Basic` is refused with `ADNotSupportedException`, since the service offers no
  Basic authentication. `-Credential` is handed to WCF as a Windows credential;
  it has not been tested.

```bash
kinit administrator@EXAMPLE.COM
pwsh
```

```powershell
Get-ADUser Administrator -Server dc1.example.com
Get-ADGroup -Filter 'GroupScope -eq "Universal"' -Server dc1.example.com
Get-ADObject -Filter * -SearchBase 'DC=example,DC=com' -SearchScope OneLevel -Server dc1.example.com
```

Every cmdlet takes `-Server`, because a stock Samba controller does not
advertise ADWS through the domain controller locator. Without `-Server` the
cmdlet takes `$PSDefaultParameterValues['*-AD*:Server']`, then the environment
variable `SAMBA_AD_SERVER`; with none of them it stops with the terminating
error `ActiveDirectoryCmdlet:SambaAD.ServerRequired` and contacts nothing:

```powershell
$PSDefaultParameterValues['*-AD*:Server'] = 'dc1.example.com'
$env:SAMBA_AD_SERVER = 'dc1.example.com'
```

As on Windows, `-Server host:port` selects the directory instance, not the ADWS
port: 389, the default, is the domain, 3268 the global catalog. The live test
exercises only the default.

The service principal asked for is `host/` followed by the name given to
`-Server`. A name other than the controller's own works only as far as
`krb5.conf` lets it: Kerberos may canonicalize an alias or an address it can
resolve in reverse. Use the DNS host name; `dns_canonicalize_hostname = false`
with `rdns = false` makes the given name authoritative.

What a cmdlet may read or write is decided by the server, not by the module.
The samba-adws release tried here, 1.0.2, runs requests as the caller: Samba
checks writes against the caller's token, but reads ignore attribute access
controls, so a user's ticket can read attributes the directory would refuse
that user over LDAP
([samba-adws#17](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-ADWS/issues/17)).

## Installing from the PowerShell Gallery

Every release since 0.3.0 is on the
[PowerShell Gallery](https://www.powershellgallery.com/packages/SambaAD):

```powershell
Install-Module SambaAD
Import-Module SambaAD
```

`Install-Module` copies one folder and nothing else.
`tools/build_gallery_module.sh` stages that folder, `SambaAD.psd1`, `SambaAD.dll`,
`en-US/SambaAD.dll-Help.xml`, `LICENSE` and `NOTICE`, building the module first when `build/module/SambaAD` holds none,
and writes it readable by everyone whatever the umask. A gallery cannot install
a Debian package, so `libgssapi-krb5-2` and `krb5-user` must be installed first,
which contract rule 7.2 requires anyway.

Use the package or the gallery on one system, not both. `Install-Module` declines
to install beside the package without `-Force`, and with it a user's own copy
shadows the package's. `-Scope AllUsers` would write through the package's link
into files dpkg owns.

## The standalone module

`Install-SambaAD.ps1`, at the repository root, installs Harden Box for Samba AD
as one standalone folder, `SambaAD`, holding `SambaAD.psd1`, `SambaAD.dll`, the
help, `LICENSE` and `NOTICE`, the same layout the gallery ships. It is a PowerShell script, so it runs
wherever PowerShell 7.4 or later does and needs neither `sh` nor a package
manager. It installs the module `tools/build_module.sh` left in
`build/module/SambaAD`, so build it first, or a folder staged earlier and given
with `-Source`:

| Scope | Linux | Windows |
|---|---|---|
| `AllUsers`, the default | `/usr/local/share/powershell/Modules/SambaAD` | `%ProgramFiles%\PowerShell\Modules\SambaAD` |
| `CurrentUser` | `~/.local/share/powershell/Modules/SambaAD` | `Documents\PowerShell\Modules\SambaAD` |

```powershell
sh tools/build_module.sh                        # once, in the checkout
sudo pwsh ./Install-SambaAD.ps1                 # every user of the machine
pwsh ./Install-SambaAD.ps1 -Scope CurrentUser
pwsh ./Install-SambaAD.ps1 -Destination ./dist  # stages dist/SambaAD, nothing else
pwsh ./Install-SambaAD.ps1 -Source ./dist/SambaAD -Scope CurrentUser
sudo pwsh ./Install-SambaAD.ps1 -Uninstall
```

`-Destination` names any parent directory, which is how the folder is staged to
be deployed by hand: `dist/SambaAD` in a module path is a complete installation,
loaded with `Import-Module SambaAD`. `-Source` installs such a staged folder
instead of the checkout's build, so the script and the folder are all another
machine needs; the machine that installs needs no .NET SDK. A folder copied by
hand must be root's and readable by everyone who loads it, directories 0755 and
files 0644, which a copy under a strict umask does not give.

The installation reaches no server. It does not look for a domain controller,
for the ADWS service or for a Kerberos ticket; those matter only when a cmdlet
runs. It imports the assembled folder in a fresh `pwsh` and asks for a read
with no server, which must stop with `SambaAD.ServerRequired`; any other answer
is a warning, and the module is installed all the same.

It assembles the module beside its final place, in `.SambaAD.new`, imports it
there, and only then gives it the module's name by renaming, the previous folder
leaving through `.SambaAD.old`. An installation that fails, or a module that
does not import, therefore leaves the previous one as it was, and a removal
never leaves half a module. For every user it writes directories 0755 and files
0644 whatever the umask, the directories it creates on the way included, so
every user can load the module; for one user, the directories leading to the
module follow the umask. `-Uninstall` removes the folder, what an interrupted
installation left beside it, and the module directories it leaves empty.

It refuses, and leaves as it is:

- a link where the module goes, which on Debian is the package's;
- a module under a version folder, which is what `Install-Module` and
  `Install-PSResource` install;
- a folder that is not a SambaAD module, and a `-Source` that does not hold
  both `SambaAD.psd1` and `SambaAD.dll`;
- a destination inside `-Source`;
- a path holding `*` or `?`, for the destination, the source or the checkout:
  PowerShell's file system cmdlets can read such a name as a pattern even where
  it is given as a literal path, and would then act on a sibling directory.

The all-users paths, the two working folders included, are declared in
`MODULE.yaml`. `-Scope CurrentUser` and `-Destination` write only under a
directory the caller owns or named, which a manifest of system paths cannot
list.

### On Windows

- Every all-users command, `-Uninstall` included, needs an elevated `pwsh`.
- The files are not signed. Under the default execution policy, `RemoteSigned`,
  a local copy runs; a copy downloaded from the internet has to be unblocked
  first, once reviewed, with `Get-ChildItem -Recurse | Unblock-File`; and
  `AllSigned` or `Restricted` refuse the installer. The installer checks the
  import under the policy a new session will have, not under one given to that
  run with `-ExecutionPolicy`.
- Where the Windows `ActiveDirectory` module is installed, SambaAD's cmdlets
  take the same names. Of two cmdlets with one name, the one imported last
  answers a bare `Get-ADUser`; `ActiveDirectory\Get-ADUser` and
  `SambaAD\Get-ADUser` reach each one. `-Scope CurrentUser`, or `-Destination`
  with an explicit `Import-Module`, keeps SambaAD to those who ask for it.
- On Windows, only the build and tests that contact no directory have run. The
  `windows` job of CI builds the module on `windows-latest` and runs
  `tests/test_cmdlet_surface.ps1`, `tests/test_help.ps1` and
  `tests/test_install.ps1` there, and it passes. Reading or writing a directory
  from Windows, through the WCF client and Windows' own Kerberos, has not been
  tried.

### One installation per system

Use one installation per system: the package, the standalone module or the
gallery's. Each refuses, or leaves and reports, what another put where the
module goes. When the package was installed over a standalone module,
`postinst` leaves it and names `Install-SambaAD.ps1 -Uninstall`; that removal
then names `dpkg-reconfigure samba-powershell`, which links the packaged module.
A copy installed for one user comes first on that user's `PSModulePath` and
hides the all-users one; the installer says so when it sees both.

| | Package | `Install-SambaAD.ps1` | Gallery |
|---|---|---|---|
| Module | `/usr/share/samba-powershell/Modules/SambaAD`, linked from `/usr/local/share/powershell/Modules/SambaAD` | `/usr/local/share/powershell/Modules/SambaAD`, or the scope or destination given | the user's or every user's module path, under a version folder |
| PowerShell, `libgssapi-krb5-2` | installed as dependencies | installed beforehand | installed beforehand |
| Systems | Debian | Linux and Windows; Windows untried | wherever PowerShell 7.4 runs; Windows untried |
| Update | `apt install` a newer package | run it from a newer checkout or staged folder | `Update-Module` |
| Removal | `apt purge samba-powershell` | `Install-SambaAD.ps1 -Uninstall` | `Uninstall-Module SambaAD` |

## Publishing a release

Pushing a version tag runs `.github/workflows/release.yml`, in this order: merge
to the default branch, then tag. It refuses a tag that disagrees with any version
in the tree, `debian/changelog`, `SambaAD.psd1`, `SambaAD.csproj` and
`MODULE.yaml`, builds and lints the package with `tests/package/ci_build.sh`,
adds it to the pool on the `gh-pages` branch, regenerates and signs the indexes
with `tools/apt_publish.sh`, verifies them with the public key alone, and pushes
the branch. A version already published keeps its bytes. It then installs
PowerShell and the .NET SDK, stages the module with
`tools/build_gallery_module.sh` and publishes it to the gallery with
`Publish-PSResource`.

It reads two secrets of the `release` environment, which belong to whoever owns
the archive and are never made by the workflow. That environment serves version
tags only and waits for the owner's approval of each job, so a writer of the
repository can neither read a key from a workflow of their own nor publish alone:

| Secret | What | How |
|---|---|---|
| `APT_SIGNING_KEY` | the private key that signs the archive; required | `sh tools/make_apt_signing_key.sh`, once the workflow is on the default branch, makes the environment and the key and starts the release |
| `PSGALLERY_API_KEY` | an API key of a gallery account, with the scope "Push new packages and package versions" and a glob pattern that matches `SambaAD`; without it the gallery is skipped with a notice | `gh secret set PSGALLERY_API_KEY --repo HardenSamba/Harden-Box-For-Samba-AD-Powershell --env release` |

The ecosystem's own archive is `hardensamba-apt`, whose pipeline has no origin
yet and calls choosing one a decision for its owner. This archive uses the layout
that repository decided, `pool/main/<initial>/<source>/`, without its two
channels, so moving the package there later changes the client's source line and
nothing else. GitHub Pages serves a site only from a public repository on the
organisation's plan, which is why this repository is public. Pages caps a site at
1 GB and caches for ten minutes, so a new version can take that long to appear.

The gallery answers `403` when the key is wrong or expired, or when its scope or
glob pattern does not cover `SambaAD`. Once the secret is replaced,
`gh run rerun <run> --failed --repo HardenSamba/Harden-Box-For-Samba-AD-Powershell`
publishes again. Only the failed jobs run, so the archive is left as it is.

The first release, 0.3.0, was tagged `v0.3.0` on 6 December 2026. The archive
published it that day and the gallery on 7 December.

## What CI checks

`.github/workflows/ci.yml` runs on every push to `main` and every pull request.
Each of its three jobs fails when any step fails.

The `module` job, in a `debian:stable` container, installs the .NET SDK and
PowerShell by the documented steps above, then:

1. runs `csharp/codegen/generate.py` and fails if the generated C#, manifest or
   help differs from what is committed, so `csharp/SambaAD/Generated/` cannot
   drift from `csharp/codegen/cmdlets.json`, nor the help from its pages;
2. builds the module with `tools/build_module.sh`;
3. runs `tests/test_cmdlet_surface.ps1`, `tests/test_filter.ps1`,
   `tests/test_sddl.ps1`, `tests/test_requests.ps1`, `tests/test_help.ps1` and
   `tests/test_install.ps1`.

The `windows` job, on `windows-latest`, installs the .NET 8 SDK, builds the
module and runs `tests/test_cmdlet_surface.ps1`, `tests/test_help.ps1` and
`tests/test_install.ps1`,
where the installer cases that need a POSIX file system or a redirected home
are skipped. It is the only job that builds, imports and installs the module on
Windows, and it passes. It reads and writes no directory.

The `package` job runs `debian:stable` containers in turn over the checkout, so
each test starts from a system that never saw a build tool, without passing
files between jobs. `tests/package/ci_build.sh`, in the first container, builds
and lints:

1. Microsoft's repository is added as above, and the build dependencies are
   installed from `debian/control` itself, with `apt-get build-dep`, so one
   missing there fails the build.
2. `tools/build_deb.sh` builds `samba-powershell_*_all.deb`, running the
   offline tests, and `tools/build_module.sh` leaves the module in
   `build/module/SambaAD` for the installation tests that follow.
3. lintian passes with `--fail-on error,warning`; the one tag justified below is
   suppressed by name, so any other warning fails the job until it is fixed or
   justified here.

`tests/package/ci_install.sh`, in a fresh container that holds only the built
package and the checkout:

1. PowerShell is installed by the documented steps above, and nothing else of
   the package's, so the checks can tell what the package itself added.
   `python3-yaml` is the one tool the checks themselves need.
2. `tests/test_package.sh deb` checks the package's `Depends`, which must name
   `powershell (>= 7.4)` and `libgssapi-krb5-2` and neither Python nor
   samba-adws. It installs the package under umask 077 and checks, in a fresh
   `pwsh` with no `Import-Module`, as root and as the unprivileged user `nobody`,
   that `Get-ADUser -<Tab>` completes `-Identity`, `-Server` and `-Properties`
   before anything loaded the module, that `Get-Command Get-ADUser` resolves to
   `SambaAD`, that `Get-Module -ListAvailable SambaAD` lists the module at the
   linked path, that `Get-Help Set-ADGroup -Examples` shows examples and the
   module holds its `NOTICE`, and that a read with no server stops with
   `SambaAD.ServerRequired`. It compares with `MODULE.yaml`, through
   `tests/package_paths.py`, both `dpkg -L` and every path the installation
   added to `/usr`, `/etc`, `/opt`, `/srv` and `/var`, so a maintainer script's
   writes and directories are checked too. It checks that
   `Install-SambaAD.ps1` refuses to install over the package's link, that
   `apt-get remove` removes the link, and that after `apt-get purge` the system
   holds nothing it did not hold before.
3. `tests/test_package.sh coexist` installs the package over a standalone
   module and checks the hand-over described above.
4. `tests/test_package.sh standalone` runs `Install-SambaAD.ps1` for every user
   under umask 077, twice, and makes the same checks as `deb`, as root and as
   `nobody`; it checks that `nobody` cannot remove the module and that
   `-Uninstall` restores the system.
5. `tests/test_install.ps1` checks the installer into throwaway directories,
   unprivileged: that a module which does not import never replaces one that
   does, that `-WhatIf` changes nothing, the refusals listed above, destinations
   whose names need quoting, and the installation for one user.
6. `tests/test_gallery.ps1` publishes the module to a throwaway local repository
   and installs it with `Install-PSResource` and with `Install-Module`, in a
   throwaway home, and runs a cmdlet from there.

`tests/package/test_apt_archive.sh`, in another fresh container with only
Microsoft's repository added, publishes the package into an archive signed
with a throwaway key, checks that apt refuses a tampered `InRelease`, installs
through apt alone, which proves the `Depends` are complete, and runs
`tests/package/check_module.ps1` on the result.

No CI job reaches a domain controller: none provisions one with samba-adws.
`tests/test_live.ps1` is run by hand against a real controller, as
`tests/README.md` describes.

What has run outside CI: in a Debian 13 container the package builds, passes
lintian and its offline tests, and the package, the standalone module and the
gallery layout install, work and remove as root and as `nobody`;
`tests/test_install.ps1` passes; and a run of `tests/test_live.ps1` against a lab controller running
Samba AD 4.22 and samba-adws 1.0.5 reported 115 of 115 checks passed, and one of
`tests/test_live_write.ps1` 88 of 88.

## lintian

lintian reports no error and no warning with the options CI uses, on Debian 13.
One tag is suppressed by name:

| Tag | Why it stays |
|---|---|
| `initial-upload-closes-no-bugs` | Debian asks a first upload to its archive to close an ITP bug. This package is published to the HardenSamba repository, not uploaded to Debian, so there is no ITP to close. |

## Not done yet

- 38 cmdlets read the directory and 96 write to it; `docs/cmdlets.md` lists
  them. The 6 others that a Samba controller can back are exported with the
  Windows module's parameters and raise `System.NotImplementedException` naming
  themselves; the 11 it cannot back raise `ADNotSupportedException` saying why;
  `OUT_OF_REACH` in `csharp/codegen/generate.py` lists them with the reason.
- No format data (`Format.ps1xml`) is shipped yet, so PowerShell's default rule
  picks each view: a list for an object of more than four properties.
- There is no `AD:` drive.
- `-Credential` has not been tested.
- No directory has been read or written from Windows: there, only the
  `windows` CI job runs, which builds the module and runs the cmdlet surface,
  help and installer tests. Against a directory, no PowerShell but 7.7 on Linux
  has run.
- The ticket also asks for argument completers for `-Identity`, `-Properties`
  and `-SearchBase`. Parameter names complete, which the package check covers;
  completing values does not yet, and is tracked in
  [#18](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell/issues/18).
