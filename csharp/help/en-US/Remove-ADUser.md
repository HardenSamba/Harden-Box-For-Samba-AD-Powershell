---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADUser.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-aduser
---

# Remove-ADUser

## SYNOPSIS

Removes an Active Directory user.

## DESCRIPTION

The **Remove-ADUser** cmdlet removes an Active Directory user.

The *Identity* parameter specifies the Active Directory user to remove.
You can identify a user by its distinguished name (DN), GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the *Identity* parameter to a user object variable, such as `$<localUserObject>`, or you can pass a user object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADUser** cmdlet to retrieve a user object and then pass the object through the pipeline to the Remove-ADUser cmdlet.

If the **ADUser** is being identified by its DN, the *Partition* parameter will be automatically determined.

## EXAMPLES

### Example 1: Remove a specified user

```powershell
Remove-ADUser -Identity GlenJohn -Server dc1.fabrikam.com
```

This command removes the user with SAM account name GlenJohn.

### Example 2: Remove a filtered list of users

```powershell
Search-ADAccount -AccountDisabled -Server dc1.fabrikam.com | where {$_.ObjectClass -eq 'user'} | Remove-ADUser -Server dc1.fabrikam.com
```

This command searches for any users that have disabled accounts and removes them.

### Example 3: Remove a user by distinguished name

```powershell
Remove-ADUser -Identity "CN=Glen John,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command removes the user with the distinguished name CN=Glen John,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 4: Get a user by distinguished name and remove it

```powershell
Get-ADUser -Identity "CN=Glen John,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com | Remove-ADUser -Server dc1.fabrikam.com
```

This command gets the user with the distinguished name CN=Glen John,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM and passes it through the pipeline to **Remove-ADUser**, which removes it.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory user object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A Distinguished name
- A GUID (objectGUID)
- A Security Identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADUser

A user object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet prompts for confirmation as it is defined with **High impact** and the default value of the **$ConfirmPreference** variable is **High**. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADUser
- New-ADUser
- Set-ADUser
