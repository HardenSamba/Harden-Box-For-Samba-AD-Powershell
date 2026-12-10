---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADUserResultantPasswordPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-aduserresultantpasswordpolicy
---

# Get-ADUserResultantPasswordPolicy

## SYNOPSIS

Gets the resultant password policy for a user.

## DESCRIPTION

The **Get-ADUserResultantPasswordPolicy** cmdlet gets the resultant password policy object (RSoP) for a user.
The RSoP is defined by the Active Directory attribute named **msDS-ResultantPSO**.

A user can have multiple password policy objects (PSOs) associated with it, but only one PSO is the RSoP.
A PSO is associated with a user when the PSO applies directly to the user or when the PSO applies to an Active Directory group that contains the user.
When more than one PSO policy is associated with a user or group, the RSoP value defines the PSO to apply.

The resultant password policy or RSoP for a user is determined by using the following procedure:

- If only one PSO is associated with a user, this PSO is the RSoP.
- If more than one PSO is associated with a user, the PSO that applies directly to the user is the RSoP.
- If more than one PSO applies directly to the user, the PSO with the lowest **msDS-PasswordSettingsPrecedence** attribute value is the RSoP and this event is logged as a warning in the Active Directory event log.
The lowest attribute value represents the highest PSO precedence.
For example, if the **msDS-PasswordSettingsPrecedence** values of two PSOs are 100 and 200, the PSO with the attribute value of 100 is the RSoP.
- If there are no PSOs that apply directly to the user, the PSOs of the global security groups that have the user as a member are compared.
The PSO with the lowest **msDS-PasswordSettingsPrecedence** value is the RSoP.

The *Identity* parameter specifies the Active Directory user.
You can identify a user by its distinguished name, GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the parameter to a user object variable, such as `$<localUserObject>` or pass a user object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADUser** cmdlet to retrieve a user object and then pass the object through the pipeline to the Get-ADUserResultantPasswordPolicy cmdlet.

## EXAMPLES

### Example 1: Get the resultant password policy for a user

```powershell
Get-ADUserResultantPasswordPolicy -Identity BobKe -Server dc1.fabrikam.com
```

```output
Name                        : DomainUsersPSO
ComplexityEnabled           : True
LockoutThreshold            : 10
ReversibleEncryptionEnabled : False
LockoutDuration             : 12:00:00
LockoutObservationWindow    : 00:15:00
MinPasswordLength           : 8
Precedence                  : 500
ObjectGUID                  : f8d2653c-9b3b-499e-b272-4c7f4268df4c
ObjectClass                 : msDS-PasswordSettings
PasswordHistoryCount        : 24
MinPasswordAge              : 1.00:00:00
MaxPasswordAge              : 60.00:00:00
AppliesTo                   : {CN=Domain Users,CN=Users,DC=FABRIKAM,DC=COM}
DistinguishedName           : CN=DomainUsersPSO,CN=Password Settings Container,CN=System,DC=FABRIKAM,DC=COM
```

This command gets the resultant password policy for the user with SAM account name BobKe.

## PARAMETERS

### -Identity

Specifies an Active Directory user object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- Security identifier (objectSid)
- SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

## INPUTS

### SambaAD.Management.ADUser

A user object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADFineGrainedPasswordPolicy

Returns a fine grained password policy object that represents the resultant password policy for the user.

## NOTES

## RELATED LINKS

- Get-ADUser
