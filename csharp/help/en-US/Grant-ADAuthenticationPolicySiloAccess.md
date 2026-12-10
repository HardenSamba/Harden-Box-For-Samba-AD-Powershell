---
source: docset/winserver2025-ps/ActiveDirectory/Grant-ADAuthenticationPolicySiloAccess.md
online: https://learn.microsoft.com/powershell/module/activedirectory/grant-adauthenticationpolicysiloaccess
---

# Grant-ADAuthenticationPolicySiloAccess

## SYNOPSIS

Grants permission to join an authentication policy silo.

## DESCRIPTION

The **Grant-ADAuthenticationPolicySiloAccess** cmdlet grants permission to an account to join an authentication policy silo in Active Directory® Domain Services.

## EXAMPLES

### Example 1: Grant access to an authentication policy silo to a user account

```powershell
Grant-ADAuthenticationPolicySiloAccess -Identity AuthenticationPolicySilo01 -Account User01 -Server dc1.fabrikam.com
```

This command grants access to the authentication policy silo named AuthenticationPolicySilo01 to the user account named User01.

### Example 2: grant access to an authentication policy silo for filter matches

```powershell
Get-ADComputer -Filter 'Name -like "NewComputer*"' -Server dc1.fabrikam.com | Grant-ADAuthenticationPolicySiloAccess -Identity AuthenticationPolicySilo01 -Server dc1.fabrikam.com
```

This example first uses the **Get-ADComputer** cmdlet to get a list of computers that match the filter specified by the Filter parameter.
The output is then passed to the **Grant-ADAuthenticationPolicySiloAccess** cmdlet to grant access to the authentication policy silo named AuthenticationPolicySilo02.

## PARAMETERS

### -Account

Specifies the account to which to grant access to the authentication policy silo.
Specify the account in one of the following formats:

- A distinguished name
- A GUID
- A security identifier
- A SAM account name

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

### SambaAD.Management.ADAccount

### SambaAD.Management.ADAuthenticationPolicySilo

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Revoke-ADAuthenticationPolicySiloAccess
