---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADDomain.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-addomain
---

# Set-ADDomain

## SYNOPSIS

Modifies an Active Directory domain.

## DESCRIPTION

The **Set-ADDomain** cmdlet modifies the properties of an Active Directory domain.
You can modify commonly used property values by using the cmdlet parameters.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Replace*, *Clear*, and *Remove* parameters.

The *Identity* parameter specifies the domain to modify.
You can identify a domain by its distinguished name, GUID, security identifier (SID), DNS domain name, or NetBIOS name.
You can also set the *Identity* parameter to an object variable such as `$<localDomainObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the Get-ADDomain cmdlet to retrieve a domain object and then pass the object through the pipeline to the **Set-ADDomain** cmdlet.

The *Instance* parameter provides a way to update a domain object by applying the changes made to a copy of the domain object.
When you set the *Instance* parameter to a copy of an Active Directory domain object that has been modified, the **Set-ADDomain** cmdlet makes the same changes to the original domain object.
To get a copy of the object to modify, use the Get-ADDomain object.
When you specify the *Instance* parameter you should not pass the *Identity* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Set the value of a property in a domain

```powershell
Set-ADDomain -Identity USER01 -AllowedDNSSuffixes @{Replace="USER01.com","corp.USER01.com"} -Server dc1.user01.com
```

This command sets the value of **AllowedDNSSuffixes** to {"USER01.com","corp.USER01.com"} in domain USER01.

### Example 2: Set the value of a property in a domain

```powershell
Set-ADDomain -Identity USER01 -AllowedDNSSuffixes @{Add="corp.USER01.com"} -Server dc1.user01.com
```

This command adds the value corp.USER01.com to the **AllowedDNSSuffixes** in domain USER01.

### Example 3: Set the ManagedBy property in a domain

```powershell
Set-ADDomain -Identity USER01 -ManagedBy 'CN=Domain Admins,CN=Users,DC=USER01,DC=COM' -Server dc1.user01.com
```

This command sets the **ManagedBy** property in domain USER01 to CN=Domain Admins,CN=Users,DC=USER01,DC=COM.

### Example 4: Set the time in days for replication of the last logon time

```powershell
Get-ADDomain -Server dc1.fabrikam.com | Set-ADDomain -LastLogonReplicationInterval "10" -Server dc1.fabrikam.com
```

This command sets the **LastLogonReplicationInterval** of the domain of the domain controller dc1.fabrikam.com to 10 days.

### Example 5: Set the ManagedBy property for a domain

```powershell
$Domain = Get-ADDomain -Identity FABRIKAM -Server dc1.fabrikam.com
$Domain.ManagedBy = 'CN=Patti Fuller,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM'
Set-ADDomain -Instance $Domain -Server dc1.fabrikam.com
```

This command modifies the **ManagedBy** property for the FABRIKAM domain.
The example modifies a local instance of the FABRIKAM domain, and then specifies the *Instance* parameter for the current cmdlet as the local instance.
SambaAD writes, through *Instance*, the four properties that **Set-ADDomain** names: **AllowedDNSSuffixes**, **LastLogonReplicationInterval**, **ManagedBy** and **PublicKeyRequiredPasswordRolling**.

### Example 6: Enable password expiration and rolling for public key to sign in

```powershell
Set-ADDomain -Identity FABRIKAM -PublicKeyRequiredPasswordRolling $True -Server dc1.fabrikam.com
```

This command sets the **msDS-ExpirePasswordsOnSmartCardOnlyAccounts** attribute for the FABRIKAM domain to $True.
This setting enables password expiration and rolling for user accounts that require a public key to sign in.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -AllowedDNSSuffixes

Modifies the list of domain name server (DNS) suffixes that are allowed in a domain.
This parameter sets the value of the **msDS-AllowedDNSSuffixes** attribute of the **domainDNS** object.
This parameter uses the following syntax to add, remove, replace, or clear DNS suffix values.

To add values:

`-AllowedDNSSuffixes @{Add=value1,value2,...}`

To remove values:

``-AllowedDNSSuffixes @{Remove=value3,value4,...}

To replace values:

`-AllowedDNSSuffixes @{Replace=value1,value2,...}`

To clear all values:

`-AllowedDNSSuffixes $Null`

You can specify more than one change by using a list separated by semicolons.
For example, use the following syntax to add and remove DNS suffix values:

`@{Add=value1,value2,...};@{Remove=value3,value4,...}`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Clear

Specifies an array of object properties that are cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Clear Attribute1LDAPDisplayName, Attribute2LDAPDisplayName`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory domain object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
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

### -Instance

Specifies a modified copy of a domain object to use to update the actual Active Directory domain object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding Active Directory object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update domain objects that have been retrieved by using the Get-ADDomain cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

### -LastLogonReplicationInterval

Specifies the time, in days, within which the last logon time of an account must be replicated across all domain controllers in the domain.
This parameter sets the **LastLogonReplicationInterval** property for a domain.
The LDAP display name (**ldapDisplayName**) for this property is **msDS-LogonTimeSyncInterval**.
The last logon replication interval must be at least one day.
Setting the last logon replication interval to a low value can significantly increase domain-wide replication.

### -ManagedBy

Specifies the user or group that manages the object by providing one of the following property values.
Note: The identifier in parentheses is the LDAP display name for the property.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter sets the Active Directory attribute with an LDAP display name of managedBy.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -PublicKeyRequiredPasswordRolling

Specifies whether the domain enables password expiration and rolling for user account that require a smart card for interactive sign in.

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations will be performed in the following order:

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

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADDomain

A domain object is received by the *Identity* parameter.

A domain object that was retrieved by using the Get-ADDomain cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADDomain

This cmdlet returns the modified domain object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADDomain
- Get-ADDomainController
