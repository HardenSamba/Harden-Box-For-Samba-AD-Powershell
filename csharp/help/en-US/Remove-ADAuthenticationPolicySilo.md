---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADAuthenticationPolicySilo.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adauthenticationpolicysilo
---

# Remove-ADAuthenticationPolicySilo

## SYNOPSIS

Removes an Active Directory Domain Services authentication policy silo object.

## DESCRIPTION

The **Remove-ADAuthenticationPolicySilo** cmdlet removes an Active Directory® Domain Services authentication policy silo object.

The *Identity* parameter specifies the Active Directory Domain Services authentication policy silo to remove.
You can identify an authentication policy silo by its distinguished name, GUID or name.
You can also use the *Identity* parameter to specify a variable that contains an authentication policy silo object, or you can use the pipeline operator to pass an authentication policy silo object to the *Identity* parameter.

## EXAMPLES

### Example 1: Remove an authentication policy silo object

```powershell
Remove-ADAuthenticationPolicySilo -Identity AuthenticationPolicySilo01 -Server dc1.fabrikam.com
```

This command removes the authentication policy silo object named AuthenticationPolicySilo01.

### Example 2: Remove all authentication policy silo objects that match a filter

```powershell
Get-ADAuthenticationPolicySilo -Filter 'Enforce -eq $False' -Server dc1.fabrikam.com | Remove-ADAuthenticationPolicySilo -Server dc1.fabrikam.com
```

This command uses the Get-ADAuthenticationPolicySilo cmdlet with the Filter parameter to get all authentication policy silos that are not enforced.
The pipeline operator then passes the result of the filter to the **Remove-ADAuthenticationPolicySilo** cmdlet.

### Example 3: Remove all matching authentication policy silos without confirmation

```powershell
Get-ADAuthenticationPolicySilo -Filter 'Enforce -eq $False' -Server dc1.fabrikam.com | Remove-ADAuthenticationPolicySilo -Confirm:$False -Server dc1.fabrikam.com
```

This command uses the **Get-ADAuthenticationPolicySilo** cmdlet with the Filter parameter to get all authentication policy silos that are not enforced.
The pipeline operator then passes the result of the filter to the **Remove-ADAuthenticationPolicySilo** cmdlet.
However, because the *Confirm* parameter is set to $False, no confirmation messages appear.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory Domain Services authentication policy silo object.
Specify the authentication policy silo object in one of the following formats:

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

### None or SambaAD.Management.ADAuthenticationPolicySilo

This cmdlet accepts an authentication policy silo object.

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Get-ADAuthenticationPolicySilo
- New-ADAuthenticationPolicySilo
- Set-ADAuthenticationPolicySilo
