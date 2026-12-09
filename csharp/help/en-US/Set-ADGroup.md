---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADGroup.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adgroup
---

# Set-ADGroup

## SYNOPSIS

Modifies an Active Directory group.

## DESCRIPTION

The **Set-ADGroup** cmdlet modifies the properties of an Active Directory group.
You can modify commonly used property values by using the cmdlet parameters.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Replace*, *Clear*, and *Remove* parameters.

The *Identity* parameter specifies the Active Directory group to modify.
You can identify a group by its distinguished name, GUID, security identifier, or Security Account Manager (SAM) account name.
You can also set the *Identity* parameter to an object variable such as `$<localGroupObject>`, or you can pass a group object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADGroup** cmdlet to get a group object and then pass the object through the pipeline to the **Set-ADGroup** cmdlet.

The *Instance* parameter provides a way to update a group object by applying the changes made to a copy of the object.
When you set the *Instance* parameter to a copy of an Active Directory group object that has been modified, the **Set-ADGroup** cmdlet makes the same changes to the original group object.
To get a copy of the object to modify, use the **Get-ADGroup** cmdlet.
The *Identity* parameter is not allowed when you use the *Instance* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Set a property for a group

```powershell
Set-ADGroup -Identity "CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com" -Description "Access Group" -PassThru -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
Name              : AccessControl
ObjectClass       : group
ObjectGUID        : d65f5e8f-36da-4390-9840-8b9fde6282fc
SamAccountName    : AccessControl
SID               : S-1-5-21-41432690-3719764436-1984117282-1131
```

This command sets the **Description** property of the group with the distinguished name CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com to Access Group, and returns the group.

### Example 2: Set the description for filtered groups

```powershell
Get-ADGroup -Filter 'name -like "Access*"' -Server dc1.fabrikam.com | Set-ADGroup -Description "Access Group" -Server dc1.fabrikam.com
```

This command modifies the **Description** property on all groups that have a name that starts with Access by using the pipeline operator.

### Example 3: Set a property by specifying an instance

```powershell
$Group = Get-ADGroup -Identity AccessControl -Properties Description -Server dc1.fabrikam.com
$Group.Description = "Access Group"
Set-ADGroup -Instance $Group -PassThru -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=AccessControl,OU=Groups,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
Name              : AccessControl
ObjectClass       : group
ObjectGUID        : d65f5e8f-36da-4390-9840-8b9fde6282fc
SamAccountName    : AccessControl
SID               : S-1-5-21-41432690-3719764436-1984117282-1131
```

This example sets the **Description** property on the AccessControl group by using the *Instance* parameter.
The group is read with its **Description** property first: the object passed to *Instance* can only be given a value for a property it was read with.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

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

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -DisplayName

Specifies the display name of the object.
This parameter sets the **DisplayName** property of the object.
The LDAP display name (**ldapDisplayName**) for this property is displayName.

### -GroupCategory

Specifies the category of the group.
The acceptable values for this parameter are:

- Distribution or 0
- Security or 1

This parameter sets the **GroupCategory** property of the group.
This parameter value combined with other group values sets the LDAP display name (**ldapDisplayName**) attribute named groupType.

### -GroupScope

Specifies the group scope of the group.
The acceptable values for this parameter are:

- DomainLocal or 0
- Global or 1
- Universal or 2

This parameter sets the **GroupScope** property of a group object to the specified value.
The LDAP display name of this property is groupType.

### -HomePage

Specifies the URL of the home page of the object.
This parameter sets the **homePage** property of an Active Directory object.
The LDAP display name (**ldapDisplayName**) for this property is wWWHomePage.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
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

Specifies a modified copy of a group object to use to update the actual Active Directory group object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding Active Directory object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update group objects that have been retrieved by using the **Get-ADGroup** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

### -ManagedBy

Specifies the user or group that manages the object by providing one of the following property values.
Note: The identifier in parentheses is the LDAP display name for the property.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- SAM account name (sAMAccountName)

This parameter sets the Active Directory attribute with an LDAP display name of managedBy.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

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

### -SamAccountName

Specifies the Security Account Manager (SAM) account name of the user, group, computer, or service account.
The maximum length of the description is 256 characters.
To be compatible with older operating systems, create a SAM account name that is 20 characters or less.
This parameter sets the **SAMAccountName** for an account object.
The LDAP display name (**ldapDisplayName**) for this property is sAMAccountName.

Note: If the string value provided is not terminated with a $ (dollar sign) character, the system adds one if necessary.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADGroup

A group object is received by the *Identity* parameter.

A group object that was retrieved by using the **Get-ADGroup** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADGroup

Returns the modified group object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Add-ADGroupMember
- Add-ADPrincipalGroupMembership
- Get-ADGroup
- Get-ADGroupMember
- Get-ADPrincipalGroupMembership
- New-ADGroup
- Remove-ADGroup
- Remove-ADGroupMember
- Remove-ADPrincipalGroupMembership
