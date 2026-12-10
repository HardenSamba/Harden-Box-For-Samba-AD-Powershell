---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADFineGrainedPasswordPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adfinegrainedpasswordpolicy
---

# Remove-ADFineGrainedPasswordPolicy

## SYNOPSIS

Removes an Active Directory fine-grained password policy.

## DESCRIPTION

The **Remove-ADFineGrainedPasswordPolicy** cmdlet removes an Active Directory fine-grained password policy.

The *Identity* parameter specifies the Active Directory fine-grained password policy to remove.
You can identify a fine-grained password policy by its distinguished name or GUID.
You can also set the *Identity* parameter to a fine-grained password object variable, such as `$<localFineGrainedPasswordPolicyObject>`, or you can pass a fine-grained password policy object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADFineGrainedPasswordPolicy** cmdlet to retrieve a fine-grained password policy object and then pass the object through the pipeline operator to the **Remove-ADFineGrainedPasswordPolicy** cmdlet.

## EXAMPLES

### Example 1: Remove a fine-grained password policy object by name

```powershell
Remove-ADFineGrainedPasswordPolicy -Identity MyPolicy -Server dc1.fabrikam.com
```

This command removes the fine-grained password policy object named MyPolicy.

### Example 2: Remove a fine-grained password policy object by distinguished name

```powershell
Remove-ADFineGrainedPasswordPolicy -Identity 'CN=MyPolicy,CN=Password Settings Container,CN=System,DC=USER01,DC=COM' -Server dc1.user01.com
```

This command removes the fine-grained password policy object with DistinguishedName CN=MyPolicy,CN=Password Settings Container,CN=System,DC=USER01,DC=COM.

### Example 3: Remove fine-grained password policy objects that contains a specified string

```powershell
Get-ADFineGrainedPasswordPolicy -Filter "Name -like '*user*'" -Server dc1.fabrikam.com | Remove-ADFineGrainedPasswordPolicy -Server dc1.fabrikam.com
```

This command removes all fine-grained password policy objects that contain user in their names.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory fine-grained password policy object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name (distinguishedName)
- A GUID (objectGUID)
- A Name (name)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline operator or you can set this parameter to a fine-grained password policy object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADFineGrainedPasswordPolicy

A fine-grained password policy object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADFineGrainedPasswordPolicy
- New-ADFineGrainedPasswordPolicy
- Set-ADFineGrainedPasswordPolicy
