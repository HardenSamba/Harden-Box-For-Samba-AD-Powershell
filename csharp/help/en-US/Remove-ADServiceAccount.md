---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adserviceaccount
---

# Remove-ADServiceAccount

## SYNOPSIS

Removes an Active Directory managed service account or group managed service account object.

## DESCRIPTION

The **Remove-ADServiceAccount** cmdlet removes an Active Directory managed service account.
This cmdlet does not make changes to any computers that use the managed service account.
After this operation, the managed service account no longer exists in the directory, but computers are configured to use the managed service account.

The *Identity* parameter specifies the Active Directory managed service account to remove.
You can identify a managed service account by its distinguished name (DN), GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the *Identity* parameter to a managed service account object variable, such as `$<localServiceAccountObject>`, or you can pass a managed service account object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADServiceAccount** cmdlet to retrieve a managed service account object and then pass the object through the pipeline to the **Remove-ADServiceAccount** cmdlet.

Note: Removing the service account is a different operation than uninstalling the service account locally.

## EXAMPLES

### Example 1: Remove a specified managed service account

```powershell
Remove-ADServiceAccount -Identity SQL-SRV1 -Server dc1.fabrikam.com
```

This command removes the managed service account identified as SQL-SRV1.

### Example 2: Remove a filtered list of managed service accounts

```powershell
Get-ADServiceAccount -Filter "Name -like 'SQL*'" -Server dc1.fabrikam.com | Remove-ADServiceAccount -Server dc1.fabrikam.com
```

This command removes all managed service accounts whose names start with SQL.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADServiceAccount

A managed service account object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADServiceAccount
- Install-ADServiceAccount
- New-ADServiceAccount
- Set-ADServiceAccount
- Uninstall-ADServiceAccount
