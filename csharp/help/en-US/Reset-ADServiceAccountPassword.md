---
source: docset/winserver2025-ps/ActiveDirectory/Reset-ADServiceAccountPassword.md
online: https://learn.microsoft.com/powershell/module/activedirectory/reset-adserviceaccountpassword
---

# Reset-ADServiceAccountPassword

## SYNOPSIS

Resets the password for a standalone managed service account.

## DESCRIPTION

The **Reset-ADServiceAccountPassword** cmdlet resets the password for the standalone managed service account (MSA) on the local computer.
You must run this cmdlet on the computer where the standalone MSA is installed.
Reset is not supported for group managed service accounts.

The *Identity* parameter specifies the Active Directory standalone MSA that receives the password reset.
You can identify an MSA by its distinguished name (DN), GUID, security identifier (SID) or Security Accounts Manager (SAM) account name.
You can also set the *Identity* parameter to a MSA object variable, such as `$<localServiceAccountObject>`, or pass a MSA object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADServiceAccount** cmdlet to retrieve a standalone MSA object and then pass the object through the pipeline to the **Reset-ADServiceAccountPassword** cmdlet.

Note: When you reset the password for a computer, you also reset all of the standalone MSA passwords for that computer.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Reset-ADServiceAccountPassword -Identity 'SQL-HR-svc-01' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Reset-ADServiceAccountPassword cannot be carried out against a Samba domain controller: it resets the secret held by the local Windows computer's LSA.
```

A Samba domain controller cannot back **Reset-ADServiceAccountPassword**, because it resets the secret held by the local Windows computer's LSA. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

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

### SambaAD.Management.ADServiceAccount

A managed service account object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADServiceAccount
