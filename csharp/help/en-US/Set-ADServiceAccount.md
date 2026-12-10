---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adserviceaccount
---

# Set-ADServiceAccount

## SYNOPSIS

Modifies an Active Directory managed service account or group managed service account object.

## DESCRIPTION

The **Set-ADServiceAccount** cmdlet modifies the properties of an Active Directory managed service account (MSA).
You can modify commonly used property values by using the cmdlet parameters.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Remove*, *Replace*, and *Clear* parameters.

The *Identity* parameter specifies the Active Directory MSA to modify.
You can identify an MSA by its distinguished name, GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the *Identity* parameter to an object variable such as `$<localServiceAccountObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADServiceAccount** cmdlet to retrieve a MSA object and then pass the object through the pipeline to the **Set-ADServiceAccount** cmdlet.

The *Instance* parameter provides a way to update an MSA object by applying the changes made to a copy of the object.
When you set the *Instance* parameter to a copy of an Active Directory MSA object that has been modified, the **Set-ADServiceAccount** cmdlet makes the same changes to the original MSA object.
To get a copy of the object to modify, use the **Get-ADServiceAccount** object.
When you specify the *Instance* parameter you should not pass the *Identity* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Set the description for an MSA

```powershell
Set-ADServiceAccount -Identity Service1 -Description "Secretive Data Server" -Server dc1.fabrikam.com
```

This command sets the description of the MSA identified as Service1 to Secretive Data Server.

### Example 2: Replace the value of a property for an MSA

```powershell
Set-ADServiceAccount -Identity Mongol01ADAM -ServicePrincipalNames @{replace="ADAMwdb/a.contoso.com", "ADAMbdb/a.contoso.com"} -Server dc1.contoso.com
```

This command replaces the value of property **ServicePrincipalNames** with ADAMwdb/a.contoso.com, ADAMbdb/a.contoso.com.

### Example 3: Set the principals allowed to retrieve the password for an MSA

```powershell
Set-ADServiceAccount -Identity Service1 -PrincipalsAllowedToRetrieveManagedPassword "MsaAdmins" -Server dc1.contoso.com
```

This command sets the principals allowed to retrieve the password for this MSA to be limited to members of the specified Active Directory group account.

### Example 4: Set the ServicePrincipalNames property

```powershell
Set-ADServiceAccount -Identity AccessTSQA -ServicePrincipalNames @{Add='ACCESSAPP/TSQA.contoso.com'} -Server dc1.contoso.com
```

This command modifies the **ServicePrincipalNames** property for the AccessTSQA MSA by specifying the *Identity* and *ServicePrincipalNames* parameters.

### Example 5: Get a specified MSA and modify its ServicePrincipalNames property

```powershell
Get-ADServiceAccount -Identity "AccessTSQA" -Server dc1.contoso.com | Set-ADServiceAccount -ServicePrincipalNames @{Add='ACCESSAPP/TSQA.contoso.com'} -Server dc1.contoso.com
```

This command modifies the **ServicePrincipalNames** property for the AccessTSQA MSA.
The command uses the **Get-ADServiceAccount** cmdlet to get the AccessTSQA MSA, and then passes the AccessTSQA MSA to the current cmdlet by using the pipeline operator.

### Example 6: Set an MSA from a local instance

```powershell
$ServiceAccount = Get-ADServiceAccount -Identity "AccessTSQA" -Properties Description -Server dc1.contoso.com
$ServiceAccount.Description = "Access application, test and QA"
Set-ADServiceAccount -Instance $ServiceAccount -Server dc1.contoso.com
```

This example modifies the **Description** property for the AccessTSQA MSA.
The example modifies a local instance of the AccessTSQA MSA, and then specifies the *Instance* parameter for the current cmdlet as the local instance.
The instance must have been read with the properties it changes: SambaAD writes only the properties of the instance that differ from what was read.

## PARAMETERS

### -AccountExpirationDate

Specifies the expiration date for an account.
This parameter sets the **AccountExpirationDate** property of an account object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is accountExpires.

Use the **DateTime** syntax when you specify this parameter.
Time is assumed to be local time unless otherwise specified.
When a time value is not specified, the time is assumed to 12:00:00 AM local time.
When a date is not specified, the date is assumed to be the current date.

### -AccountNotDelegated

Indicates whether the security context of the user is delegated to a service.
When this parameter is set to true, the security context of the account is not delegated to a service even when the service account is set as trusted for Kerberos delegation.
This parameter sets the **AccountNotDelegated** property for an Active Directory account.
This parameter also sets the **ADS_UF_NOT_DELEGATED** flag of the Active Directory User Account Control (UAC) attribute.

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations will be performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -AuthenticationPolicy

Specifies an Active Directory Domain Services (AD DS) authentication policy object.
Specify the authentication policy object in one of the following formats:

- Distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -AuthenticationPolicySilo

Specifies an AD DS authentication policy silo object.
Specify the authentication policy silo object in one of the following formats:

- Distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -Certificates

Specifies an array of certificates.
The cmdlet modifies the DER-encoded X.509v3 certificates of the account.
These certificates include the public key certificates issued to this account by the Microsoft Certificate Service.
This parameter sets the **Certificates** property of the account object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is userCertificate.

To add values:

`-Certificates @{Add=value1,value2,...}`

To remove values:

`-Certificates @{Remove=value3,value4,...}`

To replace values:

`-Certificates @{Replace=value1,value2,...}`

To clear all values:

`-Certificates $Null`

You can specify more than one operation by using a list separated by semicolons.
For example, use the following syntax to add and remove **Certificates** values:

`-Certificates @{Add=value1,value2,...};@{Remove=value3,value4,...}`

The operators are applied in the following sequence:

- Remove
- Add
- Replace

### -Clear

Specifies an array of object properties that are cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Clear Attribute1LDAPDisplayName, Attribute2LDAPDisplayName`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -CompoundIdentitySupported

