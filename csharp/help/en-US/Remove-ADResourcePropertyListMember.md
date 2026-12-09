---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADResourcePropertyListMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adresourcepropertylistmember
---

# Remove-ADResourcePropertyListMember

## SYNOPSIS

Removes one or more resource properties from a resource property list in Active Directory.

## DESCRIPTION

The **Remove-ADResourcePropertyListMember** cmdlet can be used to remove one or more resource properties from a resource property list in Active Directory.

## EXAMPLES

### Example 1: Remove a specified resource property list member

```powershell
Remove-ADResourcePropertyListMember -Identity "Global Resource Property List" -Members Country -Server dc1.fabrikam.com
```

This command removes the resource property specified as a list member, Country, from the specified resource property list, Global Resource Property List.

### Example 2: Remove multiple resource property list members

```powershell
Remove-ADResourcePropertyListMember -Identity "Corporate Resource Property List" -Members Department,Country -Server dc1.fabrikam.com
```

This command removes the resource properties named Department and Country from the resource property list, Corporate Resource Property List.

### Example 3: Remove specified members from a filtered resource property list

```powershell
Get-ADResourcePropertyList -Filter "Name -like 'Corporate*'" -Server dc1.fabrikam.com | Remove-ADResourcePropertyListMember -Members Department,Country -Server dc1.fabrikam.com
```

This command gets the resource property lists that have a name that begins with Corporate and then pipes it to **Remove-ADResourcePropertyListMember**, which then removes the resource properties with the name Department and Country from it.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Members

Specifies an array of **ADResourceProperty** objects in a comma-separated list to add to a resource property list.
To identify each object, use one of the following property values:

- Name
- Distinguished name
- GUID (objectGUID)

Note: The identifier in parentheses is the LDAP display name.

You can also provide objects to this parameter directly.

You cannot pass objects through the pipeline to this parameter.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADResourcePropertyList

An **ADResourcePropertyList** object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADResourcePropertyList

Returns the modified **ADResourcePropertyList** object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADResourcePropertyListMember
