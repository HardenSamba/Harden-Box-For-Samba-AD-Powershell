---
source: docset/winserver2025-ps/ActiveDirectory/Uninstall-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/uninstall-adserviceaccount
---

# Uninstall-ADServiceAccount

## SYNOPSIS

Uninstalls an Active Directory managed service account from a computer or removes a cached group managed service account from a computer.

## DESCRIPTION

The **Uninstall-ADServiceAccount** cmdlet removes an Active Directory standalone managed service account (MSA) on the computer on which the cmdlet is run.
For group MSAs, the cmdlet removes the group MSA from the cache.
However, if a service is still using the group MSA and the host has permission to retrieve the password, then a new cache entry is created.
The specified MSA must be installed on the computer.

the *Identity* parameter specifies the Active Directory MSA to uninstall.
You can identify an MSA by its distinguished name (DN), GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the parameter to an MSA object variable, such as `$<localServiceAccountObject>` or pass an MSA object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADServiceAccount** cmdlet to get an MSA object and then pass that object through the pipeline to the **Uninstall-ADServiceAccount** cmdlet.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Uninstall-ADServiceAccount -Identity 'SQL-HR-svc-01' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Uninstall-ADServiceAccount cannot be carried out against a Samba domain controller: it configures the local Windows computer's LSA.
```

A Samba domain controller cannot back **Uninstall-ADServiceAccount**, because it configures the local Windows computer's LSA. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -ForceRemoveLocal

Indicates that you can remove the account from the local security authority (LSA) if there is no access to a writable domain controller.
This is required if you are uninstalling the MSA from a server that is placed in a segmented network such as a perimeter network with access only to a read-only domain controller.
If you specify this parameter and the server has access to a writable domain controller, the account is also un-linked from the computer account in the directory.

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A Distinguished Name
- A GUID (objectGUID)
- A Security Identifier (objectSid)
- A SAM Account Name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADServiceAccount

A managed service account object is received by the *Identity* parameter.
A parameter with name **ForceRemoveLocal** is provided to un-install standalone MSAs on a read-only domain controller site.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADServiceAccount
- Install-ADServiceAccount
- New-ADServiceAccount
- Remove-ADServiceAccount
- Set-ADServiceAccount
