---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADCentralAccessPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adcentralaccesspolicy
---

# Set-ADCentralAccessPolicy

## SYNOPSIS

Modifies a central access policy in Active Directory.

## DESCRIPTION

The **Set-ADCentralAccessPolicy** cmdlet can be used to modify a central access policy in Active Directory.

## EXAMPLES

### Example 1: Update a specified central access policy's description

```powershell
Set-ADCentralAccessPolicy "Finance Policy" -Description "For the Finance Department." -Server dc1.fabrikam.com
```

This command updates the central access policy named Finance Policy to include the description For the Finance Department.

### Example 2: Get an existing central access policy and then update its description

```powershell
Get-ADCentralAccessPolicy "Finance Policy" -Server dc1.fabrikam.com | Set-ADCentralAccessPolicy -Description "For the Finance Department." -Server dc1.fabrikam.com
```

This command gets the central access policy named Finance Policy, and then sets its description to For the Finance Department.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon..
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations is performed in the following order:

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

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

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

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Instance

Specifies a modified copy of a central access policy object to use to update the actual central access policy object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding central access policy object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update central access policy objects that have been retrieved by using the **Get-ADCentralAccessPolicy** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters are applied in the following sequence:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Replace

Specifies values for an object property that will replace the current values.
Use this parameter to replace one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Replace @{Attribute1LDAPDisplayName=value[],   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An **ADCentralAccessPolicy** object is received by the *Identity* parameter.

An **ADCentralAccessPolicy** object that was retrieved by using the **Get-ADCentralAccessPolicy** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

Returns the modified **ADCentralAccessPolicy** object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADCentralAccessPolicy
- New-ADCentralAccessPolicy
- Remove-ADCentralAccessPolicy
