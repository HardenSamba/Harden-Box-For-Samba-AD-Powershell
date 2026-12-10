---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADComputer.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adcomputer
---

# Get-ADComputer

## SYNOPSIS

Gets one or more Active Directory computers.

## DESCRIPTION

The `Get-ADComputer` cmdlet gets a computer or performs a search to retrieve multiple computers.

The **Identity** parameter specifies the Active Directory computer to retrieve.
You can identify a computer by its distinguished name, GUID, security identifier
(SID) or Security Accounts Manager (SAM) account name. You can also set the
parameter to a computer object variable, such as `$<localComputerobject>` or
pass a computer object through the pipeline to the **Identity** parameter.

To search for and retrieve more than one computer, use the **Filter** or **LDAPFilter** parameters.
The **Filter** parameter uses the PowerShell Expression Language to write query strings for Active
Directory. PowerShell Expression Language syntax provides rich type conversion support for value
types received by the **Filter** parameter. For more information about the **Filter** parameter
syntax, type `Get-Help`
[about_ActiveDirectory_Filter](/previous-versions/windows/server/hh531527(v=ws.10)). If you have
existing Lightweight Directory Access Protocol (LDAP) query strings, you can use the **LDAPFilter**
parameter.

This cmdlet retrieves a default set of computer object properties. To retrieve additional
properties use the **Properties** parameter. For more information about the how to determine the
properties for computer objects, see the **Properties** parameter description.

## EXAMPLES

### Example 1: Get specific computer that shows all properties

```powershell
Get-ADComputer -Identity "User01-SRV1" -Properties * -Server dc1.fabrikam.com
```

```output
AccountExpirationDate              :
accountExpires                     : 9223372036854775807
AccountLockoutTime                 :
AccountNotDelegated                : False
AllowReversiblePasswordEncryption  : False
BadLogonCount                      :
CannotChangePassword               : False
CanonicalName                      : fabrikam.com/Computers/User01-srv1
Certificates                       : {}
CN                                 : User01-srv1
codePage                           : 0
countryCode                        : 0
Created                            : 3/16/2009 4:15:00 PM
createTimeStamp                    : 3/16/2009 4:15:00 PM
Deleted                            :
Description                        : DisplayName                        :
DistinguishedName                  : CN= User01-srv1,CN=Computers,DC=fabrikam,DC=com
DNSHostName                        : User01-srv1
DoesNotRequirePreAuth              : False
dSCorePropagationData              : {3/16/2009 4:21:51 PM, 12/31/1600 4:00:01 PM}
Enabled                            : True
HomedirRequired                    : False
HomePage                           :
instanceType                       : 0
IPv4Address                        :
IPv6Address                        :
isCriticalSystemObject             : False
isDeleted                          :
LastBadPasswordAttempt             :
LastKnownParent                    :
LastLogonDate                      :
localPolicyFlags                   : 0
Location                           : NA/HQ/Building A
LockedOut                          : False
ManagedBy                          : CN=SQL Administrator 01,OU=UserAccounts,OU=Managed,DC=fabrikam,DC=com
MemberOf                           : {}
MNSLogonAccount                    : False
Modified                           : 3/16/2009 4:23:01 PM
modifyTimeStamp                    : 3/16/2009 4:23:01 PM
msDS-User-Account-Control-Computed : 0
Name                               : User01-srv1
nTSecurityDescriptor               : System.DirectoryServices.ActiveDirectorySecurity
ObjectCategory                     : CN=Computer,CN=Schema,CN=Configuration,DC=fabrikam,DC=com
ObjectClass                        : computer
ObjectGUID                         : 828306a3-8ccd-410e-9537-e6616662c0b0
objectSid                          : S-1-5-21-41432690-3719764436-1984117282-1130
OperatingSystem                    :
OperatingSystemHotfix              :
OperatingSystemServicePack         :
OperatingSystemVersion             :
PasswordExpired                    : False
PasswordLastSet                    :
PasswordNeverExpires               : False
PasswordNotRequired                : False
PrimaryGroup                       : CN=Domain Computers,CN=Users,DC=fabrikam,DC=com
primaryGroupID                     : 515
ProtectedFromAccidentalDeletion    : False
pwdLastSet                         : 0
SamAccountName                     : User01-srv1$
sAMAccountType                     : 805306369
sDRightsEffective                  : 0
ServiceAccount                     : {}
servicePrincipalName               : {MSOLAPSVC.3/User01-SRV1.fabrikam.com:analyze, MSSQLSVC/User01-SRV1.fabrikam.com:1456}
ServicePrincipalNames              : {MSOLAPSVC.3/User01-SRV1.fabrikam.com:analyze, MSSQLSVC/User01-SRV1.fabrikam.com:1456}
SID                                : S-1-5-21-41432690-3719764436-1984117282-1130
SIDHistory                         : {}
TrustedForDelegation               : False
TrustedToAuthForDelegation         : False
UseDESKeyOnly                      : False
userAccountControl                 : 4096
userCertificate                    : {}
UserPrincipalName                  :
uSNChanged                         : 36024
uSNCreated                         : 35966
whenChanged                        : 3/16/2009 4:23:01 PM
whenCreated                        : 3/16/2009 4:15:00 PM
```

