---
source: docset/winserver2025-ps/ActiveDirectory/Search-ADAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/search-adaccount
---

# Search-ADAccount

## SYNOPSIS

Gets Active Directory user, computer, or service accounts.

## DESCRIPTION

The **Search-ADAccount** cmdlet retrieves one or more user, computer, or service accounts that meet the criteria specified by the parameters.
Search criteria include account and password status.
For example, you can search for all accounts that have expired by specifying the *AccountExpired* parameter.
Similarly, you can search for all accounts with an expired password by specifying the *PasswordExpired* parameter.
You can limit the search to user accounts by specifying the *UsersOnly* parameter.
Similarly, when you specify the *ComputersOnly* parameter, the cmdlet only retrieves computer accounts.

Some search parameters, such as *AccountExpiring* and *AccountInactive* use a default time that you can change by specifying the *DateTime* or *TimeSpan* parameter.
The *DateTime* parameter specifies a distinct time.
The *TimeSpan* parameter specifies a time range from the current time.
For example, to search for all accounts that expire in 10 days, specify the *AccountExpiring* and *TimeSpan* parameter and set the value of *TimeSpan* to 10.00:00:00.
To search for all accounts that expire before December 31, 2012, set the *DateTime* parameter to 12/31/2012.

## EXAMPLES

### Example 1: Get all users, computers, and service accounts that are disabled

```powershell
Search-ADAccount -AccountDisabled -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name            ObjectClass
----            -----------
Guest           user
Pattith         user
PattiFul_51399   user
PattyFul-LPTOP   computer
PattyFul-DSKTOP  computer
```

This command returns all users, computers, and service accounts that are disabled.

### Example 2: Get all users that are disabled

```powershell
Search-ADAccount -AccountDisabled -UsersOnly -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name         ObjectClass
----         -----------
Guest         user
PattiFul       user
PattiFul_51399 user
```

This command returns all users that are disabled.

### Example 3: Get all users, computers, and service accounts that are expired

```powershell
Search-ADAccount -AccountExpired -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name            ObjectClass
----            -----------
Evan Narvaez    user
Patti Fuller    user
David Chew      user
```

This command returns all users, computers, and service accounts that are expired.

### Example 4: Get all users, computers, and service accounts that will expire in a specified time

```powershell
Search-ADAccount -AccountExpiring -TimeSpan 6.00:00:00 -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name           ObjectClass
----           -----------
David Chew     user
Evan Narvaez   user
Patti Fuller   user
```

This command returns all users, computers, and service accounts that will expire in the next 6 days.

### Example 5: Get all accounts that have expired

```powershell
Search-ADAccount -PasswordExpired -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name                        ObjectClass
----                        -----------
David Chew                  user
Evan Narvaez                user
Patti Fuller                user
```

This command returns all accounts where the password has expired.

### Example 6: Get all accounts that are locked out

```powershell
Search-ADAccount -LockedOut -Server dc1.fabrikam.com | FT Name,ObjectClass -A
```

```output
Name           ObjectClass
----           -----------
Patti Fuller       user
```

This command returns all accounts that have been locked out.

## PARAMETERS

### -AccountDisabled

Specifies a search for accounts that are disabled.
An account is disabled when the ADAccount **Enabled** property is set to false.

### -AccountExpired

Specifies a search for accounts that are expired.
An account is expired when the ADAccount **AccountExpirationDate** property is set to a time in the past.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for the **AccountExpirationDate** property is accountExpires.

### -AccountExpiring

Indicates that this cmdlet searches for accounts that are expiring in a given time period or by a specified time.
To specify a time period, use the *AccountExpiring* parameter with the *TimeSpan* parameter.
To specify a specific time, use the *AccountExpiring* parameter with the *DateTime* parameter.

### -AccountInactive

Indicates that this cmdlet searches for accounts that have not logged in within a given time period or since a specified time.
To specify a time period, use the *TimeSpan* parameter.
To specify a specific time, use the *DateTime* parameter.
Note that this attribute is only used when the domain is in Windows Server 2003 Domain Functional Level or higher, so this parameter will only work in that mode.

### -ComputersOnly

Indicates that this cmdlet searches only computer accounts.

### -DateTime

