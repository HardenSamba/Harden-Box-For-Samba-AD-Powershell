---
source: docset/winserver2025-ps/ActiveDirectory/New-ADClaimType.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adclaimtype
---

# New-ADClaimType

## SYNOPSIS

Creates a new claim type in Active Directory.

## DESCRIPTION

The **New-ADClaimType** cmdlet creates a new claim type in Active Directory.

## EXAMPLES

### Example 1: Create a new user claim type with a display name

```powershell
New-ADClaimType -DisplayName "Title" -SourceAttribute "title" -Server dc1.fabrikam.com
```

This command creates a new user claim type with display name Title that is sourced from the Active Directory attribute **Title**.

### Example 2: Create a new user claim type with a display name

```powershell
$FullTime = New-Object SambaAD.Management.ADSuggestedValueEntry("FTE", "Full-Time", "Full-time employee")
$Intern = New-Object SambaAD.Management.ADSuggestedValueEntry("Intern", "Intern", "Student employee")
$Contractor = New-Object SambaAD.Management.ADSuggestedValueEntry("Contractor", "Contractor", "Contract employee")
New-ADClaimType -DisplayName "Employee Type" -SourceAttribute "employeeType" -SuggestedValues $FullTime,$Intern,$Contractor -Server dc1.fabrikam.com
```

This example creates a new user claim type with display name Employee Type that is sourced from the Active Directory attribute **employeeType**.
The suggested values are set to FTE, Intern, and Contractor.
Applications using this claim type would allow their users to specify one of the suggested values as this claim type's value.

### Example 3: Create a new device claim type with a display name with the source destination

```powershell
New-ADClaimType -DisplayName "Bitlocker Enabled" -SourceOID "1.3.6.1.4.1.311.67.1.1" -Enabled $False -Server dc1.fabrikam.com
```

This command creates a new device claim type with display name Bitlocker Enabled with the source OID 1.3.6.1.4.1.311.67.1.1.
The claim type set to disabled.

### Example 4: Create a new user claim type with a display name that is sourced from an Active Directory attribute

```powershell
New-ADClaimType -DisplayName "Title" -SourceAttribute "title" -ID "ad://ext/title" -Server dc1.fabrikam.com
```

This command creates a new user claim type with display name Title that is sourced from the Active Directory attribute **Title** and ID set to ad://ext/title.

The ID should only be set manually in a multi-forest environment where the same claim type needs to work across forests.
By default, New-ADClaimType generates the ID automatically.
For claim types to be considered identical across forests, their ID must be the same.

## PARAMETERS

### -AppliesToClasses

This parameter is used to specify the security principal classes to which this claim applies.
Possible values for this parameter include the following or any Active Directory type that derives from these base types:

- User
- Computer
- InetOrgPerson
- msDS-ManagedServiceAccount
- msDS-GroupManagedServiceAccount

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -DisplayName

Specifies the display name of the claim type, which must be unique.
The display name of a claim type can be used as an identity in other Active Directory cmdlets.
For example, if the display name of a claim type is Employee Type, then you can use the Get-ADClaimType cmdlet to retrieve the Employee Type claim type.

### -Enabled

Specifies whether the claim type is enabled.

### -ID

Specifies the claim type ID.
This is an optional parameter.
By default, New-ADClaimType generates the ID automatically.

The ID should only be set manually in a multi-forest environment where the same claim types need to work across forests.
For claim types to be considered identical across forests, their ID must be the same.

To specify the ID, the ID string must conform to the following format:

- The ID must have a maximum of 37 characters.
- The ID must have at least one slash (/).
- The ID must have at least one colon before the first slash.
- The ID must not have the slash as the last character.
- The ID must contain valid file characters only.

An example is ad://ext/BusinessImpact.

### -Instance

Specifies an instance of a claim type object to use as a template for a new claim type object.

You can use an instance of an existing claim type object as a template or you can construct a new claim type object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing claim type object as a template for a new object.
To retrieve an instance of an existing claim type object, use a cmdlet such as **Get-ADClaimType**.
Then provide this object to the *Instance* parameter of the **New-ADClaimType** cmdlet to create a new claim type object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new claim type and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADClaimType** cmdlet to create the new claim type object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -IsSingleValued

Specifies whether the claim type is single valued or multi-valued.

### -OtherAttributes

Specifies object attribute values for attributes that are not represented by cmdlet parameters.
You can set one or more parameters at the same time with this parameter.
If an attribute takes more than one value, you can assign multiple values.
To identify an attribute, specify the LDAPDisplayName (**ldapDisplayName**) defined for it in the Active Directory schema.

Syntax:

To specify a single value for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value}`

To specify multiple values for an attribute

`-OtherAttributes @{'AttributeLDAPDisplayName'=value1,value2,...}`

You can specify values for more than one attribute by using semicolons to separate attributes.
The following syntax shows how to set values for multiple attributes:

`-OtherAttributes @{'Attribute1LDAPDisplayName'=value; 'Attribute2LDAPDisplayName'=value1,value2;...}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -RestrictValues

This parameter is used to specify whether the claim type may have values outside of the *SuggestedValues* parameter.
If this is set to true, then the claim should only have values specified in the *SuggestedValues* parameter.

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

Specifies a string that can be used to configure a certificate-based claim type source.
For example, use this parameter to create certificate-based claim types when you want to use smartcard logon claims for authorization decisions.
The *SourceOID* parameter uses the string representation of an object identifier (OID) from the issuance policy found in the certificate and on the certificate template when using Active Directory Certificate Services.
An example of an OID is 1.3.6.1.4.1.311.47.2.5.

### -SourceTransformPolicy

Indicates that the claim type is sourced from the claims transformation policy engine.

### -SuggestedValues

Specifies one or more suggested values for the claim type.
An application may choose to present this list of suggested values for the user to choose from.
When the *RestrictValues* parameter is set to a value of $True, the application should limit the user to selecting values from this list only.

### -ValueType

Specifies the value type for this claim type.
The following are the valid value types:

- Int64
- UInt64
- String
- FQBN
- SID
- Boolean
- OctetString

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
- Remove-ADClaimType
- Set-ADClaimType
