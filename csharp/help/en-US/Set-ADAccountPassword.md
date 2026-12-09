---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADAccountPassword.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adaccountpassword
---

# Set-ADAccountPassword

## SYNOPSIS

Modifies the password of an Active Directory account.

## DESCRIPTION

The **Set-ADAccountPassword** cmdlet sets the password for a user, computer, or service account.

The *Identity* parameter specifies the Active Directory account to modify.

You can identify an account by its distinguished name, GUID, security identifier (SID) or security accounts manager (SAM) account name.
You can also set the *Identity* parameter to an object variable such as `$<localADAccountObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Search-ADAccount** cmdlet to retrieve an account object and then pass the object through the pipeline to the **Set-ADAccountPassword** cmdlet.
Similarly, you can use **Get-ADUser**, **Get-ADComputer**, or **Get-ADServiceAccount**, for standalone MSAs, cmdlets to retrieve account objects that you can pass through the pipeline to this cmdlet.

Note: Group MSAs cannot set password since they are changed at predetermined intervals.

## EXAMPLES

### Example 1: Set a password for a user account using a distinguished name

```powershell
Set-ADAccountPassword -Identity 'CN=Elisa Daugherty,OU=Accounts,DC=Fabrikam,DC=com' -Reset -NewPassword (ConvertTo-SecureString -AsPlainText "p@ssw0rd" -Force) -Server dc1.fabrikam.com
```

This command sets the password of the user account with DistinguishedName CN=Elisa Daugherty,OU=Accounts,DC=Fabrikam,DC=com to p@ssw0rd.

### Example 2: Change a specified user's password

```powershell
Set-ADAccountPassword -Identity elisada -OldPassword (ConvertTo-SecureString -AsPlainText "p@ssw0rd" -Force) -NewPassword (ConvertTo-SecureString -AsPlainText "qwert@12345" -Force) -Server dc1.fabrikam.com
```

This command sets the password of the user account with SamAccountName elisada to qwert@12345.
Using -NewPassword with a value, without providing an -OldPassword parameter value, will also reset the password.

### Example 3: Prompt a specified user to change their password

```powershell
Set-ADAccountPassword -Identity EvanNa -Server dc1.fabrikam.com
```

```output
Please enter the current password for 'CN=Evan Narvaez,CN=Users,DC=Fabrikam,DC=com'
Password:**********
Please enter the desired password for 'CN=Evan Narvaez,CN=Users,DC=Fabrikam,DC=com'
Password:***********
Repeat Password:***********
```

This command sets the password of the user account with DistinguishedName CN=Evan Narvaez,CN=Users,DC=Fabrikam,DC=com.
The cmdlet prompts you for old and new passwords.

### Example 4: Prompt a user for a new password that is stored in a temporary variable

```powershell
$NewPassword = (Read-Host -Prompt "Provide New Password" -AsSecureString)
Set-ADAccountPassword -Identity DavidChe -NewPassword $NewPassword -Reset -Server dc1.fabrikam.com
```

```output
Provide New Password: **********
```

This command prompts the user for a new password that is stored in a temporary variable named $NewPassword, then uses it to reset the password for the user account with SamAccountName DavidChe.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory user object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -NewPassword

Specifies a new password value.
This value is stored as an encrypted string.

### -OldPassword

Specifies the most recent password value.
This value is processed as an encrypted string.

SambaAD: changing a password with the current one needs samba-adws 1.0.4 or later: earlier releases cannot give Samba the client's address that a password change needs. Resetting it with *Reset* works with every release.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Reset

Specifies to reset the password on an account.
When you use this parameter, you must set the *NewPassword* parameter.
You do not need to specify the *OldPassword* parameter.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADAccount

An account object is received by the *Identity* parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller. This cmdlet does not work when connected to global catalog port.

## RELATED LINKS

- Get-ADComputer
- Get-ADServiceAccount
- Get-ADUser
- Search-ADAccount
