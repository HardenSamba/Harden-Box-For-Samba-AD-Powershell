---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADAccountExpiration.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adaccountexpiration
---

# Set-ADAccountExpiration

## SYNOPSIS

Sets the expiration date for an Active Directory account.

## DESCRIPTION

The **Set-ADAccountExpiration** cmdlet sets the expiration time for a user, computer, or service account.
To specify an exact time, use the *DateTime* parameter.
To specify a time period from the current time, use the *TimeSpan* parameter.

The *Identity* parameter specifies the Active Directory account to modify.

You can identify an account by its distinguished name, GUID, security identifier (SID), or Security Accounts Manager (SAM) account name.
You can also set the *Identity* parameter to an object variable such as `$<localADAccountObject>`, or you can pass an account object through the pipeline to the *Identity* parameter.
For example, you can use the **Search-ADAccount** cmdlet to retrieve an account object and then pass the object through the pipeline to the Set-ADAccountExpiration cmdlet.
Similarly, you can use **Get-ADUser**, **Get-ADComputer**, or **Get-ADServiceAccount** cmdlets to retrieve account objects that you can pass through the pipeline to this cmdlet.

## EXAMPLES

### Example 1: Set the account expiration date for a specified user

```powershell
Set-ADAccountExpiration -Identity PattiFu -DateTime "10/18/2008" -Server dc1.fabrikam.com
```

This command sets the account with SamAccountName PattiFu to expire on the 18th of October, 2008.

### Example 2: Set the account expiration date for all user accounts in a specified group

```powershell
Get-ADGroupMember -Identity BO1Accounts -Server dc1.fabrikam.com | where {$_.objectClass -eq "user"} | Set-ADAccountExpiration -TimeSpan 60.0:0 -Server dc1.fabrikam.com
```

This command sets the expiration date of all the user accounts who are a member of the group BO1Accounts to 60 days from now.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DateTime

Specifies the expiration time for the account by using a **DateTime** value.
Time is assumed to be local time unless otherwise specified.
When a time value is not specified, the time is assumed to 12:00:00 AM local time.
When a date is not specified, the date is assumed to be the current date.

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

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -TimeSpan

Specifies a time interval that begins at the current time.
The account expires at the end of the time interval.

Specify the time interval in the following format:

\[-\]D.H:M:S.F

where:

- D = Days (0 to 10675199)
- H = Hours (0 to 23)
- M = Minutes (0 to 59)
- S = Seconds (0 to 59)
- F = Fractions of a second (0 to 9999999)

Note: Time values must be between the following values:

-10675199:02:48:05.4775808 and 10675199:02:48:05.4775807.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADAccount

An account object is received by the *Identity* parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Clear-ADAccountExpiration
- Get-ADComputer
- Get-ADServiceAccount
- Get-ADUser
- Search-ADAccount
