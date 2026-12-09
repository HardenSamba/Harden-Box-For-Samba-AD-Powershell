---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADGroupMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adgroupmember
---

# Remove-ADGroupMember

## SYNOPSIS

Removes one or more members from an Active Directory group.

## DESCRIPTION

The **Remove-ADGroupMember** cmdlet removes one or more users, groups, service accounts, or computers from an Active Directory group.

The *Identity* parameter specifies the Active Directory group that contains the members to remove.
You can identify a group by its distinguished name, GUID, security identifier, or Security Account Manager (SAM) account name.
You can also specify a group object variable, such as `$<localGroupObject>`, or pass a group object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADGroup** cmdlet to retrieve a group object and then pass the object through the pipeline to the Remove-ADGroupMember cmdlet.

The *Members* parameter specifies the users, computers and groups to remove from the group specified by the *Identity* parameter.
You can identify a user, computer or group by its distinguished name, GUID, security identifier, or SAM account name.
You can also specify user, computer, and group object variables, such as `$<localUserObject>`.
If you are specifying more than one new member, use a comma-separated list.
You cannot pass user, computer, or group objects through the pipeline to this cmdlet.
To remove user, computer, or group objects from a group by using the pipeline, use the Remove-ADPrincipalGroupMembership cmdlet.

## EXAMPLES

### Example 1: Remove a member from a group

```powershell
Remove-ADGroupMember -Identity DocumentReaders -Members DavidChew -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Set" on Target "CN=DocumentReaders,CN=Users,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"):
```

This command removes the user with the SAM account name DavidChew from the group DocumentReaders.

### Example 2: Remove multiple members from a group

```powershell
Remove-ADGroupMember -Identity "DocumentReaders" -Members administrator,DavidChew -Server dc1.fabrikam.com
```

This command removes the users with SAM account name administrator and DavidChew from the group DocumentReaders.

### Example 3: Remove a distinguished user from a group

```powershell
Get-ADGroup -Identity "CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com | Remove-ADGroupMember -Members "CN=Glen John,OU=UserAccounts,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Set" on Target "CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"):
```

This command removes the user with the distinguished name CN=Glen John,OU=UserAccounts,DC=Fabrikam,DC=com from the group AccessControl, which it receives through the pipeline.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DisablePermissiveModify

Group membership updates use permissive modify by default. This suppresses an error when removing a member that is not member of the group.
When this parameter is used, an error "The specified account name is not a member of the group" is returned.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A Security Account Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Members

Specifies an array of user, group, and computer objects in a comma-separated list to remove from a group.
To identify each object, use one of the following property values.
Note: The identifier in parentheses is the LDAP display name.
The acceptable values for this parameter are:

- Distinguished name
- GUID (objectGUID)
- Security identifier (objectSid)
- SAM account name (sAMAccountName)

You can also provide objects to this parameter directly.

The following examples show how to specify this parameter.

This example specifies a user and group to remove by specifying the distinguished name and the SAM account name properties.

`-Members "CN=SaraDavis,CN=employees,CN=Users,DC=contoso,DC=com", "saradavisreports"`

This example specifies a user and a group object that are defined in the current Windows PowerShell session as input for the parameter.

`-Members $userObject, $GroupObject`

The objects specified for this parameter are processed as **SambaAD.Management.ADPrincipal** objects.
Derived types, such as the following, are also received by this parameter.

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADGroup**

You cannot pass objects through the pipeline to this parameter.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADGroup

A group object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADGroup

Returns the modified group object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADGroupMember
- Add-ADPrincipalGroupMembership
- Get-ADGroup
- Get-ADGroupMember
- Get-ADPrincipalGroupMembership
- Remove-ADPrincipalGroupMembership
