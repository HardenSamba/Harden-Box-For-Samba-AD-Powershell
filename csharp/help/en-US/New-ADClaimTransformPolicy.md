---
source: docset/winserver2025-ps/ActiveDirectory/New-ADClaimTransformPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adclaimtransformpolicy
---

# New-ADClaimTransformPolicy

## SYNOPSIS

Creates a new claim transformation policy object in Active Directory.

## DESCRIPTION

The **New-ADClaimTransformPolicy** cmdlet creates a new claims transformation policy object in Active Directory.
A claims transformation policy object contains a set of rules authored in the transformation rule language.
After creating a policy object, you can link it with a forest trust to apply the claims transformation to the trust.

## EXAMPLES

### Example 1: Create a new claims transformation policy by name that denies all claims

```powershell
New-ADClaimTransformPolicy -Name "DenyAllPolicy" -DenyAll -Server dc1.fabrikam.com
```

This command creates a new claims transformation policy named DenyAllPolicy that denies all claims, both those that are sent as well as those that are received.

### Example 2: Create a new claim transformation policy by name with exclusions

```powershell
New-ADClaimTransformPolicy -Name "AllowAllExceptCompanyAndDepartmentPolicy" -AllowAllExcept Company,Department -Server dc1.fabrikam.com
```

This command creates a new claims transformation policy named AllowAllExceptCompanyAndDepartmentPolicy that allows all claims to be sent or received except for the claims Company and Department.

### Example 3: Create a new claim transformation policy that changes an existing name to a new name

```powershell
New-ADClaimTransformPolicy -Name "HumanResourcesToHrPolicy" -Rule 'C1:[Type=="ad://ext/Department:88ceb0fe88a125db", Value=="Human Resources", ValueType=="string"] => issue(Type=C1.Type, Value="HR", ValueType=C1.ValueType);' -Server dc1.fabrikam.com
```

This command creates a new claims transformation policy named HumanResourcesToHrPolicy that transforms the value Human Resources to HR in the claim Department.

### Example 4: Create a new claims transformation policy by name using a rule specified in a file

```powershell
$Rule = Get-Content -Raw ./rule.txt
New-ADClaimTransformPolicy -Name "MyRule" -Rule $Rule -Server dc1.fabrikam.com
```

This example creates a claims transformation policy named MyRule with the rule specified in the file rule.txt of the current directory.

## PARAMETERS

### -AllowAll

Indicates that the policy sets a claims transformation rule that would allow all claims to be sent or received.

### -AllowAllExcept

Specifies an array of claim types.
When this parameter is specified, the policy sets a claims transformation rule that would allow all claims to be sent or received except for the specified claim types.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DenyAll

Indicates that the policy sets a claims transformation rule that would deny all claims to be sent or received.

### -DenyAllExcept

Specifies an array of claim types.
When this parameter is specified, the policy sets a claims transformation rule that would deny all claims to be sent or received except for the specified claim types.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of an Active Directory object to use as a template for a new claims transformation policy object.

You can use an instance of an existing claims transformation policy object as a template or you can construct a new claims transformation policy object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing claims transformation policy object as a template for a new object.
To retrieve an instance of an existing claims transformation policy object, use  the  Get-ADClaimTransformPolicy cmdlet.
Then provide this object to the *Instance* parameter of the **New-ADClaimTransformPolicy** cmdlet to create a new claims transformation policy object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADClaimsTransformationPolicy** object and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the Instance parameter of the **New-ADClaimTransformPolicy** cmdlet to create the new Active Directory object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Rule

Specifies the claims transformation rule.
To specify the rule, you can either (1) type the rule in a text file, and then pass the file to the cmdlet (recommended), or (2) type the rule inline.

For instance, the following commands demonstrate how to create a new claims transformation policy object with the rule specified in a text file named Rule.txt located in a temporary folder C:\temp.

`$Rule = Get-Content C:\temp\rule.txt`

`New-ADClaimTransformPolicy MyRule -Rule $Rule`

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADClaimTransformPolicy

Specifies a claims transformation policy object that is a template for the new claims transformation policy object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADClaimTransformPolicy

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADClaimTransformPolicy
- Remove-ADClaimTransformPolicy
- Set-ADClaimTransformPolicy
