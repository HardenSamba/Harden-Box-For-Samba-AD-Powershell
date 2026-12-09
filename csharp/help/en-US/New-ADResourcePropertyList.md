---
source: docset/winserver2025-ps/ActiveDirectory/New-ADResourcePropertyList.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adresourcepropertylist
---

# New-ADResourcePropertyList

## SYNOPSIS

Creates a resource property list in Active Directory.

## DESCRIPTION

The **New-ADResourcePropertyList** cmdlet creates a resource property list in Active Directory.

## EXAMPLES

### Example 1: Create a resource property list

```powershell
New-ADResourcePropertyList -Name "Corporate Resource Property List" -Server dc1.fabrikam.com
```

This command creates a new resource property list named Corporate Resource Property List.

### Example 2: Create a resource property list and specify a description

```powershell
New-ADResourcePropertyList -Name "Corporate Resource Property List" -Description "For corporate documents." -Server dc1.fabrikam.com
```

This command creates a new resource property list named Corporate Resource Property List with the description For corporate documents.

### Example 3: Create a resource property list with values from an existing resource property list

```powershell
Get-ADResourcePropertyList -Identity "Corporate Resource Property List" -Server dc1.fabrikam.com | New-ADResourcePropertyList -Name "Finance Resource Property List" -Server dc1.fabrikam.com
```

This command creates a new resource property list using the property values from Corporate Resource Property List.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP Display Name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of an resource property list object to use as a template for a new resource property list object.

You can use an instance of an existing resource property list object as a template or you can construct a new resource property list object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing resource property list object as a template for a new object.
To retrieve an instance of an existing resource property list object, use a cmdlet such as **Get-ADResourcePropertyList**.
Then provide this object to the Instance parameter of the **New-ADResourcePropertyList** cmdlet to create a new resource property list object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADResourcePropertyList** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the Instance parameter of the **New-ADResourcePropertyList** cmdlet to create the new resource property list object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory object.
The LDAP Display Name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADResourcePropertyList

## OUTPUTS

### None or SambaAD.Management.ADResourcePropertyList

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADResourcePropertyList
- Remove-ADResourcePropertyList
- Set-ADResourcePropertyList
