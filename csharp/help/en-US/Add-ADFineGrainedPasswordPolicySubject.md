---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADFineGrainedPasswordPolicySubject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adfinegrainedpasswordpolicysubject
---

# Add-ADFineGrainedPasswordPolicySubject

## SYNOPSIS

Applies a fine-grained password policy to one more users and groups.

## DESCRIPTION

The `Add-ADFineGrainedPasswordPolicySubject` cmdlet applies a fine-grained password policy to one or
more global security groups and users.

The **Identity** parameter specifies the fine-grained password policy to apply. You can identify a
fine-grained password policy by its distinguished name, GUID or name. You can also set the
**Identity** parameter to a fine-grained password policy object variable, such as
`$<localPasswordPolicyObject>`, or pass a fine-grained password policy object through the pipeline
operator to the **Identity** parameter. For example, you can use the
`Get-ADFineGrainedPasswordPolicy` cmdlet to get a fine-grained password policy object and then pass
the object through the pipeline operator to the `Add-ADFineGrainedPasswordPolicySubject` cmdlet.

The **Subjects** parameter specifies the users and global security groups. You can identify a user
or global security group by its distinguished name (DN), GUID, security identifier (SID), or
Security Account Manager (SAM) account name. You can also specify user and global security group
object variables, such as `$<localUserObject>`. If you are specifying more than one user or group,
use a comma-separated list. To pass user and global security group objects through the pipeline to
the **Subjects** parameter, use the `Get-ADUser` or the `Get-ADGroup` cmdlets to retrieve the user
or group objects, and then pass these objects through the pipeline operator to the
`Add-ADFineGrainedPasswordPolicySubject` cmdlet.

## EXAMPLES

### Example 1: Apply a policy to a group

```powershell
Add-ADFineGrainedPasswordPolicySubject -Identity DomainUsersPSO -Subjects 'Domain Users' -Server dc1.fabrikam.com
```

This command applies the fine-grained password policy named `DomainUsersPSO` to the `Domain Users`
global security group.

### Example 2: Apply a policy to users

```powershell
Add-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Subjects BobKe, KimAb -Server dc1.fabrikam.com
```

This command applies the fine-grained password policy named `DlgtdAdminsPSO` to users with the SAM
account names `BobKe` and `KimAb`.

### Example 3: Apply a policy to another group

```powershell
Add-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Subjects DlgtdAdminGroup -Server dc1.fabrikam.com
```

This command applies the fine-grained password policy named `DlgtdAdminsPSO` to the group
`DlgtdAdminGroup`.

### Example 4: Apply a policy to users found with a filter

```powershell
Get-ADUser -Filter "lastname -eq 'Fuller'" -Server dc1.fabrikam.com |
    Add-ADFineGrainedPasswordPolicySubject -Identity DlgtdAdminsPSO -Server dc1.fabrikam.com
```

This command applies the fine-grained password policy named `DlgtdAdminsPSO` to any users whose last
name is `Fuller`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory fine-grained password policy object by providing one of the following
property values. The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP)
display name for the attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A name (name)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a
fine-grained password policy object instance.

### -PassThru

Returns an object representing the item with which you are working. By default, this cmdlet does
not generate any output.

### -Subjects

Specifies one or more users or groups. To specify more than one user or group, use a
comma-separated list. You can identify a user or group by one of the following property values:

- Distinguished name (DN)
- GUID (**objectGUID**)
- Security Identifier (**objectSid**)
- SAM account name (**sAMAccountName**)

Note: The identifier in parentheses is the LDAP display name for the attribute.

You can also provide objects to this parameter directly.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADFineGrainedPasswordPolicy

A fine-grained password policy object is received by the **Identity** parameter.

### SambaAD.Management.ADPrincipal

One or more principal objects that represent users and security group objects are received by the
**Subjects** parameter. Derived principal types, such as the following, are also accepted by the
**Subjects** parameter:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**

## OUTPUTS

### None

### SambaAD.Management.ADFineGrainedPasswordPolicy

Returns the modified fine-grained password policy object when the **PassThru** parameter is
specified. By default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADFineGrainedPasswordPolicySubject
- Remove-ADFineGrainedPasswordPolicySubject
