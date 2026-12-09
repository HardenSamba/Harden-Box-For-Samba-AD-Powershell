---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADCentralAccessPolicyMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adcentralaccesspolicymember
---

# Remove-ADCentralAccessPolicyMember

## SYNOPSIS

Removes central access rules from a central access policy in Active Directory.

## DESCRIPTION

The **Remove-ADCentralAccessPolicyMember** cmdlet removes central access rules from a central access policy in Active Directory.

## EXAMPLES

### Example 1: Remove a resource property from a central access policy

```powershell
Remove-ADCentralAccessPolicyMember -Identity "Finance Policy" -Members "Finance Documents Rule" -Server dc1.fabrikam.com
```

This command removes the resource property named Finance Documents Rule from the central access policy named Finance Policy.

### Example 2: Remove central access rules from a central access policy

```powershell
Remove-ADCentralAccessPolicyMember -Identity "Finance Policy" -Members "Finance Documents Rule","Corporate Documents Rule" -Server dc1.fabrikam.com
```

This command removes the central access rules named Finance Documents Rule and Corporate Documents Rule from the central access policy Finance Policy.

### Example 3: Get central access policies using a filter then remove specified central access rules from those policies

```powershell
Get-ADCentralAccessPolicy -Filter "Name -like 'Corporate*'" -Server dc1.fabrikam.com | Remove-ADCentralAccessPolicyMember -Members "Finance Documents Rule","Corporate Documents Rule" -Server dc1.fabrikam.com
```

This command gets the central access policies that begin with Corporate in its name, and then pipes that result to the **Remove-ADCentralAccessPolicyMember**, which then removes the central access rules named Finance Documents Rule and Corporate Documents Rule from the policies.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol  (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Members

Specifies a set of central access rule (CAR) objects in a comma-separated list to add to a central access policy.

To identify each object, use one of the following property values:

- Name
- A distinguished name
- GUID (objectGUID)

Note: The identifier in parentheses is the LDAP display name.

You can also provide objects to this parameter directly.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An **ADCentralAccessPolicy** object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

This cmdlet returns the modified **ADCentralAccessPolicy** object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADCentralAccessPolicyMember
