---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADCentralAccessRule.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adcentralaccessrule
---

# Set-ADCentralAccessRule

## SYNOPSIS

Modifies a central access rule in Active Directory.

## DESCRIPTION

The **Set-ADCentralAccessRule** cmdlet can be used to modify a central access rule in a central access policy that is stored in Active Directory.

## EXAMPLES

### Example 1: Set a condition on a central access rule

```powershell
$departmentResourceProperty = Get-ADResourceProperty -Identity Department -Server dc1.fabrikam.com
$resourceCondition = "(@RESOURCE." + $departmentResourceProperty.Name + " Contains {`"Finance`"})"
Set-ADCentralAccessRule -Identity "Finance Documents Rule" -ResourceCondition $resourceCondition -Server dc1.fabrikam.com
```

This command sets the central access rule named Finance Documents Rule with a new resource condition.
The resource condition scopes the resources to ones containing the value Finance in their Department resource property.

### Example 2: Set a resource condition and new permissions on a central access rule

```powershell
$CountryClaimType = Get-ADClaimType -Identity Country -Server dc1.fabrikam.com
$DepartmentClaimType = Get-ADClaimType -Identity Department -Server dc1.fabrikam.com
$CountryResourceProperty = Get-ADResourceProperty -Identity Country -Server dc1.fabrikam.com
$DepartmentResourceProperty = Get-ADResourceProperty -Identity Department -Server dc1.fabrikam.com
$FinanceException = Get-ADGroup -Identity FinanceException -Server dc1.fabrikam.com
$FinanceAdmin = Get-ADGroup -Identity FinanceAdmin -Server dc1.fabrikam.com
$ResourceCondition = "(@RESOURCE." + $departmentResourceProperty.Name + " Contains {`"Finance`"})"
$CurrentAcl = "O:SYG:SYD:AR(A;;FA;;;OW)(A;;FA;;;BA)(A;;0x1200a9;;;" + $financeException.SID.Value + ")(A;;0x1301bf;;;" + $FinanceAdmin.SID.Value + ")(A;;FA;;;SY)(XA;;0x1200a9;;;AU;((@USER." + $CountryClaimType.Name + " Any_of @RESOURCE." + $CountryResourceProperty.Name + ") && (@USER." + $DepartmentClaimType.Name + " Any_of @RESOURCE." + $DepartmentResourceProperty.Name + ")))"
Set-ADCentralAccessRule -Identity "Finance Documents Rule" -ResourceCondition $ResourceCondition -CurrentAcl $currentAcl -Server dc1.fabrikam.com
```

This example sets the central access rule named Finance Documents Rule with a new resource condition and new permissions.

The new rule specifies that documents should only be read by members of the Finance department.
Members of the Finance department should only be able to access documents in their own country/region.
Only Finance Administrators should have write access.
The rule allows an exception for members of the FinanceException group.
This group will have read access.

Targeting:

- Resource.Department Contains Finance
- Allow Full control User.MemberOf(FinanceAdmin)

Access rules:

- Allow Read User.Country=Resource.Country AND User.department = Resource.Department
- Allow Full control User.MemberOf(FinanceAdmin)
- Allow Read User.Country=Resource.Country AND User.department = Resource.Department
- Allow Read User.MemberOf(FinanceException)

### Example 3: Set a description on a central access rule

```powershell
Get-ADCentralAccessRule -Identity "Finance Documents Rule" -Server dc1.fabrikam.com | Set-ADCentralAccessRule -Description "For finance documents." -Server dc1.fabrikam.com
```

This command gets the central access rule named Finance Documents Rule, and set the description to For finance documents.

## PARAMETERS

### -Add

Specifies values to add to an object property.
You can use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon..
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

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

### -CurrentAcl

Specifies the currently effective access control list (ACL) of the rule.
The current ACL grants access to target resources once the central access policy containing this rule is published.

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

Specifies a modified copy of an central access rule object to use to update the actual central access rule object.
When this parameter is used, any modifications made to the modified copy of the object are also made to the corresponding central access rule object.
The cmdlet only updates the object properties that have changed.

The *Instance* parameter can only update central access rule objects that have been retrieved by using the **Get-ADCentralAccessRule** cmdlet.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProposedAcl

Specifies the proposed ACL of the central access rule.
The proposed ACL allows an administrator to audit the results of access requests to target resources specified in the resource condition without affecting the current system.
To view the logs, go to Event Viewer or other audit tools to view the logs.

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

### -ResourceCondition

Specifies the resource condition of the central access rule.
The resource condition specifies a list of criteria to scope the resources.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicyEntry

An **ADCentralAccessPolicyEntry** object is received by the *Identity* parameter.

An **ADCentralAccessPolicyEntry** object that was retrieved by using the **Get-ADCentralAccessPolicyEntry** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessPolicyEntry

Returns the modified **ADCentralAccessPolicyEntry** object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADCentralAccessRule
- New-ADCentralAccessRule
- Remove-ADCentralAccessRule
