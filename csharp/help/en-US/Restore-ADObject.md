---
source: docset/winserver2025-ps/ActiveDirectory/Restore-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/restore-adobject
---

# Restore-ADObject

## SYNOPSIS

Restores an Active Directory object.

## DESCRIPTION

The **Restore-ADObject** cmdlet restores a deleted Active Directory object.

The *NewName* parameter specifies the new name for the restored object.
If the *NewName* parameter is not specified, the value of the Active Directory attribute with an Lightweight Directory Access Protocol (LDAP) display name of msDS-lastKnownRDN is used.
The *TargetPath* parameter specifies the new location for the restored object.
If the *TargetPath* is not specified, the value of the Active Directory attribute with an LDAP display name of lastKnownParent is used.

The *Identity* parameter specifies the Active Directory object to restore.
You can identify an object by its distinguished name or GUID.
You can also set the *Identity* parameter to an object variable such as `$<localObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADObject** cmdlet to get a deleted object by specifying the *IncludeDeletedObjects* parameter.
You can then pass the object through the pipeline to the Restore-ADObject cmdlet.

Note: You can get the distinguished names of deleted objects by using the **Get-ADObject** cmdlet with the *IncludeDeletedObjects* parameter specified.

## EXAMPLES

### Example 1: Restore an object by its GUID under a new name and in a new place

```powershell
Restore-ADObject -Identity '613dc90a-2afd-49fb-8bd8-eac48c6ab59f' -NewName 'Kim Abercrombie' -TargetPath 'OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

This command restores the deleted object whose objectGUID is 613dc90a-2afd-49fb-8bd8-eac48c6ab59f,
names it Kim Abercrombie and places it in the Finance organizational unit.

### Example 2: Restore deleted objects found with Get-ADObject

```powershell
Get-ADObject -Filter 'samAccountName -eq "kimab"' -IncludeDeletedObjects -Server dc1.fabrikam.com | Restore-ADObject -Server dc1.fabrikam.com
```

This command finds the deleted user whose SAM account name is kimab and restores it with its last
known name in its last known parent container.

SambaAD restores an object with a WS-Transfer **Put** on the deleted object that removes
**isDeleted** and gives the relative name and the parent, under the Show Deleted control. It needs
a samba-adws release after 1.0.7, which turns that **Put** into the one change a directory takes to
restore an object; an earlier one renames the deleted object instead, which the directory refuses.
Once the Recycle Bin is enabled, a stock Samba domain controller fails to restore; the HardenSamba
Samba build restores as Windows does with `harden:recycle bin = yes` in `smb.conf`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A Security Account Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -NewName

Specifies the new name of the object.
Without it, the object takes back the name in its msDS-LastKnownRDN attribute.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -TargetPath

Specifies the new location for the object.
This location must be the path to a container or organizational unit.
Without it, the object is restored in the container its lastKnownParent attribute names, which
must exist and must not be deleted itself.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADObject

An Active Directory object is received by the *Identity* parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

## OUTPUTS

### None or SambaAD.Management.ADObject

Returns the restored object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* Once the Recycle Bin is enabled, a recycled object, deleted while the Recycle Bin was enabled and
  then kept beyond the deleted object lifetime, or deleted before the Recycle Bin was enabled,
  cannot be restored: the reads carry the Show Deleted control, not Show Recycled, so the domain
  controller does not return it and the cmdlet reports that the object is not found.
* While the Recycle Bin is not enabled, a deleted object, a tombstone, is restored with the
  attributes a tombstone keeps. A Samba domain controller marks such a tombstone **isRecycled**;
  SambaAD does not refuse it for that, and leaves the decision to the domain controller.

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Set-ADObject
