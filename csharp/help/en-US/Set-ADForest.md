---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADForest.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adforest
---

# Set-ADForest

## SYNOPSIS

Modifies an Active Directory forest.

## DESCRIPTION

The **Set-ADForest** cmdlet modifies the properties of an Active Directory forest.
You can modify commonly used property values by using the cmdlet parameters.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Replace*, *Clear*, and *Remove* parameters.

The *Identity* parameter specifies the Active Directory forest to modify.
You can identify a forest by its fully qualified domain name (FQDN), GUID, DNS host name, or NetBIOS name.
You can also set the *Identity* parameter to an object variable such as `$<localADForestObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADForest** cmdlet to retrieve a forest object and then pass the object through the pipeline to the **Set-ADForest** cmdlet.

The *Instance* parameter provides a way to update a forest object by applying the changes made to a copy of the object.
When you set the *Instance* parameter to a copy of an Active Directory forest object that has been modified, the **Set-ADForest** cmdlet makes the same changes to the original forest object.
To get a copy of the object to modify, use the **Get-ADForest** object.
The *Identity* parameter is not allowed when you use the *Instance* parameter.
For more information about the *Instance* parameter, see the *Instance* parameter description.

## EXAMPLES

### Example 1: Update a property for a forest

```powershell
Set-ADForest -Identity fabrikam.com -UPNSuffixes @{replace="fabrikam.com","fabrikam","corp.fabrikam.com"} -Server dc1.fabrikam.com
```

This command sets the **UPNSuffixes** property for the fabrikam.com forest.

### Example 2: Add a value to a forest property

```powershell
Set-ADForest -Identity fabrikam.com -SPNSuffixes @{add="corp.fabrikam.com"} -Server dc1.fabrikam.com
```

This command adds corp.fabrikam.com to the **SPNSuffixes** property on the forest fabrikam.com.

### Example 3: Update a property for a forest

```powershell
Get-ADForest -Server dc1.fabrikam.com | Set-ADForest -SPNSuffixes @{Add="corp.fabrikam.com";Remove="fabrikam"} -Server dc1.fabrikam.com
```

This command gets the forest of the domain controller dc1.fabrikam.com and updates the **SPNSuffixes** property.

### Example 4: Clear a property for a forest

```powershell
Get-ADForest -Server dc1.fabrikam.com | Set-ADForest -UPNSuffixes $Null -Server dc1.fabrikam.com
```

This command gets the forest of the domain controller dc1.fabrikam.com and clears the **UPNSuffixes** property.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory forest object by providing one of the following attribute values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A fully qualified domain name
- A GUID (objectGUID)
- A DNS host name
- A NetBIOS name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a forest object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -SPNSuffixes

Modifies the list of service principal name (SPN) suffixes of the forest.
This parameter sets the multi-valued **msDS-SPNSuffixes** property of the cross-reference container.
This parameter uses the following syntax to add remove, replace, or clear SPN suffix values.

To add values:

`-SPNSuffixes @{Add=value1,value2,...}`

To remove values:

`-SPNSuffixes @{Remove=value3,value4,...}`

To replace values:

`-SPNSuffixes @{Replace=value1,value2,...}`

To clear all values:

`-SPNSuffixes $Null`

You can specify more than one change by using a list separated by semicolons.
For example, use the following syntax to add and remove SPN suffix values:

`@{Add=value1,value2,...};@{Remove=value3,value4,...}`

The operators are applied in the following sequence:

- Remove
- Add
- Replace

### -UPNSuffixes

Modifies the list of user principal name (UPN) suffixes of the forest.
This parameter sets the multi-valued **msDS-UPNSuffixes** property of the cross-reference container.
This parameter uses the following syntax to add remove, replace, or clear UPN suffix values.

To add values:

`-UPNSuffixes  @{Add=value1,value2,...}`

To remove values:

`-UPNSuffixes @{Remove=value3,value4,...}`

To replace values:

`-UPNSuffixes @{Replace=value1,value2,...}`

To clear all values:

`-UPNSuffixes $Null`

You can specify more than one change by using a list separated by semicolons.
For example, use the following syntax to add and remove UPN suffix values:

`@{Add=value1,value2,...};@{Remove=value3,value4,...}`

The operators are applied in the following sequence:

- Remove
- Add
- Replace

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADForest

A forest object is received by the *Identity* parameter.

A forest object that was retrieved by using the **Get-ADForest** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADForest

Returns the modified forest object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADForest
