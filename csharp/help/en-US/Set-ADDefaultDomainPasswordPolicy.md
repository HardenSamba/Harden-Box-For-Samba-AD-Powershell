---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADDefaultDomainPasswordPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-addefaultdomainpasswordpolicy
---

# Set-ADDefaultDomainPasswordPolicy

## SYNOPSIS

Modifies the default password policy for an Active Directory domain.

## DESCRIPTION

The **Set-ADDefaultDomainPasswordPolicy** cmdlet modifies the properties of the default password policy for a domain.
You can modify property values by using the cmdlet parameters.

The *Identity* parameter specifies the domain whose default password policy you want modify.
You can identify a domain by its distinguished name, GUID, Security Identifier (SID), DNS domain name, or NETBIOS name.
You can also set the parameter to an **ADDomain**  object variable, or pass an **ADDomain** object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADDomain** cmdlet to retrieve a domain object and then pass the object through the pipeline to the **Set-ADDefaultDomainPasswordPolicy** cmdlet.

## EXAMPLES

### Example 1: Set the default password policy for a specified domain

```powershell
Set-ADDefaultDomainPasswordPolicy -Identity fabrikam.com -LockoutDuration 00:40:00 -LockoutObservationWindow 00:20:00 -ComplexityEnabled $True -ReversibleEncryptionEnabled $False -MaxPasswordAge 10.00:00:00 -Server dc1.fabrikam.com
```

This command sets the default domain password policy for a domain specified by using the *Identity* parameter.
Note: setting **MaxPwdAge** to 0 will convert it to never, which is Int64.MinValue or -9223372036854775808 in the directory.

### Example 2: Set the default domain policy read through the pipeline

```powershell
Get-ADDefaultDomainPasswordPolicy -Current LoggedOnUser -Server dc1.fabrikam.com | Set-ADDefaultDomainPasswordPolicy -LockoutDuration 00:40:00 -LockoutObservationWindow 00:20:00 -ComplexityEnabled $true -ReversibleEncryptionEnabled $false -MinPasswordLength 12 -Server dc1.fabrikam.com
```

This command reads the default domain password policy and passes it to **Set-ADDefaultDomainPasswordPolicy**, which changes it. SambaAD reads the policy of the domain of the controller that *Server* names, whatever *Current* says.

## PARAMETERS

### -ComplexityEnabled

Specifies whether password complexity is enabled for the password policy.
If enabled, the password must contain three of the following four character types:

- Uppercase characters (A, B, C, D, E, ...)
- Lowercase characters (a, b, c, d, e, ...)
- Numerals (0, 1, 2, 3, ...)
- Special characters (#, $, *, %, ...)

This parameter sets the **ComplexityEnabled** property of a password policy.
The acceptable values for this parameter are:

- $False or 0.
Disables password complexity.
- $True or 1.
Enables password complexity.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory domain object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
All values are for the **domainDNS** object that represents the domain.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A DNS domain name
- A NetBIOS domain name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a domain object instance.

### -LockoutDuration

Specifies the length of time that an account is locked after the number of failed login attempts exceeds the lockout threshold.
You cannot login to an account that is locked until the lockout duration time period has expired.
This parameter sets the **lockoutDuration** property of a password policy object.
The LDAP display name (**ldapDisplayName**) of this property is lockoutDuration.

The lockout duration must be greater than or equal to the lockout observation time for a password policy.
Use the *LockOutObservationWindow* parameter to set the lockout observation time.

Specify the lockout duration time interval in the following format:

D.H:M:S.F

where:

D = Days (0 to 10675199)

H = Hours (0 to 23)

M = Minutes (0 to 59)

S = Seconds (0 to 59)

F = Fractions of a second (0 to 9999999)

### -LockoutObservationWindow

Specifies the maximum time interval between two unsuccessful login attempts before the number of unsuccessful login attempts is reset to 0.
An account is locked when the number of unsuccessful login attempts exceeds the password policy lockout threshold.
This parameter sets the **lockoutObservationWindow** property of a password policy object.
The LDAP display name (**ldapDisplayName**) of this property is lockoutObservationWindow.

The lockout observation window must be smaller than or equal to the lockout duration for a password policy.
Use the *LockoutDuration* parameter to set the lockout duration time.

Specify the time interval in the following format:

D:H:M:S.F

where:

D = Days (0 to 10675199)

H = Hours (0 to 23)

M = Minutes (0 to 59)

S = Seconds (0 to 59)

F = Fractions of a second (0 to 9999999)

Note: Time values must be between the following values: 0:0:0:0.0 and 10675199:02:48:05.4775807.

### -LockoutThreshold

Specifies the number of unsuccessful login attempts that are permitted before an account is locked out.
This number increases when the time between unsuccessful login attempts is less than the time specified for the lockout observation time window.
This parameter sets the **LockoutThreshold** property of a password policy.

### -MaxPasswordAge

Specifies the maximum length of time that you can have the same password.
After this time period, the password expires and you must create a new one.

This parameter sets the **maxPasswordAge** property of a password policy.
The LDAP display name (**ldapDisplayName**) for this property is maxPwdAge.

Specify the time interval in the following format:

D.H:M:S.F

where:

D = Days (0 to 10675199)

H = Hours (0 to 23)

M = Minutes (0 to 59)

S = Seconds (0 to 59)

F = Fractions of a second (0 to 9999999)

Note: Time values must be between the following values: 0 and 10675199:02:48:05.4775807.

### -MinPasswordAge

Specifies the minimum length of time before you can change a password.

This parameter sets the **minPasswordAge** property of a password policy.
The LDAP display name (**ldapDisplayName**) for this property is minPwdAge.

Specify the time interval in the following format.

D.H:M:S.F

where:

D = Days (0 to 10675199)

H = Hours (0 to 23)

M = Minutes (0 to 59)

S = Seconds (0 to 59)

F = Fractions of a second (0 to 9999999)

Note: Time values must be between the following values: 0 and 10675199:02:48:05.4775807.

### -MinPasswordLength

Specifies the minimum number of characters that a password must contain.
This parameter sets the **MinPasswordLength** property of the password policy.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -PasswordHistoryCount

Specifies the number of previous passwords to save.
A user cannot reuse a password in the list of saved passwords.
This parameter sets the **PasswordHistoryCount** property for a password policy.

### -ReversibleEncryptionEnabled

Specifies whether the directory must store passwords using reversible encryption.
This parameter sets the **ReversibleEncryption** property for a password policy.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADDomain

A domain object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADDefaultDomainPasswordPolicy
