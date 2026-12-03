@{
    RootModule = 'SambaAD.dll'
    ModuleVersion = '0.3.0'
    GUID = 'c2b3a8f4-5d61-4c35-9a9e-6c2c8f0b7e11'
    Author = 'HardenSamba'
    CompanyName = 'HardenSamba'
    Copyright = 'HardenSamba Proprietary Software License 1.0'
    Description = 'Harden Box for Samba AD: the Active Directory cmdlets of the Windows module, for Samba AD, over Active Directory Web Services.'
    PowerShellVersion = '7.4'
    CompatiblePSEditions = @('Core')
    CmdletsToExport = @(
        'Get-ADComputer', 'Get-ADGroup', 'Get-ADObject', 'Get-ADOrganizationalUnit', 'Get-ADRootDSE', 'Get-ADUser'
    )
    FunctionsToExport = @()
    AliasesToExport = @()
    VariablesToExport = @()
    PrivateData = @{
        PSData = @{
            Tags = @('ActiveDirectory', 'Samba', 'ADWS', 'Linux', 'HardenBox')
            ProjectUri = 'https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell'
        }
    }
}
