---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADResourcePropertyListMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adresourcepropertylistmember
---

# Add-ADResourcePropertyListMember

## SYNOPSIS

Adds one or more resource properties to a resource property list in Active Directory.

## DESCRIPTION

The `Add-ADResourcePropertyListMember` cmdlet adds one or more resource properties to a resource
property list in Active Directory.

## EXAMPLES

### Example 1: Add members to a resource property list

```powershell
$params = @{
    Identity = 'Global Resource Property List'
    Members = 'Country', 'Authors'
    Server = 'dc1.fabrikam.com'
}
Add-ADResourcePropertyListMember @params
```

This command adds the resource members named `Country` and `Authors` to the list named
`Global Resource Property List`.

### Example 2: Add members to a filtered resource property list

```powershell
Get-ADResourcePropertyList -Filter "Name -like 'Corporate*'" -Server dc1.fabrikam.com |
    Add-ADResourcePropertyListMember -Members Country, Authors -Server dc1.fabrikam.com
```

This command gets any resource property list that has a name that begins with `Corporate` and then
passes it to `Add-ADResourcePropertyListMember`, which then adds the resource properties `Country`
and `Authors` to it.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

### -Members

Specifies a set of **ADResourceProperty** objects in a comma-separated list to add to a resource
property list. To identify each object, use one of the following property values:

- Name
- Distinguished name
- GUID (**objectGUID**)

You can also provide objects to this parameter directly.

You cannot pass objects through the pipeline to this parameter.

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADClaimTypeList

An **ADClaimTypeList** object is received by the **Identity** parameter.

## OUTPUTS

### None or SambaAD.Management.ADClaimTypeList

Returns the modified **ADClaimTypeList** object when the **PassThru** parameter is specified. By
default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Remove-ADResourcePropertyListMember
