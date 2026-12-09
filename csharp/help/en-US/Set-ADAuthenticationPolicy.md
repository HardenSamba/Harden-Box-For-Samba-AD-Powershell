---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADAuthenticationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adauthenticationpolicy
---

# Set-ADAuthenticationPolicy

## SYNOPSIS

Modifies an Active Directory Domain Services authentication policy object.

## DESCRIPTION

The **Set-ADAuthenticationPolicy** cmdlet modifies the properties of an Active Directory® Domain Services authentication policy.
Commonly used attributes of the object can be specified by the parameters of this cmdlet.
Property values that are not associated with cmdlet parameters can be modified by using the *Add*, *Remove*, *Replace*, and *Clear* parameters.

The *Identity* parameter specifies the Active Directory Domain Services authentication policy to modify.
You can specify an authentication policy object by using a distinguished name, a GUID, or a name.
You can also use the *Identity* parameter to specify a variable that contains an authentication policy object, or you can use the pipeline operator to pass an authentication policy object to the *Identity* parameter.
To get an authentication policy object, use the **Get-ADAuthenticationPolicy** cmdlet.

Use the *Instance* parameter to specify an authentication policy object to use as a template for the object being modified.
Do not specify both the *Instance* parameter and the *Identity* parameter.

## EXAMPLES

### Example 1: Modify properties of a specified authentication policy

```powershell
Set-ADAuthenticationPolicy -Identity AuthenticationPolicy01 -Description "TestDescription" -UserTGTLifetimeMins 45 -Server dc1.fabrikam.com
```

This command modifies the description and the **UserTGTLifetimeMins** properties of the specified authentication policy.

### Example 2: Modify properties of an authentication policy by using an Instance.

```powershell
$AuthPolicy = Get-ADAuthenticationPolicy -Identity AuthenticationPolicy02 -Server dc1.fabrikam.com
$AuthPolicy.Description = 'testDescription'
$AuthPolicy.UserTGTLifetimeMins = 60
Set-ADAuthenticationPolicy -Instance $AuthPolicy -Server dc1.fabrikam.com
```

This example first gets the authentication policy named AuthenticationPolicy02 by using the **Get-ADAuthenticationPolicy** cmdlet.
The authentication policy object is stored in the variable named $authPolicy.

The next commands modify the properties of the object in the variable, and the final command specifies the *Instance* parameter to commit the changes to the authentication policy stored in the $authPolicy variable.

### Example 3: Modify multiple authentication policies

```powershell
Get-ADAuthenticationPolicy -Filter 'UserTGTLifetimeMins -le 50' -Server dc1.fabrikam.com | Set-ADAuthenticationPolicy -UserTGTLifetimeMins 60 -Server dc1.fabrikam.com
```

This command uses the **Get-ADAuthenticationPolicy** cmdlet with the *Filter* parameter to get all authentication policies that have the **UserTGTLifetimeMins** value set below 50 minutes.
The pipeline operator then passes the result of the filter to **Set-AdAuthenticationPolicy**, which sets the new *UserTGTLifetimeMins* value to 60 minutes.

### Example 4: Replace an existing property value

```powershell
Set-ADAuthenticationPolicy -Identity AuthenticationPolicy03 -Replace @{description="New Description"} -Server dc1.fabrikam.com
```

This command replaces the existing description property for **AuthenticationPolicy03** with the new description specified by the *Replace* parameter.

## PARAMETERS

### -Add

Specifies a list of values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a parameter.
To identify an attribute, specify the Lightweight Directory Access Protocol (LDAP) display name defined for it in the Active Directory Domain Services schema.

Specify the attribute and the value of the attribute in the following format: @{'AttributeLDAPDisplayName'=value}.

To specify multiple values for an attribute, specify a comma separated list the values for the display name.
You can specify values for more than one attribute by using semicolons to separate attribute value pairs.

When specifying the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Clear

