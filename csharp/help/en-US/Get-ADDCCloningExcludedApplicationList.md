---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADDCCloningExcludedApplicationList.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-addccloningexcludedapplicationlist
---

# Get-ADDCCloningExcludedApplicationList

## SYNOPSIS

Gets a list of installed programs and services present on this domain controller that are not in the default or user defined inclusion list.

## DESCRIPTION

The **Get-ADDCCloningExcludedApplicationList** cmdlet searches the local domain controller for programs and services in the installed programs database, the services control manager that are not specified in the default and user defined inclusion list.
The applications in the resulting list can be added to the user defined exclusion list if they are determined to support cloning.
If the applications are not cloneable, they should be removed from the source domain controller before the clone media is created.
Any application that appears in cmdlet output and is not included in the user defined inclusion list will force cloning to fail.

Once you have granted a source virtualized domain controller permissions to be cloned, the **Get-ADDCCloningExcludedApplicationList** cmdlet should be run a first time with no additional parameters on the source virtualized domain controller to identify all programs or services that are to be evaluated for cloning.
Next, vet the returned list with your software vendors and remove any applications from the list that cannot be safely cloned.
Finally, you can run the **Get-ADDCCloningExcludedApplicationList** cmdlet again using the *GenerateXml* parameter set to create the CustomDCCloneAllowList.xml file.

The **Get-ADDCCloningExcludedApplicationList** cmdlet needs to be run before the **New-ADDCCloneConfigFile** cmdlet is used because if the **New-ADDCCloneConfigFile** cmdlet detects an excluded application, it will not create a DCCloneConfig.xml file.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Get-ADDCCloningExcludedApplicationList -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Get-ADDCCloningExcludedApplicationList cannot be carried out against a Samba domain controller: cloning a domain controller is a Windows Server virtualization feature.
```

A Samba domain controller cannot back **Get-ADDCCloningExcludedApplicationList**, because cloning a domain controller is a Windows Server virtualization feature. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. A Samba domain controller is added to the domain with `samba-tool domain join` instead of being cloned. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Force

Forces the command to run without asking for user confirmation.

### -GenerateXml

Indicates whether to create the CustomDCCloneAllowList.xml file and writes it in the location specified using the *Path* parameter.

### -Path

Specifies the folder path to use when creating the CustomDCCloneAllowList.xml file using the *GenerateXml* parameter.

## INPUTS

### None

## OUTPUTS

### ADEntity

## NOTES

## RELATED LINKS

- New-ADDCCloneConfigFile
