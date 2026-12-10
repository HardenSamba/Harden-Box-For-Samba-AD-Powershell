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

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Restore-ADObject -Identity '613dc90a-2afd-49fb-8bd8-eac48c6ab59f' -NewName 'Kim Abercrombie' -TargetPath 'OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Restore-ADObject is not implemented in SambaAD yet.
```

SambaAD does not implement **Restore-ADObject** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. Deleted objects are read through the show-deleted control, which samba-adws ignores today, so restoring them waits for the server. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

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
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -TargetPath

Specifies the new location for the object.
This location must be the path to a container or organizational unit.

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

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Set-ADObject
