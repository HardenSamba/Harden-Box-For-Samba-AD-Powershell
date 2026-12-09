---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADResourcePropertyList.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adresourcepropertylist
---

# Get-ADResourcePropertyList

## SYNOPSIS

Gets resource property lists from Active Directory.

## DESCRIPTION

The **Get-ADResourcePropertyList** cmdlet gets resource property lists from Active Directory.

## EXAMPLES

### Example 1: Get all resource property lists

```powershell
Get-ADResourcePropertyList -Filter * -Server dc1.fabrikam.com
```

This command gets a list of all resource property lists.

### Example 2: Get all resource property lists with a specified property

```powershell
Get-ADResourcePropertyList -Filter "Members -eq 'Country'" -Server dc1.fabrikam.com
```

This command gets all resource property lists that include the resource property Country.

### Example 3: Get a specified resource property list

```powershell
Get-ADResourcePropertyList -Identity "Global Resource Property List" -Server dc1.fabrikam.com
```

This command gets the global resource property list.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory objects.
This string uses the PowerShell Expression Language syntax.
The PowerShell Expression Language syntax provides rich type-conversion support for value types received by the *Filter* parameter.
The syntax uses an in-order representation, which means that the operator is placed between the operand and the value.
For more information about the Filter parameter, type `Get-Help about_ActiveDirectory_Filter`.

Syntax:
he following syntax uses Backus-Naur form to show how to use the PowerShell Expression Language for this parameter.

\<filter\>  ::= "{" \<FilterComponentList\> "}"

\<FilterComponentList\> ::= \<FilterComponent\> | \<FilterComponent\> \<JoinOperator\> \<FilterComponent\> | \<NotOperator\>  \<FilterComponent\>

\<FilterComponent\> ::= \<attr\> \<FilterOperator\> \<value\> | "(" \<FilterComponent\> ")"

\<FilterOperator\> ::= "-eq" | "-le" | "-ge" | "-ne" | "-lt" | "-gt"| "-approx" | "-bor" | "-band" | "-recursivematch" | "-like" | "-notlike"

\<JoinOperator\> ::= "-and" | "-or"

\<NotOperator\> ::= "-not"

\<attr\> ::= \<PropertyName\> | \<LDAPDisplayName of the attribute\>

\<value\>::= \<compare this value with an \<attr\> by using the specified \<FilterOperator\>\>

For a list of supported types for \<value\>, type `Get-Help about_ActiveDirectory_ObjectModel`.

Note: PowerShell wildcards other than "*", such as "?" are not supported by the Filter syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -LDAPFilter

Specifies an LDAP query string that is used to filter Active Directory objects.
You can use this parameter to run your existing LDAP queries.
The *Filter* parameter syntax supports the same functionality as the LDAP syntax.
For more information, see the Filter parameter description or type `Get-Help about_ActiveDirectory_Filter`.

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

The default is $Null.

## INPUTS

### None or SambaAD.Management.ADResourcePropertyList

## OUTPUTS

### SambaAD.Management.ADResourcePropertyList

## NOTES

## RELATED LINKS

- New-ADResourcePropertyList
- Remove-ADResourcePropertyList
- Set-ADResourcePropertyList
