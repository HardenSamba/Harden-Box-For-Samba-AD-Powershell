---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adobject
---

# Remove-ADObject

## SYNOPSIS

Removes an Active Directory object.

## DESCRIPTION

The **Remove-ADObject** cmdlet removes an Active Directory object.
You can use this cmdlet to remove any type of Active Directory object.

The *Identity* parameter specifies the Active Directory object to remove.
You can identify an object by its distinguished name or GUID.
You can also set the *Identity* parameter to an Active Directory object variable, such as `$<localObject>`, or pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADObject** cmdlet to retrieve an object and then pass the object through the pipeline to the **Remove-ADObject** cmdlet.

If the object you specify to remove has child objects, you must specify the *Recursive* parameter.

## EXAMPLES

### Example 1: Remove an object by distinguished name

```powershell
Remove-ADObject -Identity 'CN=AmyAl-LPTOP,CN=Computers,DC=FABRIKAM,DC=COM' -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "CN=AmyAl-LPTOP,CN=Computers,DC=FABRIKAM,DC=COM".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): y
```

This command removes the object identified by the distinguished name CN=AmyAl-LPTOP,CN=Computers,DC=FABRIKAM,DC=COM.

### Example 2: Remove a container and its children

```powershell
Remove-ADObject -Identity "OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM" -Recursive -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): y
```

This command deletes the container with the distinguished name OU=Finance,OU=UserAccounts,DC=FABRIKAM,DC=COM.
All the children of the container, including the ones that are protected from accidental deletion, are also deleted.

### Example 3: Remove an object by GUID

```powershell
Remove-ADObject -Identity "65511e76-ea80-45e1-bc93-08a78d8c4853" -Confirm:$False -Server dc1.fabrikam.com
```

This command removes the object with the GUID 65511e76-ea80-45e1-bc93-08a78d8c4853 without prompting for confirmation.

### Example 4: Remove a container at the root of the domain

```powershell
Remove-ADObject -Identity "CN=InternalApps,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "CN=InternalApps,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): y
```

This command removes the object with distinguished name CN=InternalApps,DC=Fabrikam,DC=com.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -IncludeDeletedObjects

Specifies that the cmdlet retrieves deleted objects and the deactivated forward and backward links.
When this parameter is specified, the cmdlet uses the following LDAP controls:

- Show Deleted Objects (1.2.840.113556.1.4.417)
- Show Deactivated Links (1.2.840.113556.1.4.2065)

Note: If this parameter is not specified, the cmdlet does not return or operate on deleted objects.

SambaAD: the two controls travel on the reads that find the object and in the body of the **Delete**, Show Deactivated Links as a non-critical control, before the tree-delete control with *Recursive*. Once the Recycle Bin is enabled, the domain controller recycles the deleted object. A samba-adws release up to 1.0.7 forwards only the tree-delete control of a **Delete**, and does not find the deleted object.

### -Recursive

Indicates that this cmdlet removes the object and any children it contains.

Note: Specifying this parameter removes all child objects even if there are objects marked with **ProtectedFromAccidentalDeletion**.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADObject

An Active Directory object is received by the *Identity* parameter.
Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* This cmdlet does not work when connected to a global catalog port.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- New-ADObject
- Rename-ADObject
- Set-ADObject
- Sync-ADObject
