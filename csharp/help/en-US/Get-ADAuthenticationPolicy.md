---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADAuthenticationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adauthenticationpolicy
---

# Get-ADAuthenticationPolicy

## SYNOPSIS

Gets one or more Active Directory Domain Services authentication policies.

## DESCRIPTION

The `Get-ADAuthenticationPolicy` cmdlet gets an authentication policy or performs a search to get
authentication policies.

The **Identity** parameter specifies the Active Directory Domain Services authentication policy to
get. You can identify an authentication policy by its distinguished name, GUID or name. You can also
use the **Identity** parameter to specify a variable that contains an authentication policy object,
or you can use the pipeline operator to pass an authentication policy object to the **Identity**
parameter.

You can search for and use multiple authentication policies by specifying the **Filter** parameter
or the **LDAPFilter** parameter. The **Filter** parameter uses the Windows PowerShell expression
language to write query strings for Active Directory Domain Services. Windows PowerShell expression
language syntax provides rich type conversion support for value types received by the **Filter**
parameter. For more information about the **Filter** parameter syntax, type
`Get-Help  about_ActiveDirectory_Filter`. If you have existing Lightweight Directory Access Protocol
(LDAP) query strings, you can use the **LDAPFilter** parameter.

## EXAMPLES

### Example 1: Get an authentication policy

```powershell
Get-ADAuthenticationPolicy -Identity AuthenticationPolicy01 -Server dc1.fabrikam.com
```

This command gets an authentication policy object by specifying the object name.

### Example 2: Get an authentication policy by using an LDAP filter

```powershell
Get-ADAuthenticationPolicy -LDAPFilter "(name=AuthenticationPolicy*)" -Server dc1.fabrikam.com
```

This command gets all authentication policies that match the LDAP filter specified by the
**LDAPFilter** parameter.

### Example 3: Get an authentication policy by using a filter

```powershell
Get-ADAuthenticationPolicy -Filter "Name -like 'AuthenticationPolicy*'" -Server dc1.fabrikam.com
```

This command gets all authentication policies that match the filter specified by the **Filter**
parameter.

### Example 4: Get all authentication policy objects that match a filter

```powershell
Get-ADAuthenticationPolicy -Filter * -Server dc1.fabrikam.com | Format-Table Name, Enforce -AutoSize
```

```output
Name                   Enforce
----                   -------
AuthenticationPolicy1   False
AuthenticationPolicy2   False
```

This command gets all the authentication policies available. The output is then passed to the
`Format-Table` cmdlet to display the name of the policy and the value for **Enforce** on each
policy.

### Example 5: Get all properties for an authentication policy

```powershell
Get-ADAuthenticationPolicy -Identity "AuthenticationPolicy01" -Properties "*" -Server dc1.fabrikam.com
```

This command gets all properties of the authentication policy specified by the **Identity**
parameter.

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

Specifies an Active Directory Domain Services authentication policy object. Specify the
authentication policy object in one of the following formats:

- A distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

The cmdlet searches the default naming context or partition to find the object. If the cmdlet finds
two or more objects, the cmdlet returns a non-terminating error.

### -LDAPFilter

Specifies a filter using the LDAP search filter syntax defined in RFC2254 to filter Active Directory
Domain Services objects.

### -Properties

Specifies the properties of the output object to get from the server. Use this parameter to get
properties that are not included in the default set.

Specify the properties to get as a comma separated list of names. For properties that are not
default or extended properties, you must specify the LDAP display name of the property. To display
all of the properties that are set on the object, specify an asterisk (`*`) wildcard.

### -ResultPageSize

Specifies the number of objects to include in one page for an Active Directory Domain Services
query. The default value is `256` objects per page.

### -ResultSetSize

Specifies the maximum number of objects to return for an Active Directory Domain Services query. If
you want to get all of the objects, set this parameter to `$null`. You can use Ctrl+C to stop the
query and the return of objects.

The default value is `$null`.

## INPUTS

### None or SambaAD.Management.ADAuthenticationPolicy

This cmdlet accepts an authentication policy object.

## OUTPUTS

### SambaAD.Management.ADAuthenticationPolicy

This cmdlet returns one or more authentication policy objects. This cmdlet returns a default set of
**ADAuthenticationPolicy** property values. To retrieve additional **ADAuthenticationPolicy**
properties, use the **Properties** parameter.

## NOTES

## RELATED LINKS

- New-ADAuthenticationPolicy
- Remove-ADAuthenticationPolicy
- Set-ADAuthenticationPolicy
