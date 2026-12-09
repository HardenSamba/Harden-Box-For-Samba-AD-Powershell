---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADOptionalFeature.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adoptionalfeature
---

# Get-ADOptionalFeature

## SYNOPSIS

Gets one or more Active Directory optional features.

## DESCRIPTION

The **Get-ADOptionalFeature** cmdlet gets an optional feature or performs a search to retrieve multiple optional features from an Active Directory.

The *Identity* parameter specifies the Active Directory optional feature that you want to get.
You can identify an optional feature by its distinguished name, feature GUID, or object GUID.
You can also set the parameter to an optional feature object variable, such as `$<localOptionalFeatureObject>` or you can pass an optional feature object through the pipeline to the *Identity* parameter.

To search for and retrieve more than one optional feature, use the *Filter* or *LDAPFilter* parameters.
The *Filter* parameter uses the PowerShell Expression Language to write query strings for Active Directory.
PowerShell Expression Language syntax provides rich type conversion support for value types received by the *Filter* parameter.
For more information about the *Filter* parameter syntax, type `Get-Help about_ActiveDirectory_Filter`.
If you have existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the *LDAPFilter* parameter.

This cmdlet gets a default set of optional feature object properties.
To get additional properties use the *Properties* parameter.
For more information about the how to determine the properties for computer objects, see the *Properties* parameter description.

## EXAMPLES

### Example 1: Get all available features in a forest

```powershell
Get-ADOptionalFeature -Filter * -Server dc1.fabrikam.com
```

This command gets all of the available optional features in the current forest.

### Example 2: Get a specified optional feature

```powershell
Get-ADOptionalFeature -Identity 'Recycle Bin Feature' -Server dc1.fabrikam.com
```

This command gets the optional feature with the name Recycle Bin Feature.

### Example 3: Get a feature by its feature GUID

```powershell
Get-ADOptionalFeature -Filter "FeatureGUID -eq '766ddcd8-acd0-445e-f3b9-a7f9b6744f2a'" -Server dc1.fabrikam.com
```

This command gets the optional feature with the feature GUID 766ddcd8-acd0-445e-f3b9-a7f9b6744f2a.
The feature GUID is the **msDS-OptionalFeatureGUID** attribute, which *Identity* does not take: a GUID given to *Identity* is the **objectGUID** of the feature's object.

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

Note: PowerShell wildcards other than asterisk (*), such as question mark (?), are not supported by the *Filter* syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory optional feature object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A fully qualified domain name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an optional feature object instance.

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

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services (AD DS) query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an AD DS query.
If you want to receive all of the objects, set this parameter to $Null (null value).
You can use Ctrl+C to stop the query and return of objects.

The default is $Null.

### -SearchBase

Specifies an Active Directory path to search under.

The default value of this parameter is the default naming context of the target domain.

When the value of the *SearchBase* parameter is set to an empty string and you are connected to a global catalog (GC) port, all partitions are searched.
If the value of the *SearchBase* parameter is set to an empty string and you are not connected to a GC port, an error is thrown.

### -SearchScope

Specifies the scope of an Active Directory search.
The acceptable values for this parameter are:

- Base or 0
- OneLevel or 1
- Subtree or 2

A Base query searches only the current path or object.
A OneLevel query searches the immediate children of that path or object.
A Subtree query searches the current path or object and all children of that path or object.

## INPUTS

### None or SambaAD.Management.ADOptionalFeature

An optional feature object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADOptionalFeature

Returns one or more optional feature objects.

This cmdlet returns a default set of **ADOptionalFeature** property values.
To retrieve additional **ADOptionalFeature** properties, use the *Properties* parameter.

To view the properties for an **ADOptionalFeature** object, see the following examples.
To run these examples, replace \<optional feature\> with an optional feature identifier, such as distinguished name of the optional feature.

To get a list of the default set of properties of an **ADOptionalFeature** object, use the following command:

`Get-ADOptionalFeature`\<optional feature\>`| Get-Member`

To get a list of all the properties of an **ADOptionalFeature** object, use the following command:

`Get-ADOptionalFeature`\<optional feature\>`-Properties ALL | Get-Member`

## NOTES

## RELATED LINKS

- Disable-ADOptionalFeature
- Enable-ADOptionalFeature