Specifies a distinct time value for **Search-ADAccount** parameters such as *AccountExpiring*, *AccountInactive*, and *PasswordExpired*.

Time is assumed to be local time unless otherwise specified.
When a time value is not specified, the time is assumed to be midnight local time.
If you do not specify a date, the date is assumed to be the current date.
The following examples show commonly-used syntax to specify a *DateTime* object.

- "4/17/2006"
- "Monday, April 17, 2006"
- "2:22:45 PM"
- "Monday, April 17, 2006 2:22:45 PM"

These examples specify the same date and the time without the seconds.

- "4/17/2006 2:22 PM"
- "Monday, April 17, 2006 2:22 PM"
- "2:22 PM"

The following example shows how to specify a date and time by using the RFC1123 standard.
This example defines time by using Greenwich Mean Time (GMT).

- "Mon, 17 Apr 2006 21:22:48 GMT"

The following example shows how to specify a value as Coordinated Universal Time (UTC).
This example represents Monday, April 17, 2006 at 2:22:48 PM UTC.

- "2006-04-17T14:22:48.0000000"

The following example shows how to set the *AccountExpiring* parameter to a *DateTime* value of June 18, 2012 at 2:00:00 AM.

`-AccountExpiring -DateTime "6/18/2012 2:00:00 AM"`

### -LockedOut

Indicates that this cmdlet searches for accounts that are locked out.

### -PasswordExpired

Indicates that this cmdlet searches for accounts that have an expired password.

### -PasswordNeverExpires

Indicates that this cmdlet searches for accounts that have a password that does not expire.

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query.
If you want to receive all of the objects, set this parameter to $Null (null value).
You can use Ctrl+C to stop the query and return of objects.
The default is $Null.

The following example shows how to set this parameter so that you receive all of the returned objects:

`-ResultSetSize $Null`

### -SearchBase

Specifies an Active Directory path to search.

The default value of this parameter is the default naming context of the target domain.

The following example shows how to set this parameter to search under an organizational unit.

`-SearchBase "ou=mfg,dc=noam,dc=corp,dc=contoso,dc=com"`

When the value of the *SearchBase* parameter is set to an empty string and you are connected to a global catalog port, all partitions are searched.
If the value of the *SearchBase* parameter is set to an empty string and you are not connected to a global catalog port, an error is generated.

### -SearchScope

Specifies the scope of an Active Directory search.
The acceptable values for this parameter are:

- Base or 0
- OneLevel or 1
- Subtree or 2

A Base query searches only the current path or object.
A OneLevel query searches the immediate children of that path or object.
A Subtree query searches the current path or object and all children of that path or object.

### -TimeSpan

Specifies a time interval.
This parameter is used to specify a time value for **Search-ADAccount** parameters such as *AccountExpiring*.
Specify the time interval in the following format:

\[-\]D.H:M:S.F

where:

- D = Days (0 to 10675199)
- H = Hours (0 to 23)
- M = Minutes (0 to 59)
- S = Seconds (0 to 59)
- F = Fractions of a second (0 to 9999999)

Note: Time values must be between the following values: -10675199:02:48:05.4775808 and 10675199:02:48:05.4775807.

The following examples show how to set this parameter.

Set the time to 2 days

`-TimeSpan "2.00:00:00"`

  Set the time span to the previous 2 days

`-TimeSpan "-2.00:00.00"`

  Set the time to 4 hours

`-TimeSpan "4:00"`

For example, to search for all accounts that are expiring in 10 days, specify the *AccountExpiring* and *TimeSpan* parameters as follows.

  `-AccountExpiring -TimeSpan "10.00:00.00"`

### -UsersOnly

Indicates that this cmdlet searches for user accounts only.

## INPUTS

### None

## OUTPUTS

### SambaAD.Management.ADAccount

This cmdlet returns one or more account objects that meet the conditions set by the parameters.

## NOTES

## RELATED LINKS

- Clear-ADAccountExpiration
- Disable-ADAccount
- Enable-ADAccount
- Get-ADAccountResultantPasswordReplicationPolicy
- Set-ADAccountControl
- Set-ADAccountExpiration
- Set-ADAccountPassword
- Unlock-ADAccount
