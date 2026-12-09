---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADCentralAccessPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adcentralaccesspolicy
---

# Get-ADCentralAccessPolicy

## SYNOPSIS

Retrieves central access policies from Active Directory.

## DESCRIPTION

The `Get-ADCentralAccessPolicy` cmdlet retrieves central access policies from Active Directory.

## EXAMPLES

### Example 1: Get a list off all central access policies

```powershell
Get-ADCentralAccessPolicy -Filter * -Server dc1.fabrikam.com
```

This command retrieves a list of all central access policies.

### Example 2: Get a list of specific central access policies using a filter

```powershell
Get-ADCentralAccessPolicy -Filter "Members -eq 'Finance Documents Rule'" -Server dc1.fabrikam.com
```

This command gets the central access policies that have the central access rule
`Finance Documents Rule` as its members.

### Example 3: Get information for a central access policy for a specific Active Directory object

```powershell
Get-ADCentralAccessPolicy -Identity "Finance Policy" -Server dc1.fabrikam.com
```

This command gets information for a central access policy named `Finance Policy`.

## PARAMETERS

### -Filter

Specifies a query string that retrieves Active Directory Domain Services objects. This string uses
the Windows PowerShell expression language syntax. The Windows PowerShell expression language syntax
provides rich type-conversion support for value types received by the **Filter** parameter.

Specify the **Filter** parameter in one of the following formats:

- To match a single filter element: `{Attribute operator "value"}`
- To match multiple filter elements:
  `{(Attribute1 operator1 "value1") joinOperator (Attribute2 operator2 "value2")}`

Windows PowerShell wildcards other than `*`, such as `?`, are not supported by the **Filter**
syntax.

Valid filter operators are:

 `-eq`, `-le`, `-ge`, `-ne`, `-lt`, `-gt`, `-approx`, `-bor`, `-band`, `-recursivematch`, `-like`,
 `-notlike`

Valid join operators are:

`-and`, `-or`

The not operator is `-not`.

For a list of supported types for values, see `about_ActiveDirectory_ObjectModel`. For more
information about the **Filter** parameter, see `about_ActiveDirectory_Filter`.

### -Identity

Specifies an Active Directory object by providing one of the following property values. The
identifier in parentheses is the LDAP display name for the attribute.The acceptable values for this
parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A Security Identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

### -LDAPFilter

Specifies a filter using the LDAP search filter syntax defined in RFC2254 to filter Active Directory
Domain Services objects.

### -Properties

Specifies the properties of the output object to get from the server. Use this parameter to get
properties that are not included in the default set.

Specify the properties to get as a comma separated list of names. To display
all of the properties that are set on the object, specify an asterisk (`*`) wildcard.

To specify an individual extended property, use the name of the property. For properties that are
not default or extended properties, you must specify the LDAP display name of the attribute.

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services
query. The default value is `256` objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query. If
you want to get all of the objects, set this parameter to `$null`. You can use Ctrl+C to stop the
query and the return of objects.

The default value is `$null`.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An **ADCentralAccessPolicy** object is received by the **Identity** parameter.

## OUTPUTS

### SambaAD.Management.ADCentralAccessPolicy

This cmdlet returns one or more **ADCentralAccessPolicy** objects.

The cmdlet returns a default set of **ADCentralAccessPolicy** property
values. To retrieve additional **ADCentralAccessPolicy** properties, use the **Properties**
parameter of the cmdlet.

## NOTES

## RELATED LINKS

- New-ADCentralAccessPolicy
- Remove-ADCentralAccessPolicy
- Set-ADCentralAccessPolicy
