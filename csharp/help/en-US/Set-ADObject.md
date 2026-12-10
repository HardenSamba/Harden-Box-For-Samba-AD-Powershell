---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adobject
---

# Set-ADObject

## SYNOPSIS

Modifies an Active Directory object.

## DESCRIPTION

The **Set-ADObject** cmdlet modifies the properties of an Active Directory object.
You can modify commonly used property values by using the cmdlet parameters.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Replace*, *Clear*, and *Remove* parameters.

The *Identity* parameter specifies the Active Directory object to modify.
You can identify an object by its distinguished name or GUID.
You can also set the *Identity* parameter to an object variable such as `$<localObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADObject** cmdlet to retrieve an object and then pass the object through the pipeline to the **Set-ADObject** cmdlet.

The *Instance* parameter provides a way to update an object by applying the changes made to a copy of the object.
When you set the *Instance* parameter to a copy of an Active Directory object that has been modified, the **Set-ADObject** cmdlet makes the same changes to the original object.
To get a copy of the object to modify, use the **Get-ADObject** object.
The *Identity* parameter is not allowed when you use the *Instance* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Set a property on an object by distinguished name

```powershell
Set-ADObject -Identity 'CN=PattiFu Direct Reports,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM' -Description "Distribution List of Patti Fuller Direct Reports" -Server dc1.fabrikam.com
```

This command sets the **Description** property on the object with the distinguished name CN=PattiFu Direct Reports,OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 2: Add a site to a property for an object

```powershell
Set-ADObject -Identity 'CN=DEFAULTIPSITELINK,CN=IP,CN=Inter-Site Transports,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM' -Add @{siteList='CN=BO3,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM'} -Partition 'CN=Configuration,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

This command adds the site CN=BO3,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM to the property **siteList** on the object with the distinguished name CN=DEFAULTIPSITELINK,CN=IP,CN=Inter-Site Transports,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM.

### Example 3: Add URLs to an object property

```powershell
$UrlValues = @()
$UrlValues += "www.contoso.com"
$UrlValues += "www.fabrikam.com"
Set-ADObject -Identity "cdadd380-d3a8-4fd1-9d30-5cf72d94a056" -Add @{url=$UrlValues} -Server dc1.contoso.com
```

This command adds two new URLs to the **urlValues** property in the object with the GUID cdadd380-d3a8-4fd1-9d30-5cf72d94a056.

### Example 4: Set values for a multi-valued attribute

```powershell
$UrlValues = @()
$UrlValues += "www.contoso.com"
$UrlValues += "www.fabrikam.com"
Set-ADObject -Identity "cdadd380-d3a8-4fd1-9d30-5cf72d94a056" -Replace @{url=$UrlValues;description="Patti Fuller"} -Server dc1.contoso.com
```

This command replaces the old values of the multi-valued attribute **url** with the new values and sets the value of the attribute **description**.

### Example 5: Remove a value from an attribute

```powershell
Set-ADObject -Identity "cdadd380-d3a8-4fd1-9d30-5cf72d94a056" -Remove @{url="www.contoso.com"} -Replace @{description="Patti Fuller (European Manager)"} -Server dc1.contoso.com
```

This command removes the specified value from the **url** attribute and sets the value of the **description** attribute.

### Example 6: Set a UAC bit on an object

```powershell
$MyComp = Get-ADObject -Identity "cdadd380-d3a8-4fd1-9d30-5cf72d94a056" -Properties "userAccountControl","description" -Server dc1.fabrikam.com
$MyComp.userAccountControl = $MyComp.userAccountControl -bor 50
$MyComp.description = "Setting a new UAC on the object"
Set-ADObject -Instance $MyComp -Server dc1.fabrikam.com
```

This command sets a new User Access Control (UAC) bit on an object by updating the **userAccountControl** attribute, and sets the value of the **description** attribute.

### Example 7: Protect an object from accidental deletion

```powershell
Set-ADObject -Identity "CN=InternalApps,DC=Fabrikam,DC=com" -ProtectedFromAccidentalDeletion $True -Server dc1.fabrikam.com
```

This command protects the container CN=InternalApps,DC=Fabrikam,DC=com from accidental deletion.

### Example 8: Get an object and modify a property

```powershell
Get-ADObject -Identity "SecurityLevel2AccessGroup" -Server dc1.fabrikam.com | Set-ADObject -DisplayName "Security Level 2" -Server dc1.fabrikam.com
```

This command modifies the **DisplayName** property for the **SecurityLevel2AccessGroup** object.
The command uses the **Get-ADObject** cmdlet to get the object, and then passes the object to the current cmdlet by using the pipeline operator.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

For example, if you want to remove the value 555-222-2222 and add the values 555-222-1111 and 555-222-3333 to Phone-Office-Other attribute (LDAP display name otherTelephone), and add the value 555-222-9999 to Phone-Mobile-Other (LDAP display name otherMobile), set the *Add* and *Remove* parameters as follows:

`-Add @{otherTelephone='555-222-1111', '555-222-3333'; otherMobile='555-222-9999' } -Remove @{otherTelephone='555-222-2222'}`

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

For example, if you want to clear the value for the Phone-Office-Other attribute (LDAP display name otherTelephone) set the *Clear* parameter as follows:

`-Clear otherTelephone`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP display name (**ldapDisplayName**) for this property is description.

The following example shows how to set this parameter to a sample description.

`-Description "Description of the object"`

### -DisplayName

Specifies the display name of the object.
This parameter sets the **DisplayName** property of the object.
The LDAP display name (**ldapDisplayName**) for this property is displayName.

The following example shows how to set this parameter:

`-DisplayName "Patti Fuller Laptop"`

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- Distinguished name
- GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

This example shows how to set this parameter to an **ADObject** object instance named ADObjectInstance:

`-Identity $ADObjectInstance`

### -Instance

Specifies a modified copy of an Active Directory object to use to update the actual Active Directory object.
When you specify this parameter, any modifications made to the modified copy of the object are also made to the corresponding Active Directory object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update Active Directory objects that have been retrieved by using the **Get-ADObject** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

The following is an example of how to use the **Get-ADObject** cmdlet to retrieve an instance of the object.
The object is modified by using the PowerShell command line.
Then the **Set-ADObject** cmdlet saves the changes to the Active Directory object.

Step 1: Get a local instance of the object:

`$ObjectInstance = Get-ADObject -Identity  "CN=someObject, DC=contoso,DC=com"`

Step 2: Modify one or more properties of the object instance:

`$ObjectInstance.Description = "New Description"`

Step3: Save your changes to the object:

`Set-ADObject -Instance $ObjectInstance`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

The following example shows how to set this parameter to $True.

`-ProtectedFromAccidentalDeletion $True`

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

For example, if you want to add the values blue and green and remove the value pink from a property with a LDAP display name of FavColors, set the *Add* and *Remove* parameters as follows:

`-Add @{FavColors=Blue,Green} -Remove {FavColors=Pink}`

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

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

### None or SambaAD.Management.ADObject

An Active Directory object is received by the *Identity* parameter.
Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

An object that was retrieved by using the **Get-ADObject** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADObject

Returns the modified object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Restore-ADObject
