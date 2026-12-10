---
source: docset/winserver2025-ps/ActiveDirectory/New-ADOrganizationalUnit.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adorganizationalunit
---

# New-ADOrganizationalUnit

## SYNOPSIS

Creates an Active Directory organizational unit.

## DESCRIPTION

The **New-ADOrganizationalUnit** cmdlet creates an Active Directory organizational unit (OU).
You can set commonly used OU property values by using the cmdlet parameters.
**Property** values that are not associated with cmdlet parameters can be set by using the *OtherAttributes* parameter.

You must set the *Name* parameter to create a new OU.
If you do not specify the *Path* parameter, the cmdlet creates an OU under the default naming context (NC) head for the domain.

The following methods describe how to create an object by using this cmdlet.

Method 1: Use the **New-ADOrganizationalUnit** cmdlet, specify the required parameters, and set any additional property values by using the cmdlet parameters.

Method 2: Use a template to create the new object.
To do this, create a new OU object or get a copy of an existing OU object and set the *Instance* parameter to this object.
The object provided to the *Instance* parameter is used as a template for the new object.
You can override property values from the template by setting cmdlet parameters.
For more information, see the *Instance* parameter description for this cmdlet.

Method 3: Use the **Import-Csv** cmdlet with the **New-ADOrganizationalUnit** cmdlet to create multiple Active Directory OU objects.
To do this, use the [**Import-Csv**](/powershell/module/microsoft.powershell.utility/import-csv) cmdlet to create the custom objects
from a comma-separated value (CSV) file that contains a list of object properties.
Then pass these objects through the pipeline to the **New-ADOrganizationalUnit** cmdlet to create the OU objects.

## EXAMPLES

### Example 1: Create an OU

```powershell
New-ADOrganizationalUnit -Name "UserAccounts" -Path "DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command creates an OU named UserAccounts that is protected from accidental deletion. Note that accidental protection is implicit.

### Example 2: Create an OU that is not protected from accidental deletion

```powershell
New-ADOrganizationalUnit -Name "UserAccounts" -Path "DC=FABRIKAM,DC=COM" -ProtectedFromAccidentalDeletion $False -Server dc1.fabrikam.com
```

This command creates an OU named UserAccounts that is not protected from accidental deletion.

### Example 3: Create an OU that is protected from accidental deletion

```powershell
New-ADOrganizationalUnit -Name "UserAccounts" -Path "DC=FABRIKAM,DC=COM" -OtherAttributes @{seeAlso="CN=HumanResourceManagers,OU=Groups,OU=Managed,DC=Fabrikam,DC=com";managedBy="CN=TomC,DC=FABRIKAM,DC=COM"} -Server dc1.fabrikam.com
```

This command creates an OU named UserAccounts that is protected from accidental deletion.
The **seeAlso** and **managedBy** properties are set to specified values.

### Example 4: Create an OU from a template OU

```powershell
$OuTemplate = Get-ADOrganizationalUnit -Identity "OU=UserAccounts,DC=Fabrikam,DC=com" -Properties seeAlso,managedBy -Server dc1.fabrikam.com
New-ADOrganizationalUnit -Name "TomCReports" -Instance $OuTemplate -Server dc1.fabrikam.com
```

This command uses the data from the OU OU=UserAccounts,DC=Fabrikam,DC=com as a template for another OU.

## PARAMETERS

### -City

Specifies the town or city.
This parameter sets the **City** property of an OU object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) of this property is `l`.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Country

Specifies the country or region code.
This parameter sets the **Country** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is `c`.
This value is not used by Windows 2000.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the OU object.
The LDAP display name (**ldapDisplayName**) for this property is `description`.

### -DisplayName

Specifies the display name of the object.
This parameter sets the **DisplayName** property of the OU object.
The LDAP display name (**ldapDisplayName**) for this property is `displayName`.

### -Instance

Specifies an instance of an OU object to use as a template for a new OU object.

You can use an instance of an existing OU object as a template or you can construct a new OU object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing OU object as a template for a new object.
To retrieve an instance of an existing OU object use Get-ADOrganizationalUnit.
Then provide this object to the *Instance* parameter of the **New-ADOrganizationalUnit** cmdlet to create a new OU object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADOrganizationalUnit** object and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADOrganizationalUnit** cmdlet to create the new Active Directory OU object.

> [!NOTE]
> Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set raises an error.

### -ManagedBy

Specifies the user or group that manages the object by providing one of the following property values.
Note: The identifier in parentheses is the LDAP display name for the property.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter sets the Active Directory attribute with an LDAP display name of `managedBy`.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the OU object.
The LDAP display name (**ldapDisplayName**) of this property is `name`.

### -OtherAttributes

Specifies object attribute values for attributes that are not represented by cmdlet parameters.
You can set one or more parameters at the same time with this parameter.
If an attribute takes more than one value, you can assign multiple values.
To identify an attribute, specify the LDAP display name (**ldapDisplayName**) defined for it in the Active Directory schema.

To specify a single value for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value}`

To specify multiple values for an attribute, separate the values with a comma:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value1,value2,...}`

To specify values for multiple attributes, separate the attributes with a semi-colon:

`-OtherAttributes @{'Attribute1LDAPDisplayName'=value; 'Attribute2LDAPDisplayName'=value1,value2;...}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Path

Specifies the X.500 path of the OU or container where the new object is created.

In many cases, a default value is used for the *Path* parameter if no value is specified.
The rules for determining the default value are given below.
Note that rules listed first are evaluated first and when a default value can be determined, no further rules are evaluated.

In Active Directory Domain Services (AD DS) environments, a default value for *Path* is set in the following cases:

- If the cmdlet has a default path, this is used. For example: in **New-ADUser**, the *Path* parameter defaults to the Users container.
- If none of the previous cases apply, the default value of *Path* is set to the default partition or naming context of the target domain.

> [!NOTE]
> The Active Directory Provider cmdlets, such as **New-Item**, **Remove-Item**, **Remove-ItemProperty**, **Rename-Item**, and **Set-ItemProperty**, also contain a **Path** property.
>
> However, for the Active Directory Provider cmdlets, the *Path* parameter identifies the path of the actual object rather than the container.

### -PostalCode

Specifies the postal code or zip code.
This parameter sets the **PostalCode** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is `postalCode`.

### -ProtectedFromAccidentalDeletion

Indicates whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -State

Specifies a state or province.
This parameter sets the **State** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is `st`.

### -StreetAddress

Specifies a street address.
This parameter sets the **StreetAddress** property of an OU object.
The LDAP display name (**ldapDisplayName**) of this property is `street`.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADOrganizationalUnit

An OU object that is a template for the new OU object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADOrganizationalUnit

Returns the new OU object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADOrganizationalUnit
- Remove-ADOrganizationalUnit
- Set-ADOrganizationalUnit
