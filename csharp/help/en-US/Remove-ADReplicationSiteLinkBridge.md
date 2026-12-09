---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADReplicationSiteLinkBridge.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adreplicationsitelinkbridge
---

# Remove-ADReplicationSiteLinkBridge

## SYNOPSIS

Deletes a replication site link bridge from Active Directory.

## DESCRIPTION

The **Remove-ADReplicationSiteLinkBridge** cmdlet deletes a replication site link bridge from Active Directory.
A site link bridge connects two or more site links and enables transitivity between site links.
Each site link in a bridge must have a site in common with another site link in the bridge.

## EXAMPLES

### Example 1: Remove a site link bridge

```powershell
Remove-ADReplicationSiteLinkBridge -Identity "NorthAmerica-Asia" -Server dc1.fabrikam.com
```

This command removes the site link bridge named NorthAmerica-Asia.

### Example 2: Remove a filtered list of site link bridges

```powershell
Get-ADReplicationSiteLinkBridge -Filter "SiteLinksIncluded -eq 'Europe-Asia'" -Server dc1.fabrikam.com | Remove-ADReplicationSiteLinkBridge -Server dc1.fabrikam.com
```

This command gets the site link bridges that include Europe-Asia and removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSiteLinkBridge

A site link bridge object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADReplicationSiteLinkBridge
- New-ADReplicationSiteLinkBridge
- Set-ADReplicationSiteLinkBridge
