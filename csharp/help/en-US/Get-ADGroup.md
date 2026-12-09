---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADGroup.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adgroup
---

# Get-ADGroup

## SYNOPSIS

Gets one or more Active Directory groups.

## DESCRIPTION

The **Get-ADGroup** cmdlet gets a group or performs a search to retrieve multiple groups from an Active Directory.

The *Identity* parameter specifies the Active Directory group to get.
You can identify a group by its distinguished name (DN), GUID, security identifier (SID), or Security Accounts Manager (SAM) account name.
You can also specify group object variable, such as `$<localGroupObject>`.

To search for and retrieve more than one group, use the *Filter* or *LDAPFilter* parameters.
The *Filter* parameter uses the PowerShell Expression Language to write query strings for Active Directory.
PowerShell Expression Language syntax provides rich type conversion support for value types received by the *Filter* parameter.
For more information about the *Filter* parameter syntax, type `Get-Help about_ActiveDirectory_Filter`.
If you have existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the *LDAPFilter* parameter.

This cmdlet gets a default set of group object properties.
To get additional properties use the *Properties* parameter.
For more information about the how to determine the properties for group objects, see the *Properties* parameter description.

## EXAMPLES

### Example 1: Get a group by SAM account name

```powershell
Get-ADGroup -Identity Administrators -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=Administrators,CN=Builtin,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
Name              : Administrators
ObjectClass       : group
ObjectGUID        : 02ce3874-dd86-41ba-bddc-013f34019978
SamAccountName    : Administrators
SID               : S-1-5-32-544
```

This command gets the group with the SAM account name Administrators.

### Example 2: Get a group by SID

```powershell
Get-ADGroup -Identity S-1-5-32-544 -Properties member -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=Administrators,CN=Builtin,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
member            : {CN=Domain Admins,CN=Users,DC=Fabrikam,DC=com, CN=Enterprise Admins,CN=Users,DC=Fabrikam,DC=com, CN=LabAdmin,CN=Users,DC=Fabrikam,DC=com, C
N=Administrator,CN=Users,DC=Fabrikam,DC=com}
Name              : Administrators
ObjectClass       : group
ObjectGUID        : 02ce3874-dd86-41ba-bddc-013f34019978
SamAccountName    : Administrators
SID               : S-1-5-32-544
```

This command gets the group with SID S-1-5-32-544 and the property member.

### Example 3: Get a group and filter the results

```powershell
Get-ADGroup -Filter 'GroupCategory -eq "Security" -and GroupScope -ne "DomainLocal"' -Server dc1.fabrikam.com
```

This command gets all groups that have a GroupCategory of Security but do not have a GroupScope of DomainLocal.

### Example 4: Get a group from a specified search base and filter the results

```powershell
Get-ADGroup -Filter "GroupScope -eq 'DomainLocal'" -SearchBase "OU=AccountDeptOU,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=AlphaGroup,OU=AccountDeptOU,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
Name              : AlphaGroup
ObjectClass       : group
ObjectGUID        : 6498c9fb-7c62-48fe-9972-1461f7f3dec2
SamAccountName    : AlphaGroup
SID               : S-1-5-21-41432690-3719764436-1984117282-1121

DistinguishedName : CN=BranchOffice1,OU=AccountDeptOU,DC=Fabrikam,DC=com
GroupCategory     : Security
GroupScope        : DomainLocal
Name              : BranchOffice1
ObjectClass       : group
ObjectGUID        : 0b7504c5-482b-4a73-88f5-8a76960e4568
SamAccountName    : BranchOffice1
SID               : S-1-5-21-41432690-3719764436-1984117282-1122

DistinguishedName : CN=AccountLeads,OU=AccountDeptOU,DC=Fabrikam,DC=com
GroupCategory     : Distribution
GroupScope        : DomainLocal
Name              : AccountLeads
ObjectClass       : group
ObjectGUID        : b20c032b-2de9-401a-b48c-341854a37254
SamAccountName    : AccountLeads
SID               : S-1-5-21-41432690-3719764436-1984117282-1123
```

This command gets all the DomainLocal groups under the organizational unit OU=AccountDeptOU,DC=Fabrikam,DC=com.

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

Note: PowerShell wildcards other than \*, such as ?, are not supported by the *Filter* syntax.

Note: To query using LDAP query strings, use the *LDAPFilter* parameter.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A security accounts manager account name (sAMAccountName)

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

Specifies the number of objects to include in one page for an AD DS query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an AD DS query.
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

A Base query searches only the current path or object.
A OneLevel query searches the immediate children of that path or object.
A Subtree query searches the current path or object and all children of that path or object.

### -ShowMemberTimeToLive

Indicates that this cmdlet displays Time to Live (TTL) values for group members.

## INPUTS

### None or SambaAD.Management.ADGroup

A group object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADGroup

Returns one or more group objects.

The **Get-ADGroup** cmdlet returns a default set of **ADGroup** property values.
To retrieve additional **ADGroup** properties, use the *Properties* parameter.

To view the properties for an **ADGroup** object, see the following examples.
To run these examples, replace \<group\> with a group identifier such as Administrators.

To get a list of the default set of properties of an **ADGroup** object, use the following command:

`Get-ADGroup`\<group\>`| Get-Member`

To get a list of all the properties of an **ADGroup** object, use the following command:

`Get-ADGroup`\<group\>`-Properties * | Get-Member`

## NOTES

## RELATED LINKS

- New-ADGroup
- Remove-ADGroup
- Set-ADGroup