Indicates whether an account supports Kerberos service tickets which includes the authorization data for the user's device.
This value sets the compound identity supported flag of the Active Directory **msDS-SupportedEncryptionTypes** attribute.

Warning: Domain-joined Windows systems and services such as clustering manage their own **msDS-SupportedEncryptionTypes** attribute.
Therefore any changes to the flag on the **msDS-SupportedEncryptionTypes** attribute will be overwritten by the service or system which manages the setting.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP display name (**ldapDisplayName**) for this property is description.

### -DisplayName

Specifies the display name of the object.
This parameter sets the **DisplayName** property of the object.
The LDAP display name (**ldapDisplayName**) for this property is displayName.

### -DNSHostName

Specifies the DNS host name.

### -Enabled

Specifies if an account is enabled.
An enabled account requires a password.
This parameter sets the **Enabled** property for an account object.
This parameter also sets the **ADS_UF_ACCOUNTDISABLE** flag of the Active Directory User Account Control (UAC) attribute.

### -HomePage

Specifies the URL of the home page of the object.
This parameter sets the **homePage** property of an Active Directory object.
The LDAP display name (**ldapDisplayName**) for this property is wWWHomePage.

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Instance

Specifies a modified copy of a service account object to use to update the actual Active Directory service account object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding Active Directory object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update service account objects that have been retrieved by using the **Get-ADServiceAccount** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

### -KerberosEncryptionType

Specifies whether an account supports Kerberos encryption types that are used when creating service tickets.
This value sets the encryption types supported flags of the Active Directory **msDS-SupportedEncryptionTypes** attribute.
The acceptable values for this parameter are:

- None
- DES
- RC4
- AES128
- AES256

None removes all encryption types from the account, which may result in the KDC being unable to issue service tickets for services using the account.

DES is a weak encryption type that is not supported by default since Windows 7 and Windows Server 2008 R2.

Warning: Domain-joined Windows systems and services such as clustering manage their own **msDS-SupportedEncryptionTypes** attribute.
Therefore any changes to the flag on the **msDS-SupportedEncryptionTypes** attribute are overwritten by the service or system that manages the setting.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -PrincipalsAllowedToDelegateToAccount

Specifies the accounts which can act on the behalf of users to services running as this Managed Service Account or Group Managed Service Account.
This parameter sets the **msDS-AllowedToActOnBehalfOfOtherIdentity** attribute of the object.

### -PrincipalsAllowedToRetrieveManagedPassword

Specifies the membership policy for systems which can use a group managed service account.
For a service to run under a group managed service account, the system must be in the membership policy of the account.
This parameter sets the **msDS-GroupMSAMembership** attribute of a group managed service account object.
This parameter should be set to the principals allowed to use this group managed service account.

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters will be applied in the following sequence:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Replace

Specifies values for an object property that will replace the current values.
Use this parameter to replace one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can specify multiple values to a property by specifying a comma-separated list of values, and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Replace @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations will be performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -SamAccountName

Specifies the Security Account Manager (SAM) account name of the user, group, computer, or service account.
The maximum length of the description is 256 characters.
To be compatible with older operating systems, create a SAM account name that is 20 characters or less.
This parameter sets the **SAMAccountName** for an account object.
The LDAP display name (**ldapDisplayName**) for this property is sAMAccountName.

Note: If the string value provided is not terminated with a $ character, the system adds one if needed.

### -ServicePrincipalNames

Specifies the service principal names for the account.
This parameter sets the **ServicePrincipalNames** property of the account.
The LDAP display name (**ldapDisplayName**) for this property is servicePrincipalName.
This parameter uses the following syntax to add, remove, replace, or clear service principal name values.

To add values:

`-ServicePrincipalNames @{Add=value1,value2,...}`

To remove values:

`-ServicePrincipalNames @{Remove=value3,value4,...}`

To replace values:

`-ServicePrincipalNames @{Replace=value1,value2,...}`

To clear all values:

`-ServicePrincipalNames $Null`

You can specify more than one change by using a list separated by semicolons.
For example, use the following syntax to add and remove service principal names.

`@{Add=value1,value2,...};@{Remove=value3,value4,...}`

The operators are applied in the following sequence:

- Remove
- Add
- Replace

The following example shows how to add and remove service principal names:

```powershell
 -ServicePrincipalNames @{Add="SQLservice\accounting.corp.contoso.com:1456"};{Remove="SQLservice\finance.corp.contoso.com:1456"}
```

### -TrustedForDelegation

Indicates whether an account is trusted for Kerberos delegation.
A service that runs under an account that is trusted for Kerberos delegation can assume the identity of a client requesting the service.
This parameter sets the **TrustedForDelegation** property of an account object.
This value also sets the **ADS_UF_TRUSTED_FOR_DELEGATION** flag of the Active Directory User Account Control attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADServiceAccount

A managed service account object is received by the *Identity* parameter.

A managed service account object that was retrieved by using the **Get-ADServiceAccount** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADServiceAccount

Returns the modified managed service account object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADServiceAccount
- Install-ADServiceAccount
- New-ADServiceAccount
- Remove-ADServiceAccount
- Uninstall-ADServiceAccount
