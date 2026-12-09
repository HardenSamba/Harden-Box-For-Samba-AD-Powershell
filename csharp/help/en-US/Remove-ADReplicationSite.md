---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADReplicationSite.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adreplicationsite
---

# Remove-ADReplicationSite

## SYNOPSIS

Deletes the specified replication site object from Active Directory.

## DESCRIPTION

The **Remove-ADReplicationSite** cmdlet deletes a specified replication site object from Active Directory.
If domain controllers are no longer needed in a network location, you can remove them from a site and then delete the site object.
Before deleting the site, you must remove all domain controllers from the site either by removing them entirely or by moving them to a new location.

## EXAMPLES

### Example 1: Remove a specified replication site

```powershell
Remove-ADReplicationSite -Identity "Europe" -Server dc1.fabrikam.com
```

This command removes the site with name Europe.

### Example 2: Get filtered replication sites and remove them

```powershell
Get-ADReplicationSite -Filter "Description -eq 'For testing only.'" -Server dc1.fabrikam.com | Remove-ADReplicationSite -Server dc1.fabrikam.com
```

This command gets the sites that are for testing only and removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A connection name
- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSite

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A Distinguished Name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

## OUTPUTS

### None

## NOTES

* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADReplicationSite
- New-ADReplicationSite
- Set-ADReplicationSite
