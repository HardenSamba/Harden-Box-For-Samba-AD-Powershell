---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADOrganizationalUnit.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adorganizationalunit
---

# Set-ADOrganizationalUnit

## SYNOPSIS

Modifies an Active Directory organizational unit.

## DESCRIPTION

The **Set-ADOrganizationalUnit** cmdlet modifies the properties of an Active Directory organizational unit (OU).
You can modify commonly used property values by using the cmdlet parameters.
**Property** values that are not associated with cmdlet parameters can be modified by using the *Add*, *Remove*, *Replace*, and *Clear* parameters.

The *Identity* parameter specifies the Active Directory organizational unit to modify.
You can identify an organizational unit by its distinguished name or GUID.

You can also set the *Identity* parameter to an object variable such as `$<localADOrganizationalUnitObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADOrganizationalUnit** cmdlet to retrieve an organizational unit object and then pass the object through the pipeline to the **Set-ADOrganizationalUnit** cmdlet.

The *Instance* parameter provides a way to update an organizational unit object by applying the changes made to a copy of the object.
When you set the *Instance* parameter to a copy of an Active Directory organizational unit object that has been modified, the **Set-ADOrganizationalUnit** cmdlet makes the same changes to the original organizational unit object.
To get a copy of the object to modify, use the **Get-ADOrganizationalUnit** object.
When you specify the *Instance* parameter you should not pass the *Identity* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Set a description for an OU

```powershell
Set-ADOrganizationalUnit -Identity "OU=UserAccounts,DC=FABRIKAM,DC=COM" -Description "This Organizational Unit holds all of the users accounts of FABRIKAM.COM" -Server dc1.fabrikam.com
```

This command sets the description of the OU with the distinguished name OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 2: Set the ProtectedFromAccidentalDeletion property for an OU

```powershell
Set-ADOrganizationalUnit -Identity "OU=UserAccounts,DC=FABRIKAM,DC=COM" -ProtectedFromAccidentalDeletion $false -Server dc1.fabrikam.com
```

This command sets the **ProtectedFromAccidentalDeletion** property to $False on the OU with distinguished name OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 3: Set location properties for an OU

```powershell
Set-ADOrganizationalUnit -Identity "OU=AsiaPacific,OU=Sales,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Country "AU" -StreetAddress "45 Martens Place" -City Balmoral -State QLD -PostalCode 4171 -Replace @{co="Australia"} -Server dc1.fabrikam.com
```

This command sets the **Country**, **City**, **State**, **PostalCode**, and **Country** properties on the OU OU=AsiaPacific,OU=Sales,OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 4: Set a property for a piped OU

```powershell
Get-ADOrganizationalUnit -Identity "AccountingDepartment" -Server dc1.fabrikam.com | Set-ADOrganizationalUnit -ManagedBy "PattiFullerGroup" -Server dc1.fabrikam.com
```

This command modifies the **ManagedBy** property for the AccountingDepartment OU.
The command uses the **Get-ADOrganizationalUnit** cmdlet to get the AccountingDepartment OU, and then passes the object to the current cmdlet by using the pipeline operator.

### Example 5: Set a property for a local OU to modify an Active Directory OU

```powershell
$OrganizationalUnit = Get-ADOrganizationalUnit -Identity "AccountingDepartment" -Server dc1.fabrikam.com
$OrganizationalUnit.ManagedBy = "PattiFullerGroup"
Set-ADOrganizationalUnit -Instance $OrganizationalUnit -Server dc1.fabrikam.com
```

This example modifies the **ManagedBy** property for the AccountingDepartment OU.
The example modifies a local instance of the AccountingDepartment OU and then specifies the *Instance* parameter for the **Set-ADOrganizationalUnit** cmdlet as the local instance.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -City

Specifies the town or city.
This parameter sets the **City** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is l.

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

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Country

Specifies the country or region code.
This parameter sets the **Country** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is c.
This value is not used by Windows 2000.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the OU object.
The LDAP display name (**ldapDisplayName**) for this property is description.

### -DisplayName

Specifies the display name of the object.
This parameter sets the **DisplayName** property of the OU object.
The LDAP display name (**ldapDisplayName**) for this property is displayName.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -Instance

Specifies a modified copy of an OU object to use to update the actual Active Directory OU object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding Active Directory object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update organizational unit objects that have been retrieved by using the **Get-ADOrganizationalUnit** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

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

### -PostalCode

Specifies the postal code or zip code.
This parameter sets the **PostalCode** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is postalCode.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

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

### -State

Specifies the state or province.
This parameter sets the **State** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is st.

### -StreetAddress

Specifies the street address.
This parameter sets the **StreetAddress** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is street.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADOrganizationalUnit

An OU object is received by the *Identity* parameter.

An organizational unit object that was retrieved by using the **Get-ADOrganizationalUnit** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADOrganizationalUnit

Returns the modified OU object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADOrganizationalUnit
- New-ADOrganizationalUnit
- Remove-ADOrganizationalUnit
