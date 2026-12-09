---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADTrust.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adtrust
---

# Get-ADTrust

## SYNOPSIS

Gets all trusted domain objects in the directory.

## DESCRIPTION

The **Get-ADTrust** cmdlet returns all of the trusted domain objects in the directory.

## EXAMPLES

### Example 1: Get all trusted domain objects in a forest

```powershell
Get-ADTrust -Filter * -Server dc1.fabrikam.com
```

This command gets all of the trusted domain objects in the forest.

### Example 2: Get filtered trusted domain objects

```powershell
Get-ADTrust -Filter "Target -eq 'corp.contoso.com'" -Server dc1.contoso.com
```

This command gets all the trusted domain objects with corp.contoso.com as the trust partner.

### Example 3: Get the specified trusted domain object

```powershell
Get-ADTrust -Identity "corp.contoso.com" -Server dc1.contoso.com
```

This command gets the trusted domain object with name corp.contoso.com.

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

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A Distinguished Name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -InputObject

Specifies an Active Directory input object.
This parameter can accept one of the following object types:

- ADForest
- ADDomain
- ADObject

The cmdlet will retrieve the corresponding **ADTrust** based on the input object specified.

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

## INPUTS

### None or SambaAD.Management.ADTrust

A trusted domain object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADTrust

## NOTES

## RELATED LINKS
