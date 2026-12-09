---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADPrincipalGroupMembership.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adprincipalgroupmembership
---

# Remove-ADPrincipalGroupMembership

## SYNOPSIS

Removes a member from one or more Active Directory groups.

## DESCRIPTION

The **Remove-ADPrincipalGroupMembership** cmdlet removes a user, group, computer, service account, or any other account object from one or more Active Directory groups.

The *Identity* parameter specifies the user, group, or computer to remove.
You can identify the user, group, or computer by its distinguished name, GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also specify a user, group, or computer object variable, such as `$<localGroupObject>`, or pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADUser** cmdlet to get a user object and then pass the object through the pipeline to the **Remove-ADPrincipalGroupMembership** cmdlet.
Similarly, you can use Get-ADGroup or Get-ADComputer to get group, service account, and computer objects to pass through the pipeline.

This cmdlet collects all of the user, computer, service account, and group objects from the pipeline, and then removes these objects from the specified group by using one Active Directory operation.

The *MemberOf* parameter specifies the groups that you want to remove the member from.
You can identify a group by its distinguished name, GUID, security identifier, or SAM account name.
You can also specify group object variable, such as `$<localGroupObject>`.
To specify more than one group, use a comma-separated list.
You cannot pass group objects through the pipeline to the MemberOf parameter.
To remove a member from groups that are passed through the pipeline, use Remove-ADGroupMember cmdlet.

## EXAMPLES

### Example 1: Remove a user from a group

```powershell
Remove-ADPrincipalGroupMembership -Identity "David Chew" -MemberOf "Administrators" -Server dc1.fabrikam.com
```

```output
Remove members from group
Do you want to remove all the specified member(s) from the specified group(s)?
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): Y
```

This command removes the user David Chew from the Administrators group.

### Example 2: Remove a user from a distinguished name group

```powershell
Get-ADUser -Identity "CN=Glen John,OU=UserAccounts,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com | Remove-ADPrincipalGroupMembership -MemberOf "CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

This command retrieves the user with the distinguished name CN=Glen John,OU=UserAccounts,DC=Fabrikam,DC=com and removes it from the group with the distinguished name CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com by using the pipeline operator.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory principal object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

### -MemberOf

Specifies the Active Directory groups to remove a user, computer, or group to as a member.
You can identify a group by providing one of the following values.
Note: The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

If you are specifying more than one group, use commas to separate the groups in the list.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADPrincipal

A principal object that represents user, computer, or group is received by the *Identity* parameter.
Derived types, such as the following are also received by this parameter.

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADGroup**

## OUTPUTS

### None or SambaAD.Management.ADPrincipal

Returns a principal object that represents the modified user, computer or group object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADGroupMember
- Add-ADPrincipalGroupMembership
- Get-ADComputer
- Get-ADGroup
- Get-ADGroupMember
- Get-ADPrincipalGroupMembership
- Get-ADServiceAccount
- Get-ADUser
- Remove-ADGroupMember
