---
source: docset/winserver2025-ps/ActiveDirectory/Revoke-ADAuthenticationPolicySiloAccess.md
online: https://learn.microsoft.com/powershell/module/activedirectory/revoke-adauthenticationpolicysiloaccess
---

# Revoke-ADAuthenticationPolicySiloAccess

## SYNOPSIS

Revokes membership in an authentication policy silo for the specified account.

## DESCRIPTION

The **Revoke-ADAuthenticationPolicySiloAccess** cmdlet revokes the membership in an authentication policy silo for one or more accounts in Active Directory® Domain Services.

The *Identity* parameter specifies the Active Directory Domain Services authentication policy silo that contains the user accounts to remove.
You can identify an authentication policy silo by its distinguished name, GUID or name.
You can also use the *Identity* parameter to specify a variable that contains an authentication policy silo object, or you can use the pipeline operator to pass an authentication policy object to the *Identity* parameter.

The *Account* parameter specifies the users, computers and service accounts to remove from the authentication policy silo specified by the *Identity* parameter.
You can identify a user, computer or service account by its distinguished name, GUID, security identifier (SID), or Security Accounts Manager (SAM) account name.
You can also use the *Account* parameter to specify a variable that contains user, computer, and service account objects.

## EXAMPLES

### Example 1: Revoke access to an authentication policy silo

```powershell
Revoke-ADAuthenticationPolicySiloAccess -Identity AuthenticationPolicySilo01 -Account User01 -Confirm:$False -Server dc1.fabrikam.com
```

This command revokes access to the authentication policy silo named AuthenticationPolicySilo01 for the user account named User01.
Because the *Confirm* parameter is set to $False, no confirmation message appears.

### Example 2: Revoke access to an authentication policy silo for filter matches

```powershell
Get-ADComputer -Filter 'Name -like "newComputer*"' -Server dc1.fabrikam.com | Revoke-ADAuthenticationPolicySiloAccess -Identity AuthenticationPolicySilo02 -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action?
Performing the operation "Set" on target "CN=Silo,CN=AuthN Silos,CN=AuthN PolicyConfiguration,CN=Services,CN=Configuration,DC=DC01,DC=Contoso,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): A
```

This command first uses the **Get-ADComputer** cmdlet to get a list of computers that match the filter specified by the Filter parameter.
The output is then passed to the **Revoke-ADAuthenticationPolicySiloAccess** to remove access to the authentication policy silo named AuthenticationPolicySilo02.
Because the *Confirm* parameter is not specified, a confirmation message appears.

## PARAMETERS

### -Account

Specifies the account to remove from the authentication policy silo.
Specify the account in one of the following formats:

- A distinguished name
- GUID
- security identifier
- SAM account name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

You can also use this parameter to specify a variable that contains user, computer, and service account objects.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an **ADAuthenticationPolicySilo** object.
Specify the authentication policy silo object in one of the following formats:

- A distinguished name
- A GUID
- A name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADAuthenticationPolicySilo

This cmdlet accepts an authentication policy silo object.

## OUTPUTS

### None or SambaAD.Management.ADAuthenticationPolicySilo

This cmdlet returns the modified authentication policy silo object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

## RELATED LINKS

- Grant-ADAuthenticationPolicySiloAccess