This command gets a specific computer showing all the properties.

### Example 2: Get all computers with a name starting with a particular string

```powershell
Get-ADComputer -Filter 'Name -like "User01*"' -Properties IPv4Address -Server dc1.fabrikam.com |
    Format-Table Name, DNSHostName, IPv4Address -AutoSize
```

```output
name        dnshostname            ipv4address
----        -----------            -----------
User01-SRV1 User01-SRV1.User01.com 10.194.99.181
User01-SRV2 User01-SRV2.User01.com 10.194.100.3
```

This command gets all the computers with a name starting with a particular
string and shows the name, DNS hostname, and IPv4 address.

### Example 3: Gets all computers that have changed their password in specific time frame

```powershell
$Date = [DateTime]::Today.AddDays(-90)
Get-ADComputer -Filter 'PasswordLastSet -ge $Date' -Properties PasswordLastSet -Server dc1.fabrikam.com |
    Format-Table Name, PasswordLastSet
```

```output
Name                                                      PasswordLastSet
----                                                      ---------------
USER01-SRV4                                               3/12/2009 6:40:37 PM
USER01-SRV5                                               3/12/2009 7:05:45 PM
```

This command gets all the computers that have changed their password in the last 90 days.

### Example 4: Get computer accounts in a specific location using an LDAPFilter

```powershell
Get-ADComputer -LDAPFilter "(name=*laptop*)" -SearchBase "CN=Computers,DC=User01,DC=com" -Server dc1.user01.com
```

```output
name
----
pattiful-laptop
davidche-laptop
```

This command gets the computer accounts in the location
`CN=Computers,DC=User01,DC=com` that are listed as laptops by using an
**LDAPFilter**.

### Example 5: Get all computer accounts using a filter

```powershell
Get-ADComputer -Filter * -Server dc1.fabrikam.com
```

This command gets all computer accounts.

### Example 6: Get all computers with a name starting with Computer01 or Computer02

```powershell
Get-ADComputer -Filter 'Name -like "Computer01*" -or Name -like "Computer02*"' -Properties IPv4Address -Server dc1.fabrikam.com |
    Format-Table Name, DNSHostName, IPv4Address -AutoSize
```

```output
name        dnshostname            ipv4address
----        -----------            -----------
Computer01-SRV1 Computer01-SRV1.Computer01.com 10.194.99.181
Computer02-SRV2 Computer02-SRV2.Computer02.com 10.194.100.3
```

### Example 7: Get all computers with a name starting with a string AND password last set before 30 days

```powershell
$Date = [DateTime]::Today.AddDays(-30)
Get-ADComputer -Filter 'Name -like "Computer01*" -and PasswordLastSet -ge $Date' -Properties IPv4Address -Server dc1.fabrikam.com |
    Format-Table Name, DNSHostName, IPv4Address -AutoSize
```

```output
name        dnshostname            ipv4address
----        -----------            -----------
Computer01-SRV1 Computer01-SRV1.Computer01.com 10.194.99.181
```

This command shows the name, DNS hostname, and IPv4 address.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory objects. This string
uses the Windows PowerShell Expression Language syntax. The Windows PowerShell
Expression Language syntax provides rich type-conversion support for value types received by the
**Filter** parameter. The syntax uses an in-order representation, which means that the operator is
placed between the operand and the value. For more information about the **Filter** parameter, type
`Get-Help` [about_ActiveDirectory_Filter](/previous-versions/windows/server/hh531527(v=ws.10)).

