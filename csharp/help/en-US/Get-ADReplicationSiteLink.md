---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationSiteLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationsitelink
---

# Get-ADReplicationSiteLink

## SYNOPSIS

Returns a specific Active Directory site link or a set of site links based on a specified filter.

## DESCRIPTION

The **Get-ADReplicationSiteLink** cmdlet can be used to return a specific Active Directory site link or a set of site links based on a specified filter.
A site link connects two or more sites.
Site links reflect the administrative policy for how sites are to be interconnected and the methods used to transfer replication traffic.
You must connect sites with site links so that domain controllers at each site can replicate Active Directory changes.

## EXAMPLES

### Example 1: Get all replication site links

```powershell
Get-ADReplicationSiteLink -Filter * -Server dc1.fabrikam.com
```

This command gets all the site links.

### Example 2: Get all specified replication site links

```powershell
Get-ADReplicationSiteLink -Filter "SitesIncluded -eq 'NorthAmerica'" -Server dc1.fabrikam.com | Format-Table Name,SitesIncluded -A
```

This command gets all site links that include NorthAmerica.

### Example 3: Get filtered replication site links

```powershell
Get-ADReplicationSiteLink -Filter "Cost -gt 100 -and ReplicationFrequencyInMinutes -lt 15" -Server dc1.fabrikam.com
```

This command gets all site links that have a cost greater than 100 and a replication frequency less than 15 minutes.

### Example 4: Get a replication site link by name

```powershell
Get-ADReplicationSiteLink -Identity "Europe-Asia" -Server dc1.fabrikam.com
```

This command gets the site link with name Europe-Asia.

### Example 5: Get a specified property of a replication site link

```powershell
Get-ADReplicationSiteLink -Identity "Europe-Asia" -Properties ReplicationSchedule -Server dc1.fabrikam.com
```

This command gets the **ReplicationSchedule** property of the site link with the name Europe-Asia.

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

### None or SambaAD.Management.ADReplicationSiteLink

A site link object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADReplicationSiteLink

## NOTES

## RELATED LINKS

- New-ADReplicationSiteLink
- Remove-ADReplicationSiteLink
- Set-ADReplicationSiteLink
