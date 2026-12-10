---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationSubnet.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationsubnet
---

# Get-ADReplicationSubnet

## SYNOPSIS

Gets one or more Active Directory subnets.

## DESCRIPTION

The **Get-ADReplicationSubnet** cmdlet gets a specific Active Directory subnet or a set of subnets based on a specified filter.
Subnet objects (class subnet) define network subnets in Active Directory.
A network subnet is a segment of a TCP/IP network to which a set of logical IP addresses is assigned.
Subnets group computers in a way that identifies their physical proximity on the network.
Subnet objects in Active Directory are used to map computers to sites.

## EXAMPLES

### Example 1: Get all subnets

```powershell
Get-ADReplicationSubnet -Filter * -Server dc1.fabrikam.com
```

This command gets all of the subnets.

### Example 2: Get subnets in a specified location

```powershell
Get-ADReplicationSubnet -Filter "Location -like '*Japan'" -Server dc1.fabrikam.com
```

This command gets all the subnets in Japan.

### Example 3: Get subnets with a specified name

```powershell
Get-ADReplicationSubnet -Identity "10.0.0.0/25" -Server dc1.fabrikam.com
```

This command gets the subnet with name 10.0.0.0/25.

### Example 4: Get the properties of a specified subnet

```powershell
Get-ADReplicationSubnet -Identity "10.0.0.0/25" -Properties * -Server dc1.fabrikam.com
```

This command gets all of the properties of the subnet identified as 10.0.0.0/25.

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

### None or SambaAD.Management.ADReplicationSubnet

A subnet object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADReplicationSubnet

## NOTES

## RELATED LINKS

- New-ADReplicationSubnet
- Remove-ADReplicationSubnet
- Set-ADReplicationSubnet
