---
source: docset/winserver2025-ps/ActiveDirectory/New-ADAuthenticationPolicySilo.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adauthenticationpolicysilo
---

# New-ADAuthenticationPolicySilo

## SYNOPSIS

Creates an Active Directory Domain Services authentication policy silo object.

## DESCRIPTION

The **New-ADAuthenticationPolicySilo** cmdlet creates an authentication policy silo object in Active Directory® Domain Services.

## EXAMPLES

### Example 1: Create an authentication policy silo and enforce it

```powershell
New-ADAuthenticationPolicySilo -Name AuthenticationPolicySilo01 -Enforce -Server dc1.fabrikam.com
```

This command creates an authentication policy silo object and enforces it.

### Example 2: Create an authentication policy silo without enforcement

```powershell
New-ADAuthenticationPolicySilo -Name AuthenticationPolicySilo02 -Server dc1.fabrikam.com
```

This command creates an authentication policy silo object but does not enforce it.

## PARAMETERS

### -ComputerAuthenticationPolicy

Specifies the authentication policy that applies to computer accounts.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description for the object.
This parameter sets the value of the description property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Enforce

Indicates that the authentication policy silo is enforced.

### -Instance

Specifies an instance of an **ADAuthenticationPolicySilo** object to use as a template for a new **ADAuthenticationPolicySilo** object.
To get the **ADAuthenticationPolicySilo** object to use as a template, use the Get-ADAuthenticationPolicySilo cmdlet.

### -Name

Specifies the name of the object.
This parameter sets the **Name** property of the Active Directory Domain Services object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -OtherAttributes

Specifies a list of object attribute values for attributes that are not represented by other parameters.
You can set one or more attributes at the same time with this parameter, and if an attribute takes more than one value you can assign multiple values.
To identify an attribute, specify the LDAP display name (**ldapDisplayName**) defined for it in the Active Directory Domain Services schema.

Specify the attribute and the value of the attribute in the following format: @{'AttributeLDAPDisplayName'=value}.

To specify multiple values for an attribute, specify a comma separated list the values for the display name.
You can specify values for more than one attribute by using semicolons to separate attribute value pairs.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Indicates whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -ServiceAuthenticationPolicy

Specifies the authentication policy that applies to managed service accounts.

### -UserAuthenticationPolicy

Specifies the authentication policy that applies to user accounts.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADAuthenticationPolicy

### System.String

### System.Management.Automation.SwitchParameter

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Get-ADAuthenticationPolicySilo
- Remove-ADAuthenticationPolicySilo
- Set-ADAuthenticationPolicySilo
