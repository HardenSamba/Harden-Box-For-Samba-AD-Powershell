---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADClaimType.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adclaimtype
---

# Set-ADClaimType

## SYNOPSIS

Modify a claim type in Active Directory.

## DESCRIPTION

The **Set-ADClaimType** cmdlet can be used to modify a claim type in Active Directory.

## EXAMPLES

### Example 1: Set a user claim display name to a source from an Active Directory source

```powershell
Set-ADClaimType -Identity Title -SourceAttribute "title" -Server dc1.fabrikam.com
```

This command sets the user claim type with display name Title to source from the Active Directory attribute **title**.

### Example 2: Set the suggested values of a user claim

```powershell
$FullTime = New-Object SambaAD.Management.ADSuggestedValueEntry("FTE", "Full-Time", "Full-time employee")
$Intern = New-Object SambaAD.Management.ADSuggestedValueEntry("Intern", "Intern", "Student employee")
$Contractor = New-Object SambaAD.Management.ADSuggestedValueEntry("Contractor", "Contractor", "Contract employee")
Set-ADClaimType -Identity "Employee Type" -SuggestedValues $FullTime,$Intern,$Contractor -Server dc1.fabrikam.com
```

This command sets the suggested values of the user claim type with display name Employee Type to FTE, Intern, and Contractor.
Applications using this claim type would allow their users to specify one of the suggested values as this claim type's value.

### Example 3: Set the source OID of a claim type and then disable it

```powershell
Set-ADclaimType -Identity "Bitlocker Enabled" -SourceOID "1.3.6.1.4.1.311.67.1.1" -Enabled $False -Server dc1.fabrikam.com
```

This example sets the source OID of the claim type with display name Bitlocker Enabled to 1.3.6.1.4.1.311.67.1.1, and disables the claim type.

### Example 4: Set a named claim type to source from the claims transformation policy engine

```powershell
Set-ADClaimType -Identity SourceForest -SourceTransformPolicy -Server dc1.fabrikam.com
```

This command sets the claim type named SourceForest to source from the claims transformation policy engine.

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

### -AppliesToClasses

Specifies the names, GUIDs, or distinguished names of the schema classes to which this claim type is applied.

### -Clear

Specifies an array of object properties that are cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

-Clear Attribute1LDAPDisplayName, Attribute2LDAPDisplayName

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

### -DisplayName

Specifies the display name of the claim type.
The display name of the claim type must be unique.
The display name of a claim type can be used as an identity in other Active Directory cmdlets.

### -Enabled

Specifies if the claim type is enabled.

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

Specifies an instance of a claim type object to use as a template for a new claim type object.

You can use an instance of an existing claim type object as a template or you can construct a new claim type object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing claim type object as a template for a new object.
To retrieve an instance of an existing claim type object, use a cmdlet such as **Get-ADClaimType**.
Then provide this object to the *Instance* parameter of the **New-ADClaimType** cmdlet to create a new claim type object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new claim type and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the New-ADClaimType cmdlet to create the new claim type object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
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

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the parameters are applied in the following sequence:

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

When you use the *Add*, *Replace*, *Clear*, and *Remove* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -RestrictValues

This parameter is used to specify whether the claim type may have values outside of the *SuggestedValues* parameter.
If this is set to $True, then the claim should only have values specified in the *SuggestedValues* parameter.
Note that Active Directory does not enforce this restriction.
It is up to the applications that use these claims to enforce the restriction.

### -SourceAttribute

Specifies an Active Directory attribute from which this claim type is based, and from which the claim value is obtained.
The input must be the distinguished name, Name, or GUID of the attribute definition in the schema.

Acceptable values include attributes of the following schema class objects: **User**, **InetOrgPerson**, **Computer**, **ManagedServiceAccount**, **GroupManagedServiceAccount**, and **Auxiliary**, except for the following attributes:

 Attributes marked as defunct in the schema- Blocked attributes such as **dBCSPwd**, **lmPwdHistory**, and **unicodePwd**
 Attributes that are not replicated
 Attributes that are not available on read-only domain controllers
 Attributes with syntaxes not based on the following:

- String Object (DS-DN)
- String (Unicode)
- Boolean
- Integer
- Large Integer
- String (OID)
- String (SD)

### -SourceOID

Specifies a string to use to configure a certificate-based claim type source.
For example, use this parameter to create certificate-based claim types when you want to use smartcard logon claims for authorization decisions.
This parameter uses the string representation of an object identifier (OID) from the issuance policy found in the certificate and on the certificate template when using Active Directory Certificate Services.
An example of an OID is 1.3.6.1.4.1.311.47.2.5.

### -SourceTransformPolicy

Indicates that the claim type is sourced from the claims transformation policy engine.

### -SuggestedValues

Specifies one or more suggested values for the claim type.
An application may choose to present this list of suggested values for the user to choose from.
When *RestrictValues* is set to $True, the application should restrict the user to pick values from this list only.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADClaimType

## OUTPUTS

### None or SambaAD.Management.ADClaimType

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADClaimType
- New-ADClaimType
