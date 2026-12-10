---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationSiteLinkBridge.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationsitelinkbridge
---

# Get-ADReplicationSiteLinkBridge

## SYNOPSIS

Gets a specific Active Directory site link bridge or a set of site link bridge objects based on a specified filter.

## DESCRIPTION

The **Get-ADReplicationSiteLinkBridge** cmdlet gets a specific Active Directory site link bridge or a set of site link bridge objects based on a specified filter.
A site link bridge connects two or more site links and enables transitivity between site links.
Each site link in a bridge must have a site in common with another site link in the bridge.

## EXAMPLES

### Example 1: Get all site link bridges

```powershell
Get-ADReplicationSiteLinkBridge -Filter * -Server dc1.fabrikam.com
```

This command gets all of the site link bridges.

### Example 2: Get a filtered list of site link bridges

```powershell
Get-ADReplicationSiteLinkBridge -Filter "SiteLinksIncluded -eq 'NorthAmerica-Europe'" -Server dc1.fabrikam.com | FT Name,SiteLinksIncluded -A
```

This command gets all site link bridges that include the site link NorthAmerica-Europe.

### Example 3: Get a specified site link bridge

```powershell
Get-ADReplicationSiteLinkBridge -Identity "NorthAmerica-Asia" -Server dc1.fabrikam.com
```

This command gets the site link bridge with the name NorthAmerica-Asia.

### Example 4: Get the properties of a site link bridge

```powershell
Get-ADReplicationSiteLinkBridge -Identity "NorthAmerica-Asia" -Properties * -Server dc1.fabrikam.com
```

This command gets all of the properties of the site link bridge with the name NorthAmerica-Asia.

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

### None or SambaAD.Management.ADReplicationSiteLinkBridge

A site link bridge object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADReplicationSiteLinkBridge

## NOTES

* By default, the following site link bridge properties are returned:

- Name
- Description
- SiteLinksIncluded
- DN

## RELATED LINKS

- New-ADReplicationSiteLinkBridge
- Remove-ADReplicationSiteLinkBridge
- Set-ADReplicationSiteLinkBridge
