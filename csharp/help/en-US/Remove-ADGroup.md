---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADGroup.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adgroup
---

# Remove-ADGroup

## SYNOPSIS

Removes an Active Directory group.

## DESCRIPTION

The **Remove-ADGroup** cmdlet removes an Active Directory group object.
You can use this cmdlet to remove security and distribution groups.

The *Identity* parameter specifies the Active Directory group to remove.
You can identify a group by its distinguished name, GUID, security identifier, Security Account Manager (SAM) account name, or canonical name.
You can also set the *Identity* parameter to an object variable such as `$<localADGroupObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADGroup** cmdlet to retrieve a group object and then pass the object through the pipeline to the **Remove-ADGroup** cmdlet.

If the **ADGroup** is being identified by its distinguished name, the *Partition* parameter is automatically determined.

## EXAMPLES

### Example 1: Remove a group by name

```powershell
Remove-ADGroup -Identity SanjaysReports -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "CN=SanjayReports,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"):
```

This command removes the group that has SAM account name SanjaysReports.

### Example 2: Get filtered groups and remove them

```powershell
Get-ADGroup -Filter 'Name -like "Sanjay*"' -Server dc1.fabrikam.com | Remove-ADGroup -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "CN=SanjaysReports,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"):
```

This command gets all groups whose name starts with Sanjay and then removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A Security Account Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.
This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADGroup

A group object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADGroupMember
- Get-ADGroup
- Get-ADGroupMember
- New-ADGroup
- Remove-ADGroupMember
- Set-ADGroup
