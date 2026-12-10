---
source: docset/winserver2025-ps/ActiveDirectory/Disable-ADAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/disable-adaccount
---

# Disable-ADAccount

## SYNOPSIS

Disables an Active Directory account.

## DESCRIPTION

The `Disable-ADAccount` cmdlet disables an Active Directory user, computer, or service account.

The **Identity** parameter specifies the Active Directory user, computer service account, or other
service account that you want to disable. You can identify an account by its distinguished name,
GUID, security identifier (SID), or Security Accounts Manager (SAM) account name. You can also set
the **Identity** parameter to an object variable such as `$<localADAccountObject>`, or you can pass
an account object through the pipeline to the **Identity** parameter. For example, you can use the
`Get-ADUser` cmdlet to retrieve a user account object and then pass the object through the
pipeline to the `Disable-ADAccount` cmdlet. Similarly, you can use `Get-ADComputer` and
`Search-ADAccount` to retrieve account objects.

## EXAMPLES

### Example 1: Disable an account by identity

```powershell
Disable-ADAccount -Identity PattiFul -Server dc1.fabrikam.com
```

This command disables the account with identity SAMAccountName `PattiFul`.

### Example 2: Disable an account by Distinguished Name

```powershell
Disable-ADAccount -Identity 'CN=Patti Fuller,OU=Finance,OU=Users,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

This command disables the account with DistinguishedName
`CN=Patti Fuller,OU=Finance,OU=Users,DC=FABRIKAM,DC=COM`.

### Example 3: Disable all accounts in an organizational unit

```powershell
Get-ADUser -Filter 'Name -like "*"' -SearchBase "OU=Finance,OU=Users,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com |
    Disable-ADAccount -Server dc1.fabrikam.com
```

This command disables all accounts in the organizational unit
`OU=Finance,OU=Users,DC=FABRIKAM,DC=COM`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory account object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A Security Identifier (**objectSid**)
- A SAM Account Name (**SAMAccountName**)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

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

An account object is received by the **Identity** parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Clear-ADAccountExpiration
- Enable-ADAccount
- Get-ADAccountAuthorizationGroup
- Search-ADAccount
- Set-ADAccountControl
- Set-ADAccountExpiration
- Set-ADAccountPassword
- Unlock-ADAccount
