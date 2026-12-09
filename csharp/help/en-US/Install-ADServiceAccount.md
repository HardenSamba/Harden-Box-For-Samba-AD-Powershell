---
source: docset/winserver2025-ps/ActiveDirectory/Install-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/install-adserviceaccount
---

# Install-ADServiceAccount

## SYNOPSIS

Installs an Active Directory managed service account on a computer or caches a group managed service account on a computer.

## DESCRIPTION

The **Install-ADServiceAccount** cmdlet installs an existing Active Directory managed service account on the computer on which the cmdlet is run.
This cmdlet verifies that the computer is eligible to host the managed service account.
The cmdlet also makes the required changes locally so that the managed service account password can be managed without requiring any user action.

The *Identity* parameter specifies the Active Directory managed service account to install.
You can identify a managed service account by its distinguished name, GUID, security identifier (SID), or security accounts manager (SAM) account name.
You can also set the parameter to a managed service account object variable, such as `$<localServiceAccountObject>` or pass a managed service account object through the pipeline to the *Identity* parameter.
For example, you can use Get-ADServiceAccount to get a managed service account object and then pass the object through the pipeline to the Install-ADServiceAccount.

The *AccountPassword* parameter allows you to pass a secure string that contains the password of a standalone managed service account and is ignored for group managed service accounts.
Alternatively, you can use *PromptForPassword* parameter to prompt for the standalone managed service account password.
You must enter the password of a standalone managed service account if you want to install an account that you have provisioned.
This is required when you are installing a standalone managed service account on a server located on a segmented network (site) with read-only domain controllers (for example, a perimeter network or DMZ).
In this case you should create the standalone managed service account, link it with the appropriate computer account, and assign a well-known password that must be passed when installing the standalone managed service account on the server on the read-only domain controller site.
If you pass both *AccountPassword* and *PromptForPassword* parameters, the *AccountPassword* parameter takes precedence.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Install-ADServiceAccount -Identity 'SQL-HR-svc-01' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Install-ADServiceAccount cannot be carried out against a Samba domain controller: it configures the local Windows computer's LSA.
```

A Samba domain controller cannot back **Install-ADServiceAccount**, because it configures the local Windows computer's LSA. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -AccountPassword

Specifies the account password as a secure string.
This parameter enables you to specify the password of a standalone managed service account that you have provisioned and is ignored for group managed service accounts.
This is required when you are installing a standalone managed service account on a server located on a segmented network (site) with read-only domain controllers (for example, a perimeter network or DMZ).
In this case you should create the standalone managed service account, link it with the appropriate computer account, and assign a well-known password that must be passed when installing the standalone managed service account on the server on the read-only domain controller site with no access to writable domain controllers.
If you pass both *AccountPassword* and *PromptForPassword* parameters, the *AccountPassword* parameter takes precedence.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Force

Forces installation of the service account.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A security accounts manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -PromptForPassword

Indicates that you can enter the password of a standalone managed service account that you have pre-provisioned and ignored for group managed service accounts.
This is required when you are installing a standalone managed service account on a server located on a segmented network (site) with no access to writable domain controllers, but only read-only domain controllers (RODCs) (e.g.
perimeter network or DMZ).
In this case you should create the standalone managed service account, link it with the appropriate computer account, and assign a well-known password that must be passed when installing the standalone managed service account on the server on the RODC-only site.
If you pass both *AccountPassword* and *PromptForPassword* parameters the *AccountPassword* parameter takes precedence.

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
* This cmdlet must be run from an elevated PowerShell session.
* To successfully install a managed service account, the service account should have the *PrincipalsAllowedToRetrieveManagedPassword* parameter option set first by using either the New-ADServiceAccount or Set-ADServiceAccount cmdlet first. Otherwise, installation will fail.

## RELATED LINKS

- Get-ADServiceAccount
- New-ADServiceAccount
- Remove-ADServiceAccount
- Reset-ADServiceAccountPassword
- Set-ADServiceAccount
- Uninstall-ADServiceAccount
