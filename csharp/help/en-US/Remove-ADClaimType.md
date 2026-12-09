---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADClaimType.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adclaimtype
---

# Remove-ADClaimType

## SYNOPSIS

Removes a claim type from Active Directory.

## DESCRIPTION

The **Remove-ADClaimType** cmdlet can be used to remove a claim type from Active Directory.

## EXAMPLES

### Example 1: Remove a claim type by name

```powershell
Remove-ADClaimType -Identity Title -Server dc1.fabrikam.com
```

This command removes the claim type with the name Title.

### Example 2: Get all disabled claim types and remove them

```powershell
Get-ADClaimType -Filter "Enabled -eq `$False" -Server dc1.fabrikam.com | Remove-ADClaimType -Server dc1.fabrikam.com
```

This command gets all the disabled claim types and remove them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Force

Forces the command to run without asking for user confirmation.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADClaimType

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADClaimType
- New-ADClaimType
- Set-ADClaimType
