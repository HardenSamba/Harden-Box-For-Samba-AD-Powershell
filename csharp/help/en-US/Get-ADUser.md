---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADUser.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-aduser
---

# Get-ADUser

## SYNOPSIS

Gets one or more Active Directory users.

## DESCRIPTION

The **Get-ADUser** cmdlet gets a specified user object or performs a search to get multiple user objects.

The *Identity* parameter specifies the Active Directory user to get.
You can identify a user by its distinguished name (DN), GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the parameter to a user object variable such as `$<localUserObject>` or pass a user object through the pipeline to the *Identity* parameter.

To search for and retrieve more than one user, use the *Filter* or *LDAPFilter* parameters.
The *Filter* parameter uses the PowerShell Expression Language to write query strings for Active Directory.
PowerShell Expression Language syntax provides rich type-conversion support for value types received by the *Filter* parameter.
For more information about the *Filter* parameter syntax, type `Get-Help about_ActiveDirectory_Filter`.
If you have existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the *LDAPFilter* parameter.

This cmdlet retrieves a default set of user object properties.
To retrieve additional properties use the _Properties_ parameter.
For more information about how to determine the properties for user objects, see the _Properties_ parameter description.

## EXAMPLES

### Example 1: Get all of the users in a container

```powershell
Get-ADUser -Filter * -SearchBase "OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command gets all users in the container OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM.

### Example 2: Get a filtered list of users

```powershell
Get-ADUser -Filter 'Name -like "*SvcAccount"' -Server dc1.fabrikam.com | Format-Table Name,SamAccountName -A
```

```output
Name             SamAccountName
----             --------------
SQL01 SvcAccount SQL01
SQL02 SvcAccount SQL02
IIS01 SvcAccount IIS01
```

This command gets all users that have a name that ends with SvcAccount.

### Example 3: Get all of the properties for a specified user

```powershell
Get-ADUser -Identity ChewDavid -Properties * -Server dc1.fabrikam.com
```

```output
Surname           : David
Name              : Chew David
UserPrincipalName :
GivenName         : David
Enabled           : False
SamAccountName    : ChewDavid
ObjectClass       : user
SID               : S-1-5-21-2889043008-4136710315-2444824263-3544
ObjectGUID        : e1418d64-096c-4cb0-b903-ebb66562d99d
DistinguishedName : CN=Chew David,OU=NorthAmerica,OU=Sales,OU=UserAccounts,DC=FABRIKAM,DC=COM
```

This command gets all of the properties of the user with the SAM account name ChewDavid.

### Example 4: Get a specified user

```powershell
Get-ADUser -Filter "Name -eq 'ChewDavid'" -SearchBase "OU=UserAccounts,DC=FABRIKAM,DC=COM" -Properties "mail" -Server dc1.fabrikam.com
```

This command gets the user with the name ChewDavid under the organizational unit OU=UserAccounts,DC=FABRIKAM,DC=COM, with its **mail** property.

### Example 5: Get all enabled user accounts

```powershell
Get-ADUser -LDAPFilter '(!userAccountControl:1.2.840.113556.1.4.803:=2)' -Server dc1.fabrikam.com
```

This command gets all enabled user accounts in Active Directory using an LDAP filter.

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

Note: For String parameter type, PowerShell will cast the filter query to a string while processing the command. When using a string variable as a value in the filter component, make sure that it complies with the [PowerShell Quoting Rules](/powershell/module/microsoft.powershell.core/about/about_quoting_rules). For example, if the filter expression is double-quoted, the variable should be enclosed using single quotation marks:
**Get-ADUser -Filter "Name -like '$UserName'"**. On the contrary, if curly braces are used to enclose the filter, the variable should not be quoted at all: **Get-ADUser -Filter {Name -like $UserName}**.

Note: PowerShell wildcards other than \*, such as ?, are not supported by the *Filter* syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory user object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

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

The default is $Null.

### -SearchBase

Specifies an Active Directory path to search under.

The default value of this parameter is the default naming context of the target domain.

When the value of the *SearchBase* parameter is set to an empty string and you are connected to a GC port, all partitions are searched.
If the value of the *SearchBase* parameter is set to an empty string and you are not connected to a GC port, an error is thrown.

### -SearchScope

Specifies the scope of an Active Directory search.
The acceptable values for this parameter are:

- Base or 0
- OneLevel or 1
- Subtree or 2

A SearchScope with a Base value searches only for the given user. If an OU is specified in the SearchBase parameter, no user will be returned by, for example, a specified Filter statement.
A OneLevel query searches the immediate children of that path or object. This option only works when an OU is given as the SearchBase. If a user is given, no results are returned.
A Subtree query searches the current path or object and all children of that path or object.

## INPUTS

### None or SambaAD.Management.ADUser

A user object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADUser

Returns one or more user objects.

This cmdlet returns a default set of **ADUser** property values.
To retrieve additional **ADUser** properties, use the *Properties* parameter.

To get a list of the default set of properties of an **ADUser** object, use the following command:

`Get-ADUser`\<user\>`| Get-Member`

To get a list of the most commonly used properties of an ADUser object, use the following command:

`Get-ADUser`\<user\>`-Properties Extended | Get-Member`

To get a list of all the properties of an **ADUser** object, use the following command:

`Get-ADUser`\<user\>`-Properties * | Get-Member`

## NOTES

## RELATED LINKS

- New-ADUser
- Remove-ADUser
- Set-ADUser
