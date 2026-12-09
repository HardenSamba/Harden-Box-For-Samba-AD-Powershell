---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADResourcePropertyList.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adresourcepropertylist
---

# Remove-ADResourcePropertyList

## SYNOPSIS

Removes one or more resource property lists from Active Directory.

## DESCRIPTION

The **Remove-ADResourcePropertyList** cmdlet removes one or more resource property lists from Active Directory.

## EXAMPLES

### Example 1: Remove a specified resource property list

```powershell
Remove-ADResourcePropertyList -Identity "Corporate Resource Property List" -Server dc1.fabrikam.com
```

This command removes the resource property list named Corporate Resource Property List.

### Example 2: Remove a filtered list of resource property lists

```powershell
Get-ADResourcePropertyList -Filter 'Name -Like "Branch*"' -Server dc1.fabrikam.com | Remove-ADResourcePropertyList -Server dc1.fabrikam.com
```

This command gets all resource property lists whose name starts with Branch and then removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the resource property.The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADResourcePropertyList

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADResourcePropertyList
- New-ADResourcePropertyList
- Set-ADResourcePropertyList
