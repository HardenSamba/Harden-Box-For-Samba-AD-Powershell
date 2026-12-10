---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADAccountAuthorizationGroup.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adaccountauthorizationgroup
---

# Get-ADAccountAuthorizationGroup

## SYNOPSIS

Gets the accounts token group information.

## DESCRIPTION

The `Get-ADAccountAuthorizationGroup` cmdlet gets the security groups from the specified user,
computer, or service accounts token. This cmdlet requires a global catalog to perform the group
search. If the forest that contains the account doesn't have a global catalog, the cmdlet returns a
non-terminating error.

The **Identity** parameter specifies the user, computer, or service account. You can identify a
user, computer, or service account object by its distinguished name, GUID, security identifier
(SID), Security Account Manager (SAM) account name or user principal name. You can also set the
**Identity** parameter to an account object variable, such as `$<localAccountObject>`, or pass an
account object through the pipeline to the **Identity** parameter. For example, you can use the
`Get-ADUser`, `Get-ADComputer`, `Get-ADServiceAccount` or `Search-ADAccount` cmdlets to retrieve an
account object and then pass the object through the pipeline to the
`Get-ADAccountAuthorizationGroup` cmdlet.

## EXAMPLES

### Example 1: Get all security groups for a specified account

```powershell
Get-ADAccountAuthorizationGroup -Identity DavidCh -Server dc1.fabrikam.com
```

```output
GroupScope        : DomainLocal
objectGUID        : 00000000-0000-0000-0000-000000000000
GroupCategory     : Security
SamAccountName    : Everyone
name              : Everyone
objectClass       : SID               : S-1-1-0
distinguishedName : GroupScope        : DomainLocal
objectGUID        : 00000000-0000-0000-0000-000000000000
GroupCategory     : Security
SamAccountName    : Authenticated Users
name              : Authenticated Users
objectClass       : SID               : S-1-5-11
distinguishedName : GroupScope        : Global
objectGUID        : 86c0f0d5-8b4d-4f35-a867-85a006b92902
GroupCategory     : Security
SamAccountName    : Domain Users
name              : Domain Users
objectClass       : group
SID               : S-1-5-21-41432690-3719764436-1984117282-513
distinguishedName : CN=Domain Users,CN=Users,DC=Fabrikam,DC=com

GroupScope        : DomainLocal
objectGUID        : 869fb7ad-8cf2-4dd0-ac0f-4bd3bf324669
GroupCategory     : Security
SamAccountName    : Pre-Windows 2000 Compatible Access
name              : Pre-Windows 2000 Compatible Access
objectClass       : group
SID               : S-1-5-32-554
distinguishedName : CN=Pre-Windows 2000 Compatible Access,CN=Builtin,DC=Fabrikam,DC=com

GroupScope        : DomainLocal
objectGUID        : c1e397c5-1e44-4270-94d1-88d6c4b78ee6
GroupCategory     : Security
SamAccountName    : Users
name              : Users
objectClass       : group
SID               : S-1-5-32-545
distinguishedName : CN=Users,CN=Builtin,DC=Fabrikam,DC=com
```

This command returns all security groups for the specified account with **SamAccountName**
`DavidCh`.

### Example 2: Get all security groups for a specified account using a distinguished name

```powershell
Get-ADAccountAuthorizationGroup -Identity "CN=DavidCh,OU=UserAccounts,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

```output
distinguishedName : CN=AdminGroup,OU=Groups,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : Global
name              : AdminGroup
objectClass       : group
objectGUID        : 4d72873f-fe09-4834-9ada-a905636d10df
SamAccountName    : AdminGroup
SID               : S-1-5-21-41432690-3719764436-1984117282-1150
```

This command returns all security groups for the specified account with **DistinguishedName**
`CN=DavidCh,OU=UserAccounts,DC=Fabrikam,DC=com`.

### Example 3: Get a filtered list of security groups

```powershell
Get-ADAccountAuthorizationGroup -Identity Administrator -Server dc1.fabrikam.com |
    Where-Object { $_.objectClass -ne $null } |
    Select-Object name, objectClass
```

```output
name                                                        objectClass
----                                                        -----------
Domain Users                                                group
Administrators                                              group
Users                                                       group
Pre-Windows 2000 Compatible Access                          group
Group Policy Creator Owners                                 group
Domain Admins                                               group
Enterprise Admins                                           group
Schema Admins                                               group
Denied RODC Password Replication Group                      group
```

This command returns a filtered list of built-in security groups that do not have an empty or null
setting for **objectClass**, such as **Everyone** or **Authenticated Users**.

> [!NOTE]
> This type of filtering of groups in output can be useful when piping the output of this
> cmdlet to be used as input to other Active Directory cmdlets.

## PARAMETERS

### -Identity

Specifies an Active Directory account object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A Security Identifier (**objectSid**)
- A SAM Account Name (**SAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADUser**

## INPUTS

### SambaAD.Management.ADAccount

An account object that represents the user, computer or service account is received by the
**Identity** parameter. Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### SambaAD.Management.ADGroup

Returns group objects that represent the security groups for the account.

## NOTES

## RELATED LINKS

- Get-ADComputer
- Get-ADServiceAccount
- Get-ADUser
- Search-ADAccount
