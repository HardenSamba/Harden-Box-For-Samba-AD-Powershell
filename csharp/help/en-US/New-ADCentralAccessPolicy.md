---
source: docset/winserver2025-ps/ActiveDirectory/New-ADCentralAccessPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adcentralaccesspolicy
---

# New-ADCentralAccessPolicy

## SYNOPSIS

Creates a new central access policy in Active Directory containing a set of central access rules.

## DESCRIPTION

The **New-ADCentralAccessPolicy** cmdlet creates a new central access policy in Active Directory.
A central access policy in Active Directory contains a set of central access rules.

## EXAMPLES

### Example 1: Create a central access policy and add a rule to it

```powershell
New-ADCentralAccessPolicy -Name "Finance Policy" -Server dc1.fabrikam.com
Add-ADCentralAccessPolicyMember -Identity "Finance Policy" -Members "Finance Documents Rule" -Server dc1.fabrikam.com
```

This example creates a central access policy named Finance Policy, and then adds the central access rule named Finance Documents Rule to it.
**Set-ADCentralAccessRule** gives a rule its resource condition and its permissions.

### Example 2: Create a central access policy using properties from an existing Active Directory object

```powershell
Get-ADCentralAccessPolicy -Identity "Finance Policy" -Server dc1.fabrikam.com | New-ADCentralAccessPolicy -Name "Human Resources Policy" -Description "For the Human Resources Department." -Server dc1.fabrikam.com
```

This command creates a central access policy named Human Resources Policy using the property values from Finance Policy, and set the description to For the Human Resources Department.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of an Active Directory object to use as a template for a new Active Directory object.

You can use an instance of an existing Active Directory object as a template or you can construct a new Active Directory object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing Active Directory object as a template for a new object.
To retrieve an instance of an existing Active Directory object, use a cmdlet such as **Get-ADObject**.
Then provide this object to the Instance parameter of the New-ADObject cmdlet to create a new Active Directory object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADObject** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADObject** cmdlet to create the new Active Directory object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An Active Directory object that is a template for the new object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

Returns the new central access policy object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADCentralAccessPolicy
- Remove-ADCentralAccessPolicy
- Set-ADCentralAccessPolicy
