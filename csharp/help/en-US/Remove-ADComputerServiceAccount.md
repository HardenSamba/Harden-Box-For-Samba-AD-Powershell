---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADComputerServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adcomputerserviceaccount
---

# Remove-ADComputerServiceAccount

## SYNOPSIS

Removes one or more service accounts from a computer.

## DESCRIPTION

The **Remove-ADComputerServiceAccount** cmdlet removes service accounts from an Active Directory computer.

The *Identity* parameter specifies the Active Directory computer that contains the service accounts to remove.
You can identify a computer by its distinguished name, GUID, security identifier (SID) or Security Accounts Manager (SAM) account name.
You can also set the *Identity* parameter to a computer object variable, such as `$<localComputerobject>`, or pass a computer object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADComputer** cmdlet to retrieve a computer object and then pass the object through the pipeline to the **Remove-ADComputerServiceAccount** cmdlet.

The *ServiceAccount* parameter specifies the service accounts to remove.
You can identify a service account by its distinguished name, GUID, security identifier (SID) or security accounts manager (SAM) account name.
You can also specify service account object variables, such as `$<localServiceAccountObject>`.
If you are specifying more than one service account, use a comma-separated list.

## EXAMPLES

### Example 1: Remove a service account

```powershell
Remove-ADComputerServiceAccount -Identity ComputerAcct1 -ServiceAccount SvcAcct1 -Server dc1.fabrikam.com
```

This command removes a service account SvcAcct1 from a Computer Account ComputerAcct1.

### Example 2: Remove multiple service accounts

```powershell
Remove-ADComputerServiceAccount -Identity ComputerAcct1 -ServiceAccount SvcAcct1,SvcAcct2 -Server dc1.fabrikam.com
```

This command removes service accounts SvcAcct1 and SvcAcct2 from a Computer Account ComputerAcct1.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory computer object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- Security Accounts Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If the identifier given is a distinguished name, the partition to search is computed from that distinguished name.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a computer object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ServiceAccount

Specifies one or more Active Directory service accounts.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADComputer

A computer object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADComputer

Returns an object that represents the modified computer object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADComputerServiceAccount
- Get-ADComputerServiceAccount
- Get-ADComputer