Specifies an array of object properties that are cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a parameter.
To modify an object property, you must specify the LDAP display name.
You can modify more than one property by specifying a comma-separated list.

When specifying the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -ComputerAllowedToAuthenticateTo

Specifies the security descriptor definition language (SDDL) string of the security descriptor used to determine if the computer can authenticate to this account.

### -ComputerTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable ticket granting tickets (TGTs) for computer accounts.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description for the object.
This parameter sets the value of the description property for the object.
The LDAP display name (**ldapDisplayName**) for this property is "description".

### -Enforce

Indicates whether the authentication policy is enforced.
Specify $True to set the authentication policy to enforced.
Specify $False to set the authentication policy to not enforced.

### -Identity

Specifies an Active Directory Domain Services authentication policy object.
Specify the authentication policy object in one of the following formats:

- Distinguished Name
- GUID
- Name

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

The cmdlet searches the default naming context or partition to find the object.
If the cmdlet finds two or more objects, the cmdlet returns a non-terminating error.

### -Instance

Specifies a modified copy of an **ADAuthenticationPolicy** object to use to update the actual **ADAuthenticationPolicy** object.
When you specify this parameter, any modifications made to the modified copy of the object are also made to the corresponding **ADAuthenticationPolicy** object.
The cmdlet only updates the object properties that have changed.
When you specify the *Instance* parameter, you cannot specify other parameters that set properties on the object.

To get the **ADAuthenticationPolicy** object to use to update the **ADAuthenticationPolicy** on which the cmdlet runs, use the **Get-ADAuthenticationPolicy** cmdlet.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Indicates whether to prevent the object from being deleted.
When this property is set to true, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Remove

Specifies that the cmdlet remove the values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must specify the LDAP display name.

Specify the attribute and the value of the attribute in the following format: @{'AttributeLDAPDisplayName'=value}.

To specify multiple values for an attribute, specify a comma separated list the values for the display name.
You can specify values for more than one attribute by using semicolons to separate attribute value pairs.

When specifying the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Replace

Specifies a list of values for an object property that replaces the current values.
Use this parameter to replace one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must specify the LDAP display name.

Specify the attribute and the value of the attribute in the following format: @{'AttributeLDAPDisplayName'=value}.

To specify multiple values for an attribute, specify a comma separated list the values for the display name.
You can specify values for more than one attribute by using semicolons to separate attribute value pairs.

When specifying the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -RollingNTLMSecret

Beginning with Windows 10, version 1703, this feature is deprecated and should not be configured in Active Directory.

### -ServiceAllowedNTLMNetworkAuthentication

Specifies that the policy allows NTLM network authentication if the service account has an access control expression specified by the *ServiceAllowedToAuthenticateFrom* parameter.

### -ServiceAllowedToAuthenticateFrom

Specifies an access control expression used to determine from which devices the service can authenticate.

### -ServiceAllowedToAuthenticateTo

Specifies the SDDL string of the security descriptor used to determine if the service can authenticate to this account.

### -ServiceTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable TGTs for service accounts.

### -UserAllowedNTLMNetworkAuthentication

Indicates that the policy allows NTLM network authentication if the user account has an access control expression specified by the *UserAllowedToAuthenticateFrom* parameter.

### -UserAllowedToAuthenticateFrom

Specifies an access control expression used to determine from which devices the users can authenticate.

### -UserAllowedToAuthenticateTo

Specifies the SDDL string of the security descriptor used to determine if the users can authenticate to this account.

### -UserTGTLifetimeMins

Specifies the lifetime in minutes for non-renewable TGTs for user accounts.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADAuthenticationPolicy

This cmdlet accepts an authentication policy object.

## OUTPUTS

### System.Object

Returns one or more objects.

## NOTES

## RELATED LINKS

- Get-ADAuthenticationPolicy
- New-ADAuthenticationPolicy
- Remove-ADAuthenticationPolicy
