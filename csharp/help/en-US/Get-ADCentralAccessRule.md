---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADCentralAccessRule.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adcentralaccessrule
---

# Get-ADCentralAccessRule

## SYNOPSIS

Retrieves central access rules from Active Directory.

## DESCRIPTION

The `Get-ADCentralAccessRule` cmdlet retrieves central access rules from Active Directory.

## EXAMPLES

### Example 1: Get a list of all central access rules

```powershell
Get-ADCentralAccessRule -Filter * -Server dc1.fabrikam.com
```

This command retrieves a list of all central access rules.

### Example 2: Get central access rules that have a specific resource condition

```powershell
Get-ADCentralAccessRule -Filter "ResourceCondition -like '*Department*'" -Server dc1.fabrikam.com
```

This command retrieves the central access rules that have `Department` in its resource condition.

### Example 3: Get a specific central access rule by name

```powershell
Get-ADCentralAccessRule -Identity "Finance Documents Rule" -Server dc1.fabrikam.com
```

This command retrieves a central access rule named `Finance Documents Rule`.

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
identifier in parentheses is the LDAP display name for the attribute. The acceptable values for this
parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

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

### None or SambaAD.Management.ADCentralAccessPolicyEntry

An **ADCentralAccessPolicyEntry** object is received by the **Identity** parameter.

## OUTPUTS

### SambaAD.Management.ADCentralAccessRule

Returns one or more **ADCentralAccessRule** objects.

The cmdlet returns a default set of **ADCentralAccessRule** property
values. To retrieve additional **ADCentralAccessRule** properties, use the **Properties** parameter
of the cmdlet.

## NOTES

## RELATED LINKS

- New-ADCentralAccessRule
- Remove-ADCentralAccessRule
- Set-ADCentralAccessRule
