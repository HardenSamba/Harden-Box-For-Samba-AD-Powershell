---
source: docset/winserver2025-ps/ActiveDirectory/Show-ADAuthenticationPolicyExpression.md
online: https://learn.microsoft.com/powershell/module/activedirectory/show-adauthenticationpolicyexpression
---

# Show-ADAuthenticationPolicyExpression

## SYNOPSIS

Displays the Edit Access Control Conditions window update or create security descriptor definition language (SDDL) security descriptors.

## DESCRIPTION

The **Show-ADAuthenticationPolicyExpression** cmdlet creates or modifies an SDDL security descriptor using the **Edit Access Control Conditions** window.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Show-ADAuthenticationPolicyExpression -AllowedToAuthenticateFrom -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Show-ADAuthenticationPolicyExpression cannot be carried out against a Samba domain controller: it opens a Windows dialog box.
```

A Samba domain controller cannot back **Show-ADAuthenticationPolicyExpression**, because it opens a Windows dialog box. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Give the condition as SDDL text instead, to the *UserAllowedToAuthenticateFrom*, *ComputerAllowedToAuthenticateTo* and similar parameters of **New-ADAuthenticationPolicy** and **Set-ADAuthenticationPolicy**. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -AllowedToAuthenticateFrom

Indicates that the AllowedToAuthenticateFrom listings for an object are displayed in the **Edit Access Control Conditions** window.

### -AllowedToAuthenticateTo

Indicates that the **AllowedToAuthenticateTo** listings for an object are displayed in the **Edit Access Control Conditions** window.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -SDDL

Specifies the SDDL of the security descriptor.

### -Title

Specifies a title for the SDDL security descriptor.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or System.String

This cmdlet accepts a SDDL security descriptor.

## OUTPUTS

### System.Object

This cmdlet outputs a SDDL security descriptor.

## NOTES

## RELATED LINKS

- New-ADAuthenticationPolicy
