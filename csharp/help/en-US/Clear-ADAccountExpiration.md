---
source: docset/winserver2025-ps/ActiveDirectory/Clear-ADAccountExpiration.md
online: https://learn.microsoft.com/powershell/module/activedirectory/clear-adaccountexpiration
---

# Clear-ADAccountExpiration

## SYNOPSIS

Clears the expiration date for an Active Directory account.

## DESCRIPTION

The `Clear-ADAccountExpiration` cmdlet clears the expiration date for an Active Directory user or
computer account. When you clear the expiration date for an account, the account does not expire.

The **Identity** parameter specifies the user or computer account to modify. You can identify a user
or group by its distinguished name, GUID, security identifier (SID), or Security Accounts Manager
(SAM) account name. You can also set the **Identity** parameter to a user or computer object
variable, such as `$<localUserObject>`, or pass a user or computer object through the pipeline to
the **Identity** parameter. For example, you can use the `Get-ADUser`, `Get-ADComputer`, or
`Search-ADAccount` cmdlet to retrieve an object and then pass the object through the pipeline to the
`Clear-ADAccountExpiration` cmdlet.

## EXAMPLES

### Example 1: Clear an account expiration date for a specified user

```powershell
Clear-ADAccountExpiration -Identity PattiFuller -Server dc1.fabrikam.com
```

This command clears the account expiration date for the user with SamAccountName `PattiFuller`.

### Example 2: Clear an account expiration date by using a distinguished name

```powershell
Clear-ADAccountExpiration -Identity 'CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

This command clears the account expiration date for the user with DistinguishedName
`CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory account object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADUser**

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADAccount

An account object (**SambaAD.Management.ADAccount**) is received by the
**Identity** parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Search-ADAccount
- Set-ADAccountExpiration
- Get-ADUser
- Get-ADComputer
