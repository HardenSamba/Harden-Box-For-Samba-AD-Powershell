---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADResourcePropertyValueType.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adresourcepropertyvaluetype
---

# Get-ADResourcePropertyValueType

## SYNOPSIS

Gets a resource property value type from Active Directory.

## DESCRIPTION

The **Get-ADResourcePropertyValueType** cmdlet retrieves a resource property value type from Active Directory.
The resource property value type supports the following Active Directory primitives (**ValueType**, **IsSingleValued**, **RestrictValues**) and a Boolean indicating whether **SuggestedValues** are allowed.

## EXAMPLES

### Example 1: Get all resource property value types

```powershell
Get-ADResourcePropertyValueType -Filter * -Server dc1.fabrikam.com | Format-Table Name
```

This command gets the names of all resource property value types.

### Example 2: Get resource property value types for specified resource properties

```powershell
Get-ADResourcePropertyValueType -Filter "ResourceProperties -eq 'Country' -or ResourceProperties -eq 'Authors'" -Server dc1.fabrikam.com
```

This command gets all resource property value types that the resource properties Country and Authors use.

### Example 3: Get the specified resource property value type

```powershell
Get-ADResourcePropertyValueType -Identity "MS-DS-Text" -Server dc1.fabrikam.com
```

This command gets a resource property value type named MS-DS-Text.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory objects.
This string uses the PowerShell Expression Language syntax.
The PowerShell Expression Language syntax provides rich type-conversion support for value types received by the *Filter* parameter.
The syntax uses an in-order representation, which means that the operator is placed between the operand and the value.
For more information about the *Filter* parameter, type `Get-Help about_ActiveDirectory_Filter`.

Syntax:

The following syntax uses Backus-Naur form to show how to use the PowerShell Expression Language for this parameter.

\<filter\>  ::= "{" \<FilterComponentList\> "}"

\<FilterComponentList\> ::= \<FilterComponent\> | \<FilterComponent\> \<JoinOperator\> \<FilterComponent\> | \<NotOperator\>  \<FilterComponent\>

\<FilterComponent\> ::= \<attr\> \<FilterOperator\> \<value\> | "(" \<FilterComponent\> ")"

\<FilterOperator\> ::= "-eq" | "-le" | "-ge" | "-ne" | "-lt" | "-gt"| "-approx" | "-bor" | "-band" | "-recursivematch" | "-like" | "-notlike"

\<JoinOperator\> ::= "-and" | "-or"

\<NotOperator\> ::= "-not"

\<attr\> ::= \<PropertyName\> | \<LDAPDisplayName of the attribute\>

\<value\>::= \<compare this value with an \<attr\> by using the specified \<FilterOperator\>\>

For a list of supported types for \<value\>, type `Get-Help about_ActiveDirectory_ObjectModel`.

Note: PowerShell wildcards other than *, such as ?, are not supported by the *Filter* syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory user object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -LDAPFilter

Specifies an LDAP query string that is used to filter Active Directory objects.
You can use this parameter to run your existing LDAP queries.
The *Filter* parameter syntax supports the same functionality as the LDAP syntax.
For more information, see the *Filter* parameter description or type `Get-Help about_ActiveDirectory_Filter`.

### -Properties

Specifies the properties of the output object to retrieve from the server.
Use this parameter to retrieve properties that are not included in the default set.

Specify properties for this parameter as a comma-separated list of names.
To display all of the attributes that are set on the object, specify * (asterisk).

To specify an individual extended property, use the name of the property.
For properties that are not default or extended properties, you must specify the LDAP display name of the attribute.

To retrieve properties and display them for an object, you can use the Get-* cmdlet associated with the object and pass the output to the **Get-Member** cmdlet.
For more information, type `Get-Help Get-Member`.

## INPUTS

### None or SambaAD.Management.ADResourcePropertyValueType

## OUTPUTS

### SambaAD.Management.ADResourcePropertyValueType

- Default
- 1 ValueType
- 2 IsSingleValued
- 3 RestrictValues
- 4 AreSuggestedValuesPresent

## NOTES

## RELATED LINKS
