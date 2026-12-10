---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADClaimTransformPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adclaimtransformpolicy
---

# Remove-ADClaimTransformPolicy

## SYNOPSIS

Removes a claim transformation policy object from Active Directory.

## DESCRIPTION

The **Remove-ADClaimTransformPolicy** cmdlet can be used to remove a claim transformation policy object from Active Directory.

## EXAMPLES

### Example 1: Remove a claims transformation policy by name

```powershell
Remove-ADClaimTransformPolicy -Identity DenyAllPolicy -Server dc1.fabrikam.com
```

This command removes the claims transformation policy with the name DenyAllPolicy.

### Example 2: Get all claims transformation policies using a filter then remove them

```powershell
Get-ADClaimTransformPolicy -Filter "Description -eq 'For testing only.'" -Server dc1.fabrikam.com | Remove-ADClaimTransformPolicy -Server dc1.fabrikam.com
```

This command gets all claims transformation policies that were marked in their description as for testing only and removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADClaimTransformPolicy

A claim transform policy object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADClaimTransformPolicy
- New-ADClaimTransformPolicy
- Set-ADClaimTransformPolicy
