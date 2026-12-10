---
source: docset/winserver2025-ps/ActiveDirectory/New-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adobject
---

# New-ADObject

## SYNOPSIS

Creates an Active Directory object.

## DESCRIPTION

The **New-ADObject** cmdlet creates an Active Directory object such as a new organizational unit (OU) or new user account.
You can use this cmdlet to create any type of Active Directory object.
Many object properties are defined by setting cmdlet parameters.
Properties that are not set by cmdlet parameters can be set by using the *OtherAttributes* parameter.

You must set the *Name* and *Type* parameters to create a new Active Directory object.
The *Name* specifies the name of the new object.
The *Type* parameter specifies the Lightweight Directory Access Protocol (LDAP) display name of the Active Directory schema class that represents the type of object you want to create.
Examples of *Type* values include computer, group, OU, and user.

The *Path* parameter specifies the container where the object is created.
If you do not specify the *Path* parameter, the cmdlet creates an object in the default naming context container for Active Directory objects in the domain.

The following methods explain different ways to create an object by using this cmdlet.

Method 1: Use the **New-ADObject** cmdlet, specify the required parameters, and set any additional property values by using the cmdlet parameters.

Method 2: Use a template to create the new object.
To do this, create a new Active Directory object or retrieve a copy of an existing Active Directory object and set the *Instance* parameter to this object.
The object provided to the *Instance* parameter is used as a template for the new object.
You can override property values from the template by setting cmdlet parameters.
For more information, see the *Instance* parameter description for this cmdlet.

Method 3: Use the Import-Csv cmdlet with the **New-ADObject** cmdlet to create multiple Active Directory objects.
To do this, use the **Import-CSV** cmdlet to create the custom objects from a comma-separated value (CSV) file that contains a list of object properties.
Then pass these objects through the pipeline to the **New-ADObject** cmdlet to create the Active Directory objects.

## EXAMPLES

### Example 1: Create a subnet object

```powershell
New-ADObject -Name "192.168.1.0/26" -Type "subnet" -Description "192.168.1.0/255.255.255.192" -OtherAttributes @{location="Building A";siteObject="CN=HQ,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM"} -Path "CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command creates a subnet object in the HQ site with the described attributes.

### Example 2: Create a subnet object by template

```powershell
$SubnetTemplate = Get-ADObject -Identity "CN=192.168.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=Fabrikam,DC=com" -Properties description,location -Server dc1.fabrikam.com
New-ADObject -Instance $SubnetTemplate -Name "192.168.1.0/28" -Type "subnet" -Path "CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This example creates a new subnet object, using a different subnet object as a template.

### Example 3: Create a contact object

```powershell
New-ADObject -Name "SaraDavisContact" -Type "contact" -ProtectedFromAccidentalDeletion $True -OtherAttributes @{'msDS-SourceObjectDN'="CN=FabrikamContacts,DC=CONTOSO,DC=COM"} -Server dc1.contoso.com
```

This command creates a new contact object, sets the **msDS-SourceObjectDN** property and protects the object from accidental deletion.

### Example 4: Create a container object

```powershell
New-ADObject -Name "Apps" -Type "container" -Path "DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

This command creates a new container object named Apps at the root of the domain partition.

## PARAMETERS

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

### -Instance

Specifies an instance of an Active Directory object to use as a template for a new Active Directory object.

You can use an instance of an existing Active Directory object as a template or you can construct a new Active Directory object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing Active Directory object as a template for a new object.
To retrieve an instance of an existing Active Directory object, use a cmdlet such as **Get-ADObject**.
Then provide this object to the *Instance* parameter of the **New-ADObject** cmdlet to create a new Active Directory object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADObject** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADObject** cmdlet to create the new Active Directory object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set raises an error.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -OtherAttributes

Specifies object attribute values for attributes that are not represented by cmdlet parameters.
You can set one or more parameters at the same time with this parameter.
If an attribute takes more than one value, you can assign multiple values.
To identify an attribute, specify the LDAP display name (**ldapDisplayName**) defined for it in the Active Directory schema.

To specify a single value for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value}`

To specify multiple values for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value1,value2,...}`

To specify values for multiple attributes:

`-OtherAttributes @{'Attribute1LDAPDisplayName'=value; 'Attribute2LDAPDisplayName'=value1,value2;...}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Path

Specifies the X.500 path of the OU or container where the new object is created.

In many cases, a default value is used for the *Path* parameter if no value is specified.
The rules for determining the default value are given below.
Note that rules listed first are evaluated first and when a default value can be determined, no further rules are evaluated.

In AD DS environments, a default value for *Path* will be set in the following cases:

- If the cmdlet has a default path, this is used.
For example: in New-ADUser, the *Path* parameter defaults to the Users container.
- If none of the previous cases apply, the default value of *Path* is set to the default partition or naming context of the target domain.

Note: The Active Directory Provider cmdlets, such as **New-Item**, **Remove-Item**, **Remove-ItemProperty**, **Rename-Item**, and **Set-ItemProperty**, also contain a *Path* property.
However, for the Active Directory Provider cmdlets, the *Path* parameter identifies the path of the actual object rather than the container.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Type

Specifies the type of object to create.
Set the *Type* parameter to the LDAP display name of the Active Directory schema class that represents the type of object that you want to create.
Examples of type values include user, computer, and group.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADObject

An Active Directory object that is a template for the new object is received by the *Instance* parameter.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADPartition**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**

## OUTPUTS

### None or SambaAD.Management.ADObject

Returns the new Active Directory object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- Remove-ADObject
- Rename-ADObject
- Restore-ADObject
- Set-ADObject
- Sync-ADObject
