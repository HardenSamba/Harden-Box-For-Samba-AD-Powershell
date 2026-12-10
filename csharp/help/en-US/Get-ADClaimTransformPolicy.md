---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADClaimTransformPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adclaimtransformpolicy
---

# Get-ADClaimTransformPolicy

## SYNOPSIS

Returns one or more Active Directory claim transform objects based on a specified filter.

## DESCRIPTION

The `Get-ADClaimTransformPolicy` cmdlet returns one or more Active Directory claim transform objects
based on a specified filter.

## EXAMPLES

### Example 1: Get a list of all claims transformation policies

```powershell
Get-ADClaimTransformPolicy -Filter * -Server dc1.fabrikam.com
```

This command retrieves a list of all claims transformation policies.

### Example 2: Get all the claims transformation policies that are applied to a specific trust

```powershell
$trust = Get-ADTrust -Identity "corp.contoso.com" -Server dc1.contoso.com
$filter = "IncomingTrust -eq '$trust' -or OutgoingTrust -eq '$trust'"
Get-ADClaimTransformPolicy -Filter $filter -Server dc1.contoso.com
```

This example gets all the claims transformation policies that are applied to trusts made with
`corp.contoso.com`.

### Example 3: Get the claims transformation policy with a specify policy name

```powershell
Get-ADClaimTransformPolicy -Identity DenyAllPolicy -Server dc1.fabrikam.com
```

This command gets the claims transformation policy with the name `DenyAllPolicy`.

### Example 4: Get information on claims using a LDAP based query filter

```powershell
Get-ADClaimTransformPolicy -LDAPFilter "(name=DenyAll*)" -Server dc1.fabrikam.com
```

This command gets information on any claims transformation policies using an LDAP-based query filter
that looks for matches where policies have a name that starts with the word `DenyAll`.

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

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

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

## INPUTS

### None or SambaAD.Management.ADClaimTransformPolicy

A claim transform policy object is received by the **Identity** parameter.

## OUTPUTS

### SambaAD.Management.ADClaimTransformPolicy

## NOTES

## RELATED LINKS

- New-ADClaimTransformPolicy
- Remove-ADClaimTransformPolicy
- Set-ADClaimTransformPolicy
