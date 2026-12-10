---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADClaimType.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adclaimtype
---

# Get-ADClaimType

## SYNOPSIS

Returns a claim type from Active Directory.

## DESCRIPTION

The **Get-ADClaimType** cmdlet returns a claim type defined in Active Directory.

## EXAMPLES

### Example 1: Get a list of all claim types using a filter

```powershell
Get-ADClaimType -Filter * -Server dc1.fabrikam.com
```

This command retrieves a list of all claim types.

### Example 2: Get all the claim types that are sourced from the attribute title.

```powershell
Get-ADClaimType -Filter "SourceAttribute -eq 'title'" -Server dc1.fabrikam.com
```

This command gets all the claim types that are sourced from the attribute title.

### Example 3: Get a claim type with a specified display name

```powershell
Get-ADClaimType -Identity "Employee Type" -Server dc1.fabrikam.com
```

This command gets the claim type with display name Employee Type.

### Example 4: Get all properties of a claim type with a specified display name

```powershell
Get-ADClaimType -Identity "Employee Type" -Properties * -Server dc1.fabrikam.com
```

This command gets all properties of the claim type with display name Employee Type.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory objects.
This string uses the PowerShell Expression Language syntax.
The PowerShell Expression Language syntax provides rich type-conversion support for value types received by the *Filter* parameter.
The syntax uses an in-order representation, which means that the operator is placed between the operand and the value.
For more information about the *Filter* parameter, type `Get-Help about_ActiveDirectory_Filter`.

Syntax:

The following syntax uses Backus-Naur form to show how to use the Windows PowerShell Expression Language for this parameter.

\<filter\>  ::= "{" \<FilterComponentList\> "}"

\<FilterComponentList\> ::= \<FilterComponent\> | \<FilterComponent\> \<JoinOperator\> \<FilterComponent\> | \<NotOperator\>  \<FilterComponent\>

\<FilterComponent\> ::= \<attr\> \<FilterOperator\> \<value\> | "(" \<FilterComponent\> ")"

\<FilterOperator\> ::= "-eq" | "-le" | "-ge" | "-ne" | "-lt" | "-gt"| "-approx" | "-bor" | "-band" | "-recursivematch" | "-like" | "-notlike"

\<JoinOperator\> ::= "-and" | "-or"

\<NotOperator\> ::= "-not"

\<attr\> ::= \<PropertyName\> | \<LDAPDisplayName of the attribute\>

\<value\>::= \<compare this value with an \<attr\> by using the specified \<FilterOperator\>\>

For a list of supported types for \<value\>, see about_ActiveDirectory_ObjectModel.

Note: PowerShell wildcards other than *, such as ?, are not supported by the *Filter* syntax.

Note: To query using Lightweight Directory Access Protocol (LDAP) query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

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

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query.
If you want to receive all of the objects, set this parameter to $Null (null value).
You can use Ctrl+C to stop the query and return of objects.

The default is $null.

## INPUTS

### None or SambaAD.Management.ADClaimType

## OUTPUTS

### SambaAD.Management.ADClaimType

## NOTES

## RELATED LINKS

- New-ADClaimType
- Remove-ADClaimType
- Set-ADClaimType
