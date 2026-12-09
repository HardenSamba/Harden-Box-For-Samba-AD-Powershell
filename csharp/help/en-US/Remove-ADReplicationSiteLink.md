---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADReplicationSiteLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adreplicationsitelink
---

# Remove-ADReplicationSiteLink

## SYNOPSIS

Deletes an Active Directory site link used to manage replication.

## DESCRIPTION

The **Remove-ADReplicationSiteLink** cmdlet removes a site link object used to manage replication traffic between two sites in your Active Directory installation.
For more information on site links, see [Creating a Site Link Design](https://go.microsoft.com/fwlink/?LinkId=221870) in the TechNet Library: http://go.microsoft.com/fwlink/?LinkId=221870.

## EXAMPLES

### Example 1: Remove a replication site link

```powershell
Remove-ADReplicationSiteLink -Identity "Europe-Asia" -Server dc1.fabrikam.com
```

This command removes the site link with the name Europe-Asia.

### Example 2: Get a filtered list of replication site links and remove them

```powershell
Get-ADReplicationSiteLink -Filter "SitesIncluded -eq 'NorthAmerica'" -Server dc1.fabrikam.com | Remove-ADReplicationSiteLink -Server dc1.fabrikam.com
```

This command gets the site links that include NorthAmerica and removes them.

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

### None or SambaAD.Management.ADReplicationSiteLink

A site link object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADReplicationSiteLink
- New-ADReplicationSiteLink
- Set-ADReplicationSiteLink
