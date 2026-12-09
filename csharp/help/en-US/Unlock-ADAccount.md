---
source: docset/winserver2025-ps/ActiveDirectory/Unlock-ADAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/unlock-adaccount
---

# Unlock-ADAccount

## SYNOPSIS

Unlocks an Active Directory account.

## DESCRIPTION

The **Unlock-ADAccount** cmdlet restores Active Directory Domain Services (AD DS) access for an account that is locked.
AD DS access is suspended or locked for an account when the number of incorrect password entries exceeds the maximum number allowed by the account password policy.

the *Identity* parameter specifies the Active Directory account to unlock.
You can identify an account by its distinguished name, GUID, security identifier (SID) or Security Accounts Manager (SAM) account name.
You can also set the *Identity* parameter to an account object variable such as `$<localADAccountObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Search-ADAccount** cmdlet to get an account object and then pass the object through the pipeline to the Unlock-ADAccount cmdlet to unlock the account.
Similarly, you can use **Get-ADUser** and **Get-ADComputer** to get objects to pass through the pipeline.

## EXAMPLES

### Example 1: Unlock an Active Directory account

```powershell
Unlock-ADAccount -Identity PattiFu -Server dc1.fabrikam.com
```

This command unlocks the account with the SAM account name PattiFu.

### Example 2: Unlock an Active Directory account using a distinguished name

```powershell
Unlock-ADAccount -Identity "CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command unlocks the account with the distinguished name CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADUser**

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADAccount

An account object is received by the *Identity* parameter.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Clear-ADAccountExpiration
- Disable-ADAccount
- Enable-ADAccount
- Get-ADAccountAuthorizationGroup
- Search-ADAccount
- Set-ADAccountControl
- Set-ADAccountExpiration
- Set-ADAccountPassword