Syntax:

The following syntax uses Backus-Naur form to show how to use the Windows
PowerShell Expression Language for this parameter.

\<filter\>  ::= "{" \<FilterComponentList\> "}"

\<FilterComponentList\> ::= \<FilterComponent\> | \<FilterComponent\> \<JoinOperator\> \<FilterComponent\> | \<NotOperator\>  \<FilterComponent\>

\<FilterComponent\> ::= \<attr\> \<FilterOperator\> \<value\> | "(" \<FilterComponent\> ")"

\<FilterOperator\> ::= "-eq" | "-le" | "-ge" | "-ne" | "-lt" | "-gt"| "-approx" | "-bor" | "-band" | "-recursivematch" | "-like" | "-notlike"

\<JoinOperator\> ::= "-and" | "-or"

\<NotOperator\> ::= "-not"

\<attr\> ::= \<PropertyName\> | \<LDAPDisplayName of the attribute\>

\<value\>::= \<compare this value with an \<attr\> by using the specified \<FilterOperator\>\>

For a list of supported types for \<value\>, type `Get-Help about_ActiveDirectory_ObjectModel`.

> [!NOTE]
> Wildcards other than `*`, such as `?`, are not supported by the **Filter** syntax.

> [!NOTE]
> To query using LDAP query strings, use the **LDAPFilter** parameter.

### -Identity

Specifies an Active Directory computer object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (`objectGUID`)
- A security identifier (`objectSid`)
- A Security Accounts Manager account name (`sAMAccountName`)

The cmdlet searches the default naming context or partition to find the object.
If the identifier given is a distinguished name, the partition to search is
computed from that distinguished name. If two or more objects are found, the
cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this
parameter to a computer object instance.

### -LDAPFilter

Specifies an LDAP query string that is used to filter Active Directory objects.
You can use this parameter to run your existing LDAP queries. The **Filter**
parameter syntax supports the same functionality as the LDAP syntax. For more
information, see the **Filter** parameter description or type `Get-Help`
[about_ActiveDirectory_Filter](/previous-versions/windows/server/hh531527(v=ws.10)).

### -Properties

Specifies the properties of the output object to retrieve from the server.
Use this parameter to retrieve properties that are not included in the default set.

Specify properties for this parameter as a comma-separated list of names.
To display all of the attributes that are set on the object, specify * (asterisk).

To specify an individual extended property, use the name of the property. For
properties that are not default or extended properties, you must specify the
LDAP display name of the attribute.

To retrieve properties and display them for an object, you can use the `Get-*` cmdlet associated
with the object and pass the output to the `Get-Member` cmdlet.

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory
Domain Services query.

The default is 256 objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query.
If you want to receive all of the objects, set this parameter to $Null (null value).
You can use Ctrl+C to stop the query and return of objects.

The default is $Null.

### -SearchBase

Specifies an Active Directory path to search under.

The default value of this parameter is the default naming context of the target domain.

When the value of the **SearchBase** parameter is set to an empty string and you are connected to a
global catalog port, all partitions are searched. If the value of the **SearchBase** parameter is
set to an empty string and you are not connected to a global catalog port, an error is thrown.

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

### None or SambaAD.Management.ADComputer

A computer object is received by the **Identity** parameter.

## OUTPUTS

### SambaAD.Management.ADComputer

Returns one or more computer objects.

This Get-ADComputer cmdlet returns a default set of **ADComputer** property values.
To retrieve additional **ADComputer** properties, use the **Properties** parameter of this cmdlet.

To view the properties for an **ADComputer** object, see the following examples.
To run these examples, replace `<computer>` with a computer identifier such as
the SAM account name of your local computer.

To get a list of the default set of properties of an ADComputer object, use the following command:

`Get-ADComputer`\<computer\>`| Get-Member`

To get a list of all the properties of an ADComputer object, use the following command:

`Get-ADComputer`\<computer\>`-Properties ALL | Get-Member`

## NOTES

## RELATED LINKS

- Add-ADComputerServiceAccount
- Get-ADComputerServiceAccount
- New-ADComputer
- Remove-ADComputer
- Remove-ADComputerServiceAccount
- Set-ADComputer
