---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADAccountAuthenticationPolicySilo.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adaccountauthenticationpolicysilo
---

# Set-ADAccountAuthenticationPolicySilo

## SYNOPSIS

Modifies the authentication policy or authentication policy silo of an account.

## DESCRIPTION

The **Set-ADAccountAuthenticationPolicySilo** cmdlet modifies the authentication policy or authentication policy silo of an account.
This cmdlet assigns authentication policy silo objects and authentication policy object to an Active Directory Domain Services account.
In order for the account to belong to an authentication policy silo, you must use the **Grant-ADAuthenticationPolicySiloAccess** cmdlet to grant access to the object.

The *Identity* parameter specifies the Active Directory Domain Services authentication policy to modify.
You can identify an authentication policy by its distinguished name, GUID or name.
You can also use the *Identity* parameter to specify a variable that contains an authentication policy object, or you can use the pipeline operator to pass an authentication policy object to the *Identity* parameter.

## EXAMPLES

### Example 1: Assign an authentication policy silo and authentication policy

```powershell
Set-ADAccountAuthenticationPolicySilo -Identity User01 -AuthenticationPolicySilo AuthenticationPolicySilo01 -AuthenticationPolicy AuthenticationPolicy01 -Server dc1.fabrikam.com
```

This example assigns the authentication policy silo named AuthenticationPolicySilo01 and the authentication policy named AuthenticationPolicy01 to the user account named User01.

### Example 2: Assign an authentication policy silo and authentication policy by using a filter

```powershell
Get-ADComputer -Filter 'Name -like "NewComputer*"' -Server dc1.fabrikam.com | Set-ADAccountAuthenticationPolicySilo -AuthenticationPolicySilo AuthenticationPolicySilo02 -AuthenticationPolicy AuthenticationPolicy02 -Server dc1.fabrikam.com
```

This example first uses the **Get-ADComputer** cmdlet to get all computer accounts that match the filter specified by the Filter parameter.
The output of this command is passed to **Set-ADAccountAuthenticationPolicySilo** to assign the authentication policy silo named AuthenticationPolicySilo02 and the authentication policy named AuthenticationPolicy02 to them.

## PARAMETERS

### -AuthenticationPolicy

Specifies an Active Directory Domain Services authentication policy object.
Specify the authentication policy object in one of the following formats:

- A distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -AuthenticationPolicySilo

Specifies an Active Directory Domain Services authentication policy silo object.
Specify the authentication policy silo object in one of the following formats:

- A distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory Domain Services object.
Specify the Active Directory Domain Services object in one of the following formats:

- distinguished name
- GUID
- Name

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

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Grant-ADAuthenticationPolicySiloAccess
