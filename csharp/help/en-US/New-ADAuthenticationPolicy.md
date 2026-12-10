---
source: docset/winserver2025-ps/ActiveDirectory/New-ADAuthenticationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adauthenticationpolicy
---

# New-ADAuthenticationPolicy

## SYNOPSIS

Creates an Active Directory Domain Services authentication policy object.

## DESCRIPTION

The **New-ADAuthenticationPolicy** creates an authentication policy object in Active Directory®
Domain Services.

Commonly used attributes of the object can be specified by the parameters of this cmdlet. To set
attributes for the object that are not represented by the parameters of this cmdlet, specify the
*OtherAttributes* parameter.

You can use the pipeline operator and the Import-Csv cmdlet to pass a list for bulk creation of
objects in the directory. You can also specify a template object by using the *Instance* parameter
to create objects from a template.

## EXAMPLES

### Example 1: Create an authentication policy with a user TGT lifetime

```powershell
New-ADAuthenticationPolicy -Name "AuthenticationPolicy01" -UserTGTLifetimeMins 60 -Server dc1.fabrikam.com
```

This command creates an authentication policy object named AuthenticationPolicy01 and sets the TGT
lifetime for a user account to 60 minutes. Because the *Enforce* parameter is not specified, the
authentication policy created is in audit mode.

### Example 2: Create an enforced authentication policy

```powershell
New-ADAuthenticationPolicy -Name "AuthenticationPolicy02" -Enforce -Server dc1.fabrikam.com
```

This command creates an authentication policy named AuthenticationPolicy02 and enforces it by
specifying the *Enforce* parameter.

### Example 3: Create an authentication policy

```powershell
New-ADAuthenticationPolicy -Name "TestAuthenticationPolicy" -UserAllowedToAuthenticateFrom (Get-Content -Raw ./someFile.txt) -Server dc1.fabrikam.com
```

This command creates an authentication policy named TestAuthenticationPolicy. The
*UserAllowedToAuthenticateFrom* parameter specifies the devices from which users are allowed to
authenticate by an SDDL string in the file named someFile.txt.

## PARAMETERS

### -ComputerAllowedToAuthenticateTo

Specifies the security descriptor definition language (SDDL) string of the security descriptor used
to determine if the computer can authenticate to this account.

### -ComputerTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable ticket granting tickets (TGTs) for computer
accounts.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description for the object. This parameter sets the value of the description property
for the object. The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**)
for this property is description.

### -Enforce

Indicates that the authentication policy is enforced.

### -Instance

Specifies an instance of an **ADAuthenticationPolicy** object to use as a template for a new
**ADAuthenticationPolicy**object. To get the **ADAuthenticationPolicy** object to use as a template,
use the **Get-ADAuthenticationPolicy** cmdlet.

### -Name

Specifies the name of the object. This parameter sets the **Name** property of the Active Directory
Domain Services object. The LDAP display name (**ldapDisplayName**) of this property is name.

### -OtherAttributes

Specifies a list of object attribute values for attributes that are not represented by other
parameters. You can set one or more attributes at the same time with this parameter, and if an
attribute takes more than one value you can assign multiple values. To identify an attribute,
specify the LDAPDisplayName (**ldapDisplayName**) defined for it in the Active Directory Domain
Services schema.

Specify the attribute and the value of the attribute in the following format:
@{'AttributeLDAPDisplayName'=value}.

To specify multiple values for an attribute, specify a comma separated list the values for the
display name. You can specify values for more than one attribute by using semicolons to separate
attribute value pairs.

### -PassThru

Returns an object representing the item with which you are working. By default, this cmdlet does not
generate any output.

### -ProtectedFromAccidentalDeletion

Indicates whether to prevent the object from being deleted. When this property is set to true, you
cannot delete the corresponding object without changing the value of the property. The acceptable
values for this parameter are:

- $False or 0
- $True or 1

### -RollingNTLMSecret

Beginning with Windows 10, version 1703, this feature is deprecated and should not be configured in
Active Directory.

### -ServiceAllowedNTLMNetworkAuthentication

Specifies that the policy allows NTLM network authentication if the service account has an access
control expression specified by the *ServiceAllowedToAuthenticateFrom* parameter.

### -ServiceAllowedToAuthenticateFrom

Specifies an access control expression used to determine from which devices the service can
authenticate.

### -ServiceAllowedToAuthenticateTo

Specifies the SDDL string of the security descriptor used to determine if the service can
authenticate to this account.

### -ServiceTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable TGTs for service accounts.

### -UserAllowedNTLMNetworkAuthentication

Indicates that the policy allows NTLM network authentication if the user account has an access
control expression specified by the *UserAllowedToAuthenticateFrom* parameter.

### -UserAllowedToAuthenticateFrom

Specifies an access control expression used to determine from which devices the users can
authenticate.

### -UserAllowedToAuthenticateTo

Specifies the SDDL string of the security descriptor used to determine if the users can authenticate
to this account.

### -UserTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable TGTs for user accounts.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### ADStrongNTLMPolicyType

### System.Boolean

### System.Int32

### System.Management.Automation.SwitchParameter

### System.String

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS

- Get-ADAuthenticationPolicy
- Remove-ADAuthenticationPolicy
- Set-ADAuthenticationPolicy
