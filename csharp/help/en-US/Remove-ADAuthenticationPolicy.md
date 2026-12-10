---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADAuthenticationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adauthenticationpolicy
---

# Remove-ADAuthenticationPolicy

## SYNOPSIS

Removes an Active Directory Domain Services authentication policy object.

## DESCRIPTION

The **Remove-ADAuthenticationPolicy** cmdlet removes an Active Directory® Domain Services authentication policy.

The *Identity* parameter specifies the Active Directory Domain Services authentication policy to remove.
You can identify an authentication policy by its distinguished name, GUID or name.
You can also use the *Identity* parameter to specify a variable that contains an authentication policy object, or you can use the pipeline operator to pass an authentication policy object to the *Identity* parameter.

## EXAMPLES

### Example 1: Remove an authentication policy by specifying a name

```powershell
Remove-ADAuthenticationPolicy -Identity AuthenticationPolicy01 -Server dc1.fabrikam.com
```

This command removes the authentication policy specified by the *Identity* parameter.

### Example 2: Remove multiple authentication policies

```powershell
Get-ADAuthenticationPolicy -Filter 'Enforce -eq $false' -Server dc1.fabrikam.com | Remove-ADAuthenticationPolicy -Server dc1.fabrikam.com
```

This command uses the **Get-ADAuthenticationPolicy** cmdlet with the *Filter* parameter to get all authentication policies that are not enforced.
The pipeline operator then passes the result of the filter to the **Remove-ADAuthenticationPolicy** cmdlet.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory Domain Services authentication policy object.
Specify the authentication policy object in one of the following formats:

- A distinguished name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADAuthenticationPolicy

This cmdlet accepts an authentication policy object.

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Get-ADAuthenticationPolicy
- New-ADAuthenticationPolicy
- Set-ADAuthenticationPolicy
