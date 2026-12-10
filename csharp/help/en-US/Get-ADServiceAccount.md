---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adserviceaccount
---

# Get-ADServiceAccount

## SYNOPSIS

Gets one or more Active Directory managed service accounts or group managed service accounts.

## DESCRIPTION

The **Get-ADServiceAccount** cmdlet gets a managed service account or performs a search to get managed service accounts.

The **Identity** parameter specifies the Active Directory managed service account to get.
You can identify a managed service account by its distinguished name, GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the parameter to a managed service account object variable, such as `$<localServiceAccountObject>` or pass a managed service account object through the pipeline to the **Identity** parameter.

To search for and retrieve more than one managed service account, use the **Filter** or **LDAPFilter** parameters.
The **Filter** parameter uses the PowerShell Expression Language to write query strings for Active Directory.
PowerShell Expression Language syntax provides rich type conversion support for value types received by the **Filter** parameter.
For more information about the **Filter** parameter syntax, type `Get-Help about_ActiveDirectory_Filter`.
If you have existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the **LDAPFilter** parameter.

This cmdlet gets a default set of managed service account object properties.
To get additional properties use the **Properties** parameter.
For more information about the how to determine the properties for service account objects, see the **Properties** parameter description.

## EXAMPLES

### Example 1: Get a managed service account by its Security Account Manager name

```powershell
Get-ADServiceAccount -Identity service1 -Server dc1.fabrikam.com
```

```output
Enabled           : True
Name              : service1
UserPrincipalName :
SamAccountName    : service1$
ObjectClass       : msDS-ManagedServiceAccount
SID               : S-1-5-21-159507390-2980359153-3438059098-29770
ObjectGUID        : eaa435ee-6ebc-44dd-b4b6-dc1bb5bcd23a
HostComputers     :
DistinguishedName : CN=service1,CN=Managed Service Accounts,DC=contoso,DC=com
```

This command gets a managed service account with SAM account name service1.

### Example 2: Get a managed service account by its SID

```powershell
Get-ADServiceAccount -Identity S-1-5-21-159507390-2980359153-3438059098-29770 -Server dc1.fabrikam.com
```

```output
Enabled           : True
Name              : service1
UserPrincipalName :
SamAccountName    : service1$
ObjectClass       : msDS-ManagedServiceAccount
SID               : S-1-5-21-159507390-2980359153-3438059098-29770
ObjectGUID        : eaa435ee-6ebc-44dd-b4b6-dc1bb5bcd23a
HostComputers     :
DistinguishedName : CN=service1,CN=Managed Service Accounts,DC=contoso,DC=com
```

This command gets the managed service account with SID `S-1-5-21-159507390-2980359153-3438059098-29770`.

### Example 3: Get a filtered list of managed service accounts

```powershell
Get-ADServiceAccount -Filter "HostComputers -eq 'CN=SQL-Server-1, DC=contoso,DC=com'" -Server dc1.contoso.com
```

```output
Enabled           : True
Name              : service1
UserPrincipalName :
SamAccountName    : service1$
ObjectClass       : msDS-ManagedServiceAccount
SID               : S-1-5-21-159507390-2980359153-3438059098-29770
ObjectGUID        : eaa435ee-6ebc-44dd-b4b6-dc1bb5bcd23a
HostComputers     : {CN=SQL-Server-1, DC=contoso,DC=com}
DistinguishedName : CN=service1,CN=Managed Service Accounts,DC=contoso,DC=com
```

This command gets the managed service accounts allowed to be used on the computer `CN=SQL-Server-1,DC=contoso,DC=com`.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory objects.
This string uses the PowerShell Expression Language syntax.
The PowerShell Expression Language syntax provides rich type-conversion support for value types received by the **Filter** parameter.
The syntax uses an in-order representation, which means that the operator is placed between the operand and the value.
For more information about the **Filter** parameter, type `Get-Help about_ActiveDirectory_Filter`.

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

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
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
The **Filter** parameter syntax supports the same functionality as the LDAP syntax.
For more information, see the **Filter** parameter description or type `Get-Help about_ActiveDirectory_Filter`.

### -Properties

Specifies the properties of the output object to retrieve from the server.
Use this parameter to retrieve properties that are not included in the default set.

Specify properties for this parameter as a comma-separated list of names.
To display all of the attributes that are set on the object, specify * (asterisk).

To specify an individual extended property, use the name of the property.
For properties that are not default or extended properties, you must specify the LDAP display name of the attribute.

To retrieve properties and display them for an object, you can use the Get-* cmdlet associated with the object and pass the output to the **Get-Member** cmdlet.
For more information, type `Get-Help Get-Member`.

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query.
If you want to receive all of the objects, set this parameter to `$Null` (null value).
You can use Ctrl+C to stop the query and return of objects.

The default is `$Null`.

### -SearchBase

Specifies an Active Directory path to search under.

The default value of this parameter is the default naming context of the target domain.

When the value of the **SearchBase** parameter is set to an empty string and you are connected to a GC port, all partitions will be searched.
If the value of the **SearchBase** parameter is set to an empty string and you are not connected to a GC port, an error will be thrown.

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

### None or SambaAD.Management.ADServiceAccount

A managed service account object is received by the **Identity** parameter.

## OUTPUTS

### SambaAD.Management.ADServiceAccount

Returns one or more managed service account (MSA) objects.

This cmdlet returns a default set of ADService account property values.
To retrieve additional ADService account properties, use the **Properties** parameter.

## NOTES

## RELATED LINKS

- Install-ADServiceAccount
- New-ADServiceAccount
- Remove-ADServiceAccount
- Set-ADServiceAccount
- Uninstall-ADServiceAccount
