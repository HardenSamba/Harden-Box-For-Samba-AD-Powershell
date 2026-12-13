Debian packaging of samba-powershell, the SambaAD PowerShell module of Harden
Box for Samba AD. The source and binary package are both `samba-powershell`;
the module it installs imports as `SambaAD`.

The package is `Architecture: all`: the module is compiled IL, `SambaAD.dll`,
and its manifest, `SambaAD.psd1`, the same on every architecture.

- `control`: `Build-Depends: debhelper-compat (= 13), dotnet-sdk-8.0,
  powershell <!nocheck>`; `Depends: powershell (>= 7.4), libgssapi-krb5-2`;
  `Recommends: krb5-user`. `dotnet-sdk-8.0` and `powershell` come from
  Microsoft's APT repository, not from Debian.
- `rules`: builds the module with `tools/build_module.sh`, which downloads the
  reference packages it compiles against from nuget.org, installs the two files
  into `/usr/share/samba-powershell/Modules/SambaAD/`, and runs
  `tests/test_cmdlet_surface.ps1`, `tests/test_filter.ps1`,
  `tests/test_sddl.ps1`, `tests/test_requests.ps1` and `tests/test_help.ps1`
  when `pwsh` is present and `nocheck` is not set.
- `samba-powershell.postinst`: links
  `/usr/local/share/powershell/Modules/SambaAD` to the installed module, the
  all-users module path every `pwsh` searches. This is a deliberate exception
  to Debian Policy 9.1.2. Anything else already at that path is left and
  reported.
- `samba-powershell.postrm`: removes that link on remove and purge while it is
  still the package's, and the directories leading to it when empty.

Build with `sh tools/build_deb.sh`, which leaves the package in `dist/`.
`docs/packaging.md` records the requirements, the reason for the link, what
lintian reports and what CI checks.
