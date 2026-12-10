---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADPrincipalGroupMembership.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adprincipalgroupmembership
---

# Add-ADPrincipalGroupMembership

## SYNOPSIS

Adds a member to one or more Active Directory groups.

## DESCRIPTION

The `Add-ADPrincipalGroupMembership` cmdlet adds a user, group, service account, or computer as a
new member to one or more Active Directory groups.

The **Identity** parameter specifies the new user, computer, or group to add. You can identify the
user, group, or computer by its distinguished name, GUID, security identifier (SID), or Security
Account Manager (SAM) account name. You can also specify a user, group, or computer object variable,
such as `$<localGroupObject>`, or pass an object through the pipeline to the **Identity** parameter.
For example, you can use the `Get-ADGroup` cmdlet to get a group object and then pass the object
through the pipeline to the `Add-ADPrincipalGroupMembership` cmdlet. Similarly, you can use
`Get-ADUser` or `Get-ADComputer` to get user and computer objects to pass through the pipeline.

This cmdlet collects all of the user, computer and group objects from the pipeline, and then adds
these objects to the specified group by using one Active Directory operation.

The **MemberOf** parameter specifies the groups that receive the new member. You can identify a
group by its distinguished name, GUID, SID, or SAM account name. You can also specify group object
variable, such as `$<localGroupObject>`. To specify more than one group, use a comma-separated list.
You cannot pass group objects through the pipeline to the **MemberOf** parameter. To add to a group
by passing the group through the pipeline, use the **Add-ADGroupMember** cmdlet.

## EXAMPLES

### Example 1: Add a member to a group

```powershell
Add-ADPrincipalGroupMembership -Identity SQLAdmin1 -MemberOf DlgtdAdminsPSOGroup -Server dc1.fabrikam.com
```

This command adds the user with SAM account name `SQLAdmin1` to the group `DlgtdAdminsPSOGroup`.

### Example 2: Add filtered users to a group

```powershell
Get-ADUser -Filter 'Name -like "*SvcAccount*"' -Server dc1.fabrikam.com |
    Add-ADPrincipalGroupMembership -MemberOf SvcAccPSOGroup -Server dc1.fabrikam.com
```

This command gets all users with `SvcAccount` in their name and adds them to the group
`SvcAccPSOGroup`.

### Example 3: Add filtered users to a distinguished name group

```powershell
$params = @{
    Server = 'dc1.fabrikam.com'
    SearchBase = 'OU=UserAccounts,DC=Fabrikam,DC=com'
    Filter = "Title -eq 'Account Lead' -and Office -eq 'Branch1'"
}
Get-ADUser @params |
    Add-ADPrincipalGroupMembership -MemberOf "CN=AccountLeads,OU=AccountDeptOU,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

This command adds all employees in `Branch1` under `OU=UserAccounts,DC=Fabrikam,DC=com` whose title is
`Account Lead` to the group with the distinguished name `CN=AccountLeads,OU=AccountDeptOU,DC=Fabrikam,DC=com`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory principal object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute. The acceptable values for
this parameter are:

- Distinguished name
- GUID (**objectGUID**)
- Security identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

This example shows how to set the parameter to a distinguished name.

`-Identity  "CN=saradavis,CN=Users,DC=corp,DC=contoso,DC=com"`

This example shows how to set this parameter to a principal object instance named principalInstance.

`-Identity $principalInstance`

### -MemberOf

Specifies the Active Directory groups to add a user, computer, or group to as a member. You can
identify a group by providing one of the following values. Note: The identifier in parentheses is
the LDAP display name for the attribute. The acceptable values for this parameter are:

- Distinguished name
- GUID (**objectGUID**)
- Security identifier (**objectSid**)
- Security Account Manager (SAM) account name (**sAMAccountName**)

If you are specifying more than one group, use commas to separate the groups in the list.

The following example shows how to specify this parameter by using SAM account name values.

`-MemberOf "SaraDavisGroup", "JohnSmithGroup"`

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADPrincipal

A principal object (**SambaAD.Management.ADPrincipal**) that represents a user,
computer or group is received by the Identity parameter. Derived types, such as the following are
also received by this parameter.

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADGroup**

## OUTPUTS

### None or SambaAD.Management.ADPrincipal

Returns a principal object that represents the modified user, computer or group object when the
**PassThru** parameter is specified. By default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Add-ADGroupMember
- Get-ADComputer
- Get-ADGroup
- Get-ADGroupMember
- Get-ADPrincipalGroupMembership
- Get-ADUser
- Remove-ADGroupMember
- Remove-ADPrincipalGroupMembership
