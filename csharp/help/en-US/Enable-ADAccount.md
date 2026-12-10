---
source: docset/winserver2025-ps/ActiveDirectory/Enable-ADAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/enable-adaccount
---

# Enable-ADAccount

## SYNOPSIS

Enables an Active Directory account.

## DESCRIPTION

The `Enable-ADAccount` cmdlet enables an Active Directory user, computer, or service account.

The **Identity** parameter specifies the Active Directory user, computer, or service account that
you want to enable. You can identify an account by its distinguished name, GUID, security identifier
(SID) or Security Accounts Manager (SAM) account name. You can also set the **Identity** parameter
to an object variable such as `$<localADAccountObject>`, or you can pass an account object through
the pipeline to the **Identity** parameter. For example, you can use the `Get-ADUser` cmdlet to
retrieve an account object and then pass the object through the pipeline to the `Enable-ADAccount`
cmdlet. Similarly, you can use `Get-ADComputer` and `Search-ADAccount` to retrieve account objects.

## EXAMPLES

### Example 1: Enable an account by identity

```powershell
Enable-ADAccount -Identity 'PattiFul' -Server dc1.fabrikam.com
```

This command enables the account with identity SamAccountName `PattiFul`.

### Example 2: Enable an account by Distinguished Name

```powershell
Enable-ADAccount -Identity 'CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

This command enables the account with DistinguishedName
`CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM`.

### Example 3: Enable all accounts in an organizational unit using a filter

```powershell
$params = @{
    Filter = 'Name -like "*"'
    SearchBase = 'OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM'
    Server = 'dc1.fabrikam.com'
}
Get-ADUser @params | Enable-ADAccount -Server dc1.fabrikam.com
```

This command enables all accounts in the organizational unit:
`OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM`.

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
- A SAM account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet does not
generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADAccount

An account object is received by the **Identity** parameter.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

- This cmdlet doesn't work with a read-only domain controller.

## RELATED LINKS

- Clear-ADAccountExpiration
- Disable-ADAccount
- Get-ADAccountAuthorizationGroup
- Search-ADAccount
- Set-ADAccountControl
- Set-ADAccountExpiration
- Set-ADAccountPassword
- Unlock-ADAccount
