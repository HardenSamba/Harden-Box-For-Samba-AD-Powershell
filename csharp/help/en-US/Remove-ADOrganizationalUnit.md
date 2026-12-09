---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADOrganizationalUnit.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adorganizationalunit
---

# Remove-ADOrganizationalUnit

## SYNOPSIS

Removes an Active Directory organizational unit.

## DESCRIPTION

The **Remove-ADOrganizationalUnit** cmdlet removes an Active Directory organizational unit (OU).

The *Identity* parameter specifies the organizational unit to remove.
You can identify an organizational unit by its distinguished name or GUID.
You can also set the parameter to an organizational unit object variable, such as `$<localOrganizationUnitObject>` or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADOrganizationalUnit** cmdlet to retrieve the object and then pass the object through the pipeline to the Remove-ADOrganizationalUnit cmdlet.

If the object you want to remove has child objects, you must specify the *Recursive* parameter.

If the **ProtectedFromAccidentalDeletion** property of the organizational unit object is set to true, the cmdlet returns a terminating error.

## EXAMPLES

### Example 1: Remove an OU and its children

```powershell
Remove-ADOrganizationalUnit -Identity "OU=Accounting,DC=FABRIKAM,DC=COM" -Recursive -Server dc1.fabrikam.com
```

```output
Are you sure you want to remove the item and all its children?
Performing recursive remove on Target: 'OU=Accounting,DC=Fabrikam,DC=com'.
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help
(default is "Y"):y
```

This command removes an OU and all of its children.
If the OU is protected from deletion, then the OU and its children are not deleted.
If the OU is not protected but any of the children are, then the OU and its children are deleted.

### Example 2: Remove on OU by its GUID

```powershell
Remove-ADOrganizationalUnit -Identity "1b228aa5-2c14-48b8-ad8a-2685dc22e055" -Confirm:$False -Server dc1.fabrikam.com
```

This command removes an OU that is specified by its objectGUID and suppresses the confirmation prompt.

### Example 3: Remove a specified OU

```powershell
Remove-ADOrganizationalUnit -Identity "OU=Accounting,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing operation "Remove" on Target "OU=Accounting,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help
(default is "Y"):y
```

This command removes the Accounting OU.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

-A distinguished name
-A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Recursive

Indicates that this cmdlet removes the OU and any child items it contains.
You must specify this parameter to remove an OU that is not empty.

Note: Specifying this parameter removes all child objects of an OU that are marked with **ProtectedFromAccidentalDeletion**.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADOrganizationalUnit

An **ADOrganizationalUnit** object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADOrganizationalUnit
- New-ADOrganizationalUnit
- Set-ADOrganizationalUnit
