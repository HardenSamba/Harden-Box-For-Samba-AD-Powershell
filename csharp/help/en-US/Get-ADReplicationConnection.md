---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationConnection.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationconnection
---

# Get-ADReplicationConnection

## SYNOPSIS

Returns a specific Active Directory replication connection or a set of AD replication connection objects based on a specified filter.

## DESCRIPTION

The **Get-ADReplicationConnection** cmdlet returns a specific Active Directory replication connection or a set of Active Directory replication connection objects based on a specified filter.
Connections are used to enable domain controllers to replicate with each other.
A connection defines a one-way, inbound route from one domain controller (the source), to another domain controller (the destination).
The Knowledge Consistency Checker (KCC) reuses existing connections where it can, deletes unused connections, and creates new connections if none exist that meet the current need.

## EXAMPLES

### Example 1: Get all replication connections

```powershell
Get-ADReplicationConnection -Filter * -Server dc1.fabrikam.com
```

This command gets all of the replication connections.

### Example 2: Get all replication connections from a specified domain controller

```powershell
Get-ADReplicationConnection -Filter "ReplicateFromDirectoryServer -eq 'corp-DC01'" -Server dc1.fabrikam.com
```

This command gets all replication connections that replicate from corp-DC01.

### Example 3: Get a specified replication connection

```powershell
Get-ADReplicationConnection -Identity "5f98e288-19e0-47a0-9677-57f05ed54f6b" -Server dc1.fabrikam.com
```

This command gets the replication connection with the GUID 5f98e288-19e0-47a0-9677-57f05ed54f6b.

### Example 4: Get the properties of a replication connection

```powershell
Get-ADReplicationConnection -Identity "5f98e288-19e0-47a0-9677-57f05ed54f6b" -Properties * -Server dc1.fabrikam.com
```

This command gets all the properties of the replication connection with the GUID 5f98e288-19e0-47a0-9677-57f05ed54f6b.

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

For a list of supported types for \<value\>, see about_ActiveDirectory_ObjectModel.

Note: PowerShell wildcards other than *, such as ?, are not supported by the *Filter* syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Properties

Specifies the properties of the output object to retrieve from the server.
Use this parameter to retrieve properties that are not included in the default set.

Specify properties for this parameter as a comma-separated list of names.
To display all of the attributes that are set on the object, specify * (asterisk).

To specify an individual extended property, use the name of the property.
For properties that are not default or extended properties, you must specify the LDAP display name of the attribute.

To retrieve properties and display them for an object, you can use the Get-* cmdlet associated with the object and pass the output to the **Get-Member** cmdlet.

## INPUTS

### None or SambaAD.Management.ADReplicationConnection

A connection object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADReplicationConnection

## NOTES

## RELATED LINKS

- Set-ADReplicationConnection
