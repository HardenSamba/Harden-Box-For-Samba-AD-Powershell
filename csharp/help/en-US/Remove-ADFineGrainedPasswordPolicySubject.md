---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADFineGrainedPasswordPolicySubject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adfinegrainedpasswordpolicysubject
---

# Remove-ADFineGrainedPasswordPolicySubject

## SYNOPSIS

Removes one or more users from a fine-grained password policy.

## DESCRIPTION

The **Remove-ADFineGrainedPasswordPolicySubject** cmdlet removes one or more global security groups and users from a fine-grained password policy.

The *Identity* parameter specifies the fine-grained password policy.
You can identify a fine-grained password policy by its distinguished name or GUID.
You can also set the *Identity* parameter to a fine-grained password policy object variable, such as `$<localFineGrainedPasswordPolicyObject>`, or pass a fine-grained password policy object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADFineGrainedPasswordPolicy** cmdlet to retrieve a fine-grained password policy object and then pass the object through the pipeline to the **Remove-ADFineGrainedPasswordPolicySubject** cmdlet.

The **Subjects** parameter specifies the users and groups to remove from the password policy.
You can identify a user or group by its distinguished name (DN), GUID, security identifier (SID), Security Account Manager (SAM) account name, or canonical name.
You can also specify user or group object variables, such as `$<localUserObject>`.
If you are specifying more than one user or group, use a comma-separated list.

## EXAMPLES

### Example 1: Remove a fine-grained password policy subject from multiple users

```powershell
Remove-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Subjects BobKe,KimAb -Server dc1.fabrikam.com
```

This command removes the fine-grained password policy subject named DlgtdAdminsPSO from the users with SAM account names BobKe and KimAb.

### Example 2: Remove fine-grained password policy subjects by name

```powershell
Get-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Server dc1.fabrikam.com | where {$_.Name -like "*Price"} | Remove-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Server dc1.fabrikam.com
```

This command removes any subjects that have names ending with Price from the name list on which the fine-grained password policy named DlgtdAdminsPSO applies.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory fine-grained password policy object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A name (name)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a fine-grained password policy object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Subjects

Specifies one or more users or groups.
To specify more than one user or group, use a comma-separated list.
You can identify a user or group by one of the following property values:

- Distinguished Name (DN)
- GUID (objectGUID)
- Security Identifier (objectSid)
- SAM Account Name (sAMAccountName)

Note: The identifier in parentheses is the LDAP display name for the attribute.

You can also provide objects to this parameter directly.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADFineGrainedPasswordPolicy

A fine-grained password policy object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADFineGrainedPasswordPolicy

Returns an object that represents the modified fine-grained password policy object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADFineGrainedPasswordPolicySubject
- Get-ADFineGrainedPasswordPolicySubject
