---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADResourceProperty.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adresourceproperty
---

# Remove-ADResourceProperty

## SYNOPSIS

Removes a resource property from Active Directory.

## DESCRIPTION

The **Remove-ADResourceProperty** cmdlet removes a resource property from Active Directory.

## EXAMPLES

### Example 1: Remove a resource property

```powershell
Remove-ADResourceProperty -Identity "Country" -Server dc1.fabrikam.com
```

This command removes the specified resource property.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the resource property.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADResourceProperty

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADResourceProperty
- New-ADResourceProperty
- Set-ADResourceProperty
