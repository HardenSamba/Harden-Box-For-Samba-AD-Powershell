---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationSite.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationsite
---

# Get-ADReplicationSite

## SYNOPSIS

Returns a specific Active Directory replication site or a set of replication site objects based on a specified filter.

## DESCRIPTION

The **Get-ADReplicationSite** cmdlet returns a specific Active Directory replication site or a set of replication site objects based on a specified filter.
Sites are used in Active Directory to either enable clients to discover network resources (published shares, domain controllers) close to the physical location of a client computer or to reduce network traffic over wide area network (WAN) links.
Sites can also be used to optimize replication between domain controllers.

## EXAMPLES

### Example 1: Get all replication sites

```powershell
Get-ADReplicationSite -Filter * -Server dc1.fabrikam.com
```

This command gets all Active Directory Replication sites.

### Example 2: Get replication sites by flag

```powershell
Get-ADReplicationSite -Filter * -Properties WindowsServer2003KCCSiteLinkBridgingEnabled -Server dc1.fabrikam.com |
    Where-Object WindowsServer2003KCCSiteLinkBridgingEnabled
```

This command gets all sites that have the WindowsServer2003KCCSiteLinkBridgingEnabled flag turned on.
The *Properties* parameter must be set because the **WindowsServer2003KCCSiteLinkBridgingEnabled** property is not retrieved by default.
SambaAD cannot use this property in a filter, because it is stored on the NTDS Site Settings object of the site rather than on the site, so the sites are read with it and selected by **Where-Object**.

### Example 3: Get replication sites by name

```powershell
Get-ADReplicationSite -Identity NorthAmerica -Server dc1.fabrikam.com
```

This command gets the site with name NorthAmerica.

### Example 4: Get replication sites by name and property

```powershell
Get-ADReplicationSite -Identity NorthAmerica -Properties AutomaticInterSiteTopologyGenerationEnabled -Server dc1.fabrikam.com
```

This command gets the **AutomaticInterSiteTopologyGenerationEnabled** property of the site with name NorthAmerica.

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

### None or SambaAD.Management.ADReplicationSite

A site object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADReplicationSite

## NOTES

## RELATED LINKS

- New-ADReplicationSite
- Remove-ADReplicationSite
- Set-ADReplicationSite
