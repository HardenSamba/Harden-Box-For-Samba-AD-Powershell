---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADCentralAccessPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adcentralaccesspolicy
---

# Remove-ADCentralAccessPolicy

## SYNOPSIS

Removes a central access policy from Active Directory.

## DESCRIPTION

The **Remove-ADCentralAccessPolicy** cmdlet can be used to remove a central access policy from Active Directory.

## EXAMPLES

### Example 1: Remove a central access policy by name

```powershell
Remove-ADCentralAccessPolicy -Identity "Finance Policy" -Server dc1.fabrikam.com
```

This command removes the central access policy named Finance Policy.

### Example 2: Remove all central access policies using a filter

```powershell
Get-ADCentralAccessPolicy -Filter 'Name -Like "Finance*"' -Server dc1.fabrikam.com | Remove-ADCentralAccessPolicy -Server dc1.fabrikam.com
```

This command gets all resource property lists whose name starts with Finance and then remove them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A Security Identifier (objectSid)
- A SAM Account Name (sAMAccountName)

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An Active Directory object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADCentralAccessPolicy
- New-ADCentralAccessPolicy
- Set-ADCentralAccessPolicy
