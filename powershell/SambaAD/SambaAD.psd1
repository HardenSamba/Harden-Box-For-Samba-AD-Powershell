@{
    RootModule = 'SambaAD.psm1'
    ModuleVersion = '0.2.0'
    GUID = 'a63914b8-d92b-44ab-9ba6-5187c8395131'
    Author = 'HardenSamba'
    CompanyName = 'HardenSamba'
    Copyright = '(c) HardenSamba contributors'
    Description = 'Harden Box for Samba AD: Active Directory cmdlets for Samba AD, over Kerberos-authenticated LDAP. Needs Python 3.11 or later with python-ldap, on Debian the packages python3-ldap and libsasl2-modules-gssapi-mit.'
    PowerShellVersion = '7.4'
    CompatiblePSEditions = @('Core')
    FunctionsToExport = @('Get-ADUser', 'Get-ADComputer', 'Get-ADGroup', 'Get-ADObject')
    CmdletsToExport = @()
    VariablesToExport = @()
    AliasesToExport = @()
    FormatsToProcess = @('SambaAD.Format.ps1xml')
    PrivateData = @{
        PSData = @{
            Tags = @('HardenBox', 'ActiveDirectory', 'Samba', 'Kerberos', 'LDAP', 'Linux', 'PSEdition_Core')
            ProjectUri = 'https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell'
            LicenseUri = 'https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell/blob/main/LICENSE'
        }
    }
}
