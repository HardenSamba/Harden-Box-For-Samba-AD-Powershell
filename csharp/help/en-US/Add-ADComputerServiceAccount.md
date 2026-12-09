---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADComputerServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adcomputerserviceaccount
---

# Add-ADComputerServiceAccount

## SYNOPSIS

Adds one or more service accounts to an Active Directory computer.

## DESCRIPTION

The `Add-ADComputerServiceAccount` cmdlet adds one or more computer service accounts to an Active
Directory computer.

The **Computer** parameter specifies the Active Directory computer that will host the new service
accounts. You can identify a computer by its distinguished name, GUID, security identifier (SID) or
Security Accounts Manager (SAM) account name. You can also set the **Computer** parameter to a
computer object variable, such as `$<localComputerobject>`, or pass a computer object through the
pipeline to the **Computer** parameter. For example, you can use the `Get-ADComputer` cmdlet to
retrieve a computer object and then pass the object through the pipeline to the
`Add-ADComputerServiceAccount` cmdlet.

The **ServiceAccount** parameter specifies the service accounts to add. You can identify a service
account by its distinguished name, GUID, Security Identifier (SID) or Security Accounts Manager
(SAM) account name. You can also specify service account object variables, such as
`$<localServiceAccountObject>`. If you are specifying more than one account, use a comma-separated
list.

> [!NOTE]
> Adding a service account is a different operation than installing the service account locally.

## EXAMPLES

### Example 1: Add a service account to a computer

```powershell
Add-ADComputerServiceAccount -Computer ComputerAcct1 -ServiceAccount SvcAcct1 -Server dc1.fabrikam.com
```

This command adds the service account `SvcAcct1` to a Computer Account `ComputerAcct1`.

### Example 2: Add two service accounts to a computer

```powershell
Add-ADComputerServiceAccount -Computer ComputerAcct1 -ServiceAccount SvcAcct1, SvcAcct2 -Server dc1.fabrikam.com
```

This command adds two service accounts, `SvcAcct1` and `SvcAcct2`, to a Computer Account
`ComputerAcct1`.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory computer object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- Security Accounts Manager account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object. If the identifier
given is a distinguished name, the partition to search is computed from that distinguished name. If
two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a
computer object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ServiceAccount

Specifies one or more Active Directory service accounts.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A Security Identifier (**objectSid**)
- SAM account name (**sAMAccountName**)

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADComputer

A computer object is received by the **Computer** parameter.

## OUTPUTS

### None or SambaAD.Management.ADComputer

This cmdlet returns the modified computer object when the **PassThru** parameter is specified. By
default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADComputer
- Get-ADComputerServiceAccount
- Remove-ADComputerServiceAccount
