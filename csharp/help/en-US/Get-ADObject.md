---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adobject
---

# Get-ADObject

## SYNOPSIS

Gets one or more Active Directory objects.

## DESCRIPTION

The **Get-ADObject** cmdlet gets an Active Directory object or performs a search to get multiple objects.

The *Identity* parameter specifies the Active Directory object to get.
You can identify the object to get by its distinguished name or GUID.
You can also set the parameter to an Active Directory object variable, such as `$<localADObject>` or pass an object through the pipeline to the *Identity* parameter.

To search for and get more than one object, use the *Filter* or *LDAPFilter* parameters.
The *Filter* parameter uses the PowerShell Expression Language to write query strings for Active Directory.
PowerShell Expression Language syntax provides rich type conversion support for value types received by the *Filter* parameter.
For more information about the *Filter* parameter syntax, type `Get-Help about_ActiveDirectory_Filter`.
If you have existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the *LDAPFilter* parameter.

This cmdlet gets a default set of Active Directory object properties.
To get additional properties use the *Properties* parameter.
For more information about the how to determine the properties for computer objects, see the *Properties* parameter description.

## EXAMPLES

### Example 1: Get the sites for a domain using LDAP filter syntax

```powershell
Get-ADObject -LDAPFilter "(objectClass=site)" -SearchBase 'CN=Configuration,DC=Fabrikam,DC=Com' -Properties CanonicalName -Server dc1.fabrikam.com | FT Name,CanonicalName -A
```

```output
Name CanonicalName
---- -------------
HQ   FABRIKAM.COM/Configuration/Sites/HQ
BO1  FABRIKAM.COM/Configuration/Sites/BO1
BO2  FABRIKAM.COM/Configuration/Sites/BO2
BO3  FABRIKAM.COM/Configuration/Sites/BO3
```

This command displays a list of sites for Fabrikam using the LDAP filter syntax.

### Example 2: Get the sites from the configuration naming context

```powershell
Get-ADObject -Filter 'ObjectClass -eq "site"' -SearchBase 'CN=Configuration,DC=Fabrikam,DC=Com' -Properties siteObjectBL -Server dc1.fabrikam.com | foreach {$_.siteObjectBL}
```

```output
CN=192.167.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.166.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.168.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.165.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.164.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.163.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.162.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.161.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.160.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.159.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.158.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
CN=192.157.1.0/26,CN=Subnets,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM
```

This command gets the **Site** objects from the configuration naming context and displays a list of **siteObjectBL** properties.

### Example 3: Get the object at the root of the domain

```powershell
Get-ADObject -Identity "DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

```output
DistinguishedName Name     ObjectClass ObjectGUID
----------------- ----     ----------- ----------
DC=Fabrikam,DC=com Fabrikam domainDNS   62b2e185-9322-4980-9c93-cf2f8a7c1e47
```

This command gets the **domainDNS** object at the root of the domain partition.

### Example 4: Get the deleted objects of the domain

```powershell
Get-ADObject -Filter 'isDeleted -eq $true -and Name -ne "Deleted Objects"' -IncludeDeletedObjects -Properties lastKnownParent -Server dc1.fabrikam.com
```

This command gets the deleted objects of the domain, the Deleted Objects container left out, with
the container each one was deleted from. A deleted object can be restored with
`Restore-ADObject`, until it becomes a recycled object.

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

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -IncludeDeletedObjects

Indicates that this cmdlet retrieves deleted objects and the deactivated forward and backward links.
When this parameter is specified, the cmdlet uses the following LDAP controls:

- Show Deleted Objects (1.2.840.113556.1.4.417)
- Show Deactivated Links (1.2.840.113556.1.4.2065)

Note: If this parameter is not specified, the cmdlet does not return or operate on deleted objects.

SambaAD: the two controls travel on every **Pull** of a search and on the **Get** of an object, Show Deactivated Links as a non-critical control, which a Samba domain controller without the HardenSamba `harden:recycle bin` option refuses when it is critical, and every object returned carries the **Deleted** property. A samba-adws release up to 1.0.7 does not apply them, and returns no deleted object.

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

Specifies the number of objects to include in one page for an AD DS query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an AD DS query.
If you want to receive all of the objects, set this parameter to $Null (null value).
You can use Ctrl+C to stop the query and return of objects.

The default is $Null.

### -SearchBase

Specifies an Active Directory path to search.

The default value of this parameter is the default naming context of the target domain.

When the value of the *SearchBase* parameter is set to an empty string and you are connected to a global catalog (GC) port, all partitions are searched.
If the value of the *SearchBase* parameter is set to an empty string and you are not connected to a GC port, an error is thrown.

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

### None or SambaAD.Management.ADObject

An Active Directory object is received by the *Identity* parameter.
Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

## OUTPUTS

### SambaAD.Management.ADObject

Returns one or more Active Directory objects.

The **Get-ADObject** cmdlet returns a default set of ADObject property values.
To retrieve additional **ADObject** properties, use the *Properties* parameter of the cmdlet.

To view the properties for an **ADObject** object, see the following examples.
To run these examples, replace \<object\> with an Active Directory object identifier.

To get a list of the default set of properties of an ADObject object, use the following command:

`Get-ADObject`\<object\>`| Get-Member`

To get a list of all the properties of an **ADObject** object, use the following command:

`Get-ADObject`\<object\>`-Properties ALL | Get-Member`

## NOTES

## RELATED LINKS

- Move-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Restore-ADObject
- Set-ADObject
- Sync-ADObject
