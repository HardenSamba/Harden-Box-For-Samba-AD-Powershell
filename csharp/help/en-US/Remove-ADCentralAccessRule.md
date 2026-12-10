---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADCentralAccessRule.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adcentralaccessrule
---

# Remove-ADCentralAccessRule

## SYNOPSIS

Removes a central access rule from Active Directory.

## DESCRIPTION

The **Remove-ADCentralAccessRule** cmdlet can be used to remove a central access rule from Active Directory.

## EXAMPLES

### Example 1: Remove a specific central access rule

```powershell
Remove-ADCentralAccessRule -Identity "Finance Documents Rule" -Server dc1.fabrikam.com
```

This command removes the specified central access rule, Finance Documents Rule.

### Example 2: Remove all central access rules using a filter

```powershell
Get-ADCentralAccessRule -Filter "ResourceCondition -like '*Department*'" -Server dc1.fabrikam.com | Remove-ADCentralAccessRule -Server dc1.fabrikam.com
```

This command removes the central access rules with Department in their resource conditions.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicyEntry

An Active Directory object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$false` when using this cmdlet.

## RELATED LINKS

- Get-ADCentralAccessRule
- New-ADCentralAccessRule
- Set-ADCentralAccessRule
