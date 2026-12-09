---
source: docset/winserver2025-ps/ActiveDirectory/New-ADCentralAccessRule.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adcentralaccessrule
---

# New-ADCentralAccessRule

## SYNOPSIS

Creates a central access rule in Active Directory.

## DESCRIPTION

The **New-ADCentralAccessRule** cmdlet creates a central access rule in Active Directory.

## EXAMPLES

### Example 1: Create a new named central access rule

```powershell
New-ADCentralAccessRule -Name "Finance Documents Rule" -Server dc1.fabrikam.com
```

This command creates a new central access rule named Finance Documents Rule.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -CurrentAcl

Specifies the currently effective access control list of the rule.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of an Active Directory object to use as a template for a new Active Directory object.

You can use an instance of an existing Active Directory object as a template or you can construct a new Active Directory object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing Active Directory object as a template for a new object.
To retrieve an instance of an existing Active Directory object, use a cmdlet such as **Get-ADObject**.
Then provide this object to the *Instance* parameter of the New-ADObject cmdlet to create a new Active Directory object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADObject** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the New-ADObject cmdlet to create the new Active Directory object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProposedAcl

This parameter specifies the proposed accessed control list of the rule.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -ResourceCondition

This parameter specifies the resource condition of the rule.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessRule

An Active Directory object that is a template for the new object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessRule

Returns the new central access rule object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADCentralAccessRule
- Remove-ADCentralAccessRule
- Set-ADCentralAccessRule
