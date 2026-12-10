---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADGroupMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adgroupmember
---

# Add-ADGroupMember

## SYNOPSIS

Adds one or more members to an Active Directory group.

## DESCRIPTION

The `Add-ADGroupMember` cmdlet adds one or more users, groups, service accounts, or computers as
new members of an Active Directory group.

The **Identity** parameter specifies the Active Directory group that receives the new members. You
can identify a group by its distinguished name, GUID, security identifier, or Security Account
Manager (SAM) account name. You can also specify group object variable, such as
`$<localGroupObject>`, or pass a group object through the pipeline to the **Identity** parameter.
For example, you can use the `Get-ADGroup` cmdlet to get a group object and then pass the object
through the pipeline to the `Add-ADGroupMember` cmdlet.

The **Members** parameter specifies the new members to add to a group. You can identify a new member
by its distinguished name, GUID, security identifier, or SAM account name. You can also specify
user, computer, and group object variables, such as `$<localUserObject>`. If you are specifying more
than one new member, use a comma-separated list. You cannot pass user, computer, or group objects
through the pipeline to this cmdlet. To add user, computer, or group objects to a group by using the
pipeline, use the `Add-ADPrincipalGroupMembership` cmdlet.

## EXAMPLES

### Example 1: Add users to a group

```powershell
Add-ADGroupMember -Identity SvcAccPSOGroup -Members SQL01, SQL02 -Server dc1.fabrikam.com
```

This command adds the user accounts with the SAM account names `SQL01` and `SQL02` to the group
`SvcAccPSOGroup`.

### Example 2: Add a user to a group found with a filter

```powershell
$params = @{
    Server = 'dc1.fabrikam.com'
    SearchBase = 'OU=AccountDeptOU,DC=Fabrikam,DC=com'
    Filter = "name -like 'AccountLeads'"
}
Get-ADGroup @params |
    Add-ADGroupMember -Members 'CN=PattiFuller,OU=AccountDeptOU,DC=Fabrikam,DC=com' -Server dc1.fabrikam.com
```

This command gets the group named `AccountLeads` from the organizational unit
`OU=AccountDeptOU,DC=Fabrikam,DC=com`, and then pipes it to `Add-ADGroupMember`, which adds the
user account with the distinguished name `CN=PattiFuller,OU=AccountDeptOU,DC=Fabrikam,DC=com` to it.
Each command names the domain controller: a pipeline does not carry *Server* from one command to the next.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DisablePermissiveModify

Group membership updates use permissive modify by default. This suppresses an error when adding a
member that is already member of the group. When this parameter is used, an error "The specified
account name is already a member of the group" is returned.

This parameter is available in Windows Server 2019 with the September 2020 Updates.

### -Identity

Specifies an Active Directory group object by providing one of the following values. The identifier
in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- Security Accounts Manager account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

### -MemberTimeToLive

Specifies a Time to Live (TTL) for the new group members.

### -Members

Specifies an array of user, group, and computer objects in a comma-separated list to add to a group.
To identify each object, use one of the following property values. The identifier in parentheses is
the LDAP display name. The acceptable values for this parameter are:

- Distinguished name
- GUID (**objectGUID**)
- Security identifier (**objectSid**)
- SAM account name (**sAMAccountName**)

You can also provide objects to this parameter directly.

The following examples show how to specify this parameter.

This example specifies a user and group to add by specifying the distinguished name and the SAM
account name properties.

`-Members "CN=SaraDavis,CN=employees,CN=Users,DC=contoso,DC=com", "saradavisreports"`

This example specifies a user and a group object that are defined in the current Windows PowerShell
session as input for the parameter.

`-Members $userObject, $GroupObject`

The objects specified for this parameter are processed as
**SambaAD.Management.ADPrincipal** objects. Derived types, such as the following
are also received by this parameter.

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADGroup**

You cannot pass objects through the pipeline to this parameter.

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADGroup

A group object is received by the **Identity** parameter.

## OUTPUTS

### None or SambaAD.Management.ADGroup

Returns the modified group object when the **PassThru** parameter is specified. By default, this
cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.
- This cmdlet will allow you to add a group as a member of itself which could lead to unstable
  behavior.

## RELATED LINKS

- Add-ADPrincipalGroupMembership
- Get-ADGroup
- Get-ADGroupMember
- Get-ADPrincipalGroupMembership
- Remove-ADGroupMember
- Remove-ADPrincipalGroupMembership
