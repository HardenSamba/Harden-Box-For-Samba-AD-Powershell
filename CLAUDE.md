# samba-powershell: project instructions

## 1. What this repository is

Harden Box for Samba AD, the `SambaAD` PowerShell module: the cmdlets of
Microsoft's `ActiveDirectory` module on Linux, so a Samba domain can be
administered from a terminal without a Windows workstation.

The owner's requirement is that it behaves exactly like the Windows module: the
same 151 cmdlets, with the same parameter sets, parameters, objects and errors.
It is a compiled binary module, C# for .NET 8, that talks to the Active
Directory Web Services (ADWS, TCP 9389) of the domain controller, served by
samba-adws, through the WCF net.tcp client that PowerShell 7 ships, with
Kerberos from the caller's ticket.

It is one module of the HardenSamba ecosystem. It installs and runs on a plain
Debian system; it must never require the HardenSamba image.

## 2. Read first

1. The [module contract](https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication/blob/38518f4332f589700ff21bf0a2b7d97b769e7557/CONTRACT.md)
   is normative. Everything below only restates parts of it.
2. `MODULE.yaml` declares what this module needs and what it touches. Anything
   not declared there must not be written.
3. `csharp/codegen/cmdlets.json` is the inventory of the Windows module's
   cmdlets and parameters, from Microsoft Learn. It defines the surface.

## 3. Boundaries

In scope:
- The cmdlet surface of the Windows `ActiveDirectory` module, over ADWS
- The objects, default property sets and errors of that module
- Shell integration and tab completion

Out of scope:
- Reimplementing Kerberos, which comes from the system libraries through .NET
- The ADWS server itself, which belongs to samba-adws

Declared module dependency: `samba-adws`, on the domain controller. The
cmdlets speak ADWS and nothing else; the machine that runs them needs nothing
of samba-adws, and the Debian package does not depend on it.

## 4. Non-negotiable rules

- C# for `net8.0`, compiled against the PowerShell 7.4 and WCF 6.2 reference
  packages. The module uses the WCF client that `pwsh` ships and ships no
  runtime dependency of its own: the module is `SambaAD.psd1` and `SambaAD.dll`,
  with its help in `en-US/` and `NOTICE`.
- `csharp/SambaAD/Generated/` and `csharp/module/en-US/SambaAD.dll-Help.xml`
  are written only by `csharp/codegen/generate.py`, which runs `helpgen.py`.
  Change `cmdlets.json`, the help pages in `csharp/help/en-US/` or the
  generators and run it; never edit the output by hand.
- The help is adapted from Microsoft's documentation, under CC BY 4.0 for the
  text and MIT for the code of the examples: keep the attribution in `NOTICE`
  and in every cmdlet's help, and keep every example to what the cmdlet and
  Samba do, with `-Server`.
- Parameter parity with the Windows module is checked by
  `tests/test_cmdlet_surface.ps1`: every cmdlet, parameter set, name, type,
  mandatory flag, position, pipeline binding and alias.
- Every cmdlet has `-Server`, because a stock Samba controller does not
  advertise ADWS through the locator. Sources in order: `-Server`,
  `$PSDefaultParameterValues['*-AD*:Server']`, `SAMBA_AD_SERVER`; with none,
  the terminating error `ActiveDirectoryCmdlet:SambaAD.ServerRequired`, and
  nothing contacted. The module does not look for a controller by itself.
- A cmdlet not implemented yet raises `System.NotImplementedException` naming
  itself; one a Samba controller cannot back raises `ADNotSupportedException`
  saying why. Never return nothing, or something plausible, in their place.
  Authentication policies and silos, claim types, resource properties and
  central access policies exist in the Samba 4.22 schema: they are not
  unsupported.
- Do not invent Active Directory attributes, classes or object identifiers. A
  Windows controller refuses to replicate with a divergent schema.
- Everything in English: code, identifiers, comments, documentation, commits.
  Verbatim client error messages keep their original language.
- Ground protocol work in the published specifications. Never derive from
  disassembled or otherwise obscure sources, and never mirror the internal
  naming of a proprietary implementation.

<!-- modulekit: allow-provenance-marker -->

## 5. Quality gates

- `tools/build_module.sh` builds with warnings as errors.
- The offline tests pass: `tests/test_cmdlet_surface.ps1`,
  `tests/test_filter.ps1`, `tests/test_help.ps1` and `tests/test_install.ps1`.
- `python3 csharp/codegen/generate.py` leaves `csharp/SambaAD/Generated/`,
  `csharp/module/SambaAD.psd1` and `csharp/module/en-US/` unchanged.
- `modulekit validate .` passes, where modulekit is available.
- Tests run on plain Debian in CI, never on a HardenSamba image.

## 6. Deliverables

- Debian packaging under `debian/`, producing an installable package.
- `Install-SambaAD.ps1`, the manual installation path for a system without the
  package archive, on Linux or Windows.
- Documentation in `README.md` and `docs/`, kept current with every behaviour
  change.
