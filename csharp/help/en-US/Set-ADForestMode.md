---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADForestMode.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adforestmode
---

# Set-ADForestMode

## SYNOPSIS

Sets the forest mode for an Active Directory forest.

## DESCRIPTION

The `Set-ADForestMode` cmdlet sets the forest mode for an Active Directory forest. You specify the
forest mode by setting the **ForestMode** parameter.

The **Identity** parameter specifies the Active Directory forest to modify. You can identify a
forest by its fully qualified domain name (FQDN), GUID, DNS host name, or NetBIOS name. You can
also specify the forest by passing a forest object through the pipeline. For example, you can use
the `Get-ADForest` cmdlet to retrieve a forest object and then pass the object through the
pipeline to the `Set-ADForestMode` cmdlet.

`Set-ADForestMode` prompts for confirmation by default.

## EXAMPLES

### Example 1: Raise the forest mode of a forest

```powershell
Set-ADForestMode -Identity fabrikam.com -ForestMode Windows2016Forest -Server dc1.fabrikam.com
```

This command sets the **ForestMode** to `Windows2016Forest` in the forest `fabrikam.com`.
SambaAD raises the level as `samba-tool domain level raise` does: the level must be above the current one, and at most that of every domain controller and of the domain; a level is never lowered, and only the levels of Windows Server 2003 to 2016 can be set.

### Example 2: Raise the forest mode on the schema master

```powershell
$Forest = Get-ADForest -Server dc1.fabrikam.com
$params = @{
    Identity = $Forest
    Server = $Forest.SchemaMaster
    ForestMode = 'Windows2016Forest'
}
Set-ADForestMode @params
```

This example sets the forest mode of the forest of dc1.fabrikam.com. The set operation targets the
domain controller that holds the schema master flexible single master operation (FSMO) role.

## PARAMETERS

### -ForestMode

Specifies the forest mode for an Active Directory forest. The acceptable values for this parameter
are:

- Windows2000Forest or 0
- Windows2003InterimForest or 1
- Windows2003Forest or 2
- Windows2008Forest or 3
- Windows2008R2Forest or 4
- Windows2012Forest or 5
- Windows2012R2Forest or 6
- Windows2016Forest or 7
- Windows2025Forest or 10

The values are listed in order of functionality from least to most.

### -Identity

Specifies an Active Directory forest object by providing one of the following attribute values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A fully qualified domain name
- A GUID (objectGUID)
- A DNS host name
- A NetBIOS name

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a
forest object instance.

### -PassThru

Returns an object representing the item with which you are working. By default, this cmdlet does
not generate any output.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADForest

You can pipe a forest object to the **Identity** parameter.

## OUTPUTS

### None or SambaAD.Management.ADForest

This cmdlet returns the modified forest object when the **PassThru** parameter is specified. By
default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADForest
