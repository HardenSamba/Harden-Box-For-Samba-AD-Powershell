---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADAccountControl.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adaccountcontrol
---

# Set-ADAccountControl

## SYNOPSIS

Modifies user account control (UAC) values for an Active Directory account.

## DESCRIPTION

The **Set-ADAccountControl** cmdlet modifies the user account control (UAC) values for an Active Directory user or computer account.
UAC values are represented by cmdlet parameters.
For example, set the *PasswordNeverExpires* parameter to change whether an account password could expire and to modify the **ADS_UF_DONT_EXPIRE_PASSWD** UAC value.

The *Identity* parameter specifies the Active Directory account to modify.

You can identify an account by its distinguished name, GUID, security identifier (SID), or security accounts manager (SAM) account name.
You can also set the *Identity* parameter to an object variable such as `$<localADAccountObject>`, or you can pass an account object through the pipeline to the *Identity* parameter.
For example, you can use the **Search-ADAccount** cmdlet to retrieve an account object and then pass the object through the pipeline to the **Set-ADAccountControl** cmdlet.
Similarly, you can use **Get-ADUser**, **Get-ADComputer**, or **Get-ADServiceAccount** cmdlets to retrieve account objects that you can pass through the pipeline to this cmdlet.

## EXAMPLES

### Example 1: Require that a user use a password to logon

```powershell
Set-ADAccountControl -Identity ElisaD -PasswordNotRequired $False -Server dc1.fabrikam.com
```

This command sets the flag on userAccountControl to make sure that a password is required for logon.

### Example 2: Disable change password on a user account

```powershell
Set-ADAccountControl -Identity 'CN=Elisa Daugherty,OU=HumanResources,OU=UserAccounts,DC=FABRIKAM,DC=COM' -CannotChangePassword $True -Server dc1.fabrikam.com
```

This command sets the security descriptor of the user to make sure they cannot change their own password.

### Example 3: Disable delegation on a user account

```powershell
Set-ADAccountControl -Identity SQLAdmin1 -AccountNotDelegated $True -Server dc1.fabrikam.com
```

This command sets the flag on userAccountControl to make sure that the account cannot be delegated.

### Example 4: Set a user account to be trusted to authenticate for delegation

```powershell
Set-ADAccountControl -Identity 'CN=IIS01 SvcAccount,OU=ServiceAccounts,OU=Managed,DC=FABRIKAM,DC=COM' -TrustedToAuthForDelegation $True -Server dc1.fabrikam.com
```

This command sets the flag on userAccountControl to make sure that the account is now trusted to authenticate for delegation.

### Example 5: Set a specified computer to be trusted for delegation

```powershell
Set-ADAccountControl -Identity "FABRIKAM-SRV1" -TrustedForDelegation $True -Server dc1.fabrikam.com
```

This command sets specified computer to be trusted for delegation.

### Example 6: Set a user password to never expire

```powershell
Set-ADAccountControl -Identity EvanNa -PasswordNeverExpires $True -Server dc1.fabrikam.com
```

This command sets the password of the user to never expire.

### Example 7: Set a user account to require a home directory

```powershell
Set-ADAccountControl -Identity 'CN=Evan Narvaez,OU=HumanResources,OU=UserAccounts,DC=FABRIKAM,DC=COM' -HomedirRequired $True -Server dc1.fabrikam.com
```

This command sets the user account to require a Home Directory.

## PARAMETERS

### -AccountNotDelegated

Indicates whether the security context of the user is delegated to a service.
When this parameter is set to true, the security context of the account is not delegated to a service even when the service account is set as trusted for Kerberos delegation.
This parameter sets the **AccountNotDelegated** property for an Active Directory account.
This parameter also sets the **ADS_UF_NOT_DELEGATED** flag of the Active Directory UAC attribute.

### -AllowReversiblePasswordEncryption

Indicates whether reversible password encryption is allowed for the account.
This parameter sets the **AllowReversiblePasswordEncryption** property of the account.
This parameter also sets the **ADS_UF_ENCRYPTED_TEXT_PASSWORD_ALLOWED** flag of the Active Directory UAC attribute.

### -CannotChangePassword

Indicates whether an account can change its password.
To disallow password change by the account set this to $True.
This parameter changes the Boolean value of the **CannotChangePassword** property of an account.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DoesNotRequirePreAuth

Indicates whether Kerberos pre-authentication is required to logon using the user or computer account.
This parameter sets the **ADS_UF_DONT_REQUIRE_PREAUTH** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Enabled

Specifies whether an account is enabled.
An enabled account requires a password.
This parameter sets the **Enabled** property for an account object.
This parameter also sets the **ADS_UF_ACCOUNTDISABLE** flag of the Active Directory UAC attribute.The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -HomedirRequired

Indicates whether a home directory is required for the account.
This parameter sets the **ADS_UF_HOMEDIR_REQUIRED** flag of the Active Directory UAC attribute.The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A Security Identifier (objectSid)
- A SAM Account Name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADUser**

### -MNSLogonAccount

Indicates whether the account is a Majority Node Set (MNS) logon account.
This parameter also sets the **ADS_UF_MNS_LOGON_ACCOUNT** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

You can use MNS logon accounts to configure a multi-node cluster without using a shared disk drive.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -PasswordNeverExpires

Indicates whether the password of an account can expire.
This parameter sets the **PasswordNeverExpires** property of an account object.
This parameter also sets the **ADS_UF_DONT_EXPIRE_PASSWD** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

Note: This parameter cannot be set to $True for an account that also has the **ChangePasswordAtLogon** property set to $True.

### -PasswordNotRequired

Indicates whether the account requires a password.
This parameter sets the **PasswordNotRequired** property of an account, such as a user or computer account.
This parameter also sets the **ADS_UF_PASSWD_NOTREQD** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -TrustedForDelegation

Indicates whether an account is trusted for Kerberos delegation.
A service that runs under an account that is trusted for Kerberos delegation can assume the identity of a client requesting the service.
This parameter sets the **TrustedForDelegation** property of an account object.
This value also sets the **ADS_UF_TRUSTED_FOR_DELEGATION** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -TrustedToAuthForDelegation

Indicates whether an account is enabled for delegation.
When this parameter is set to true, a service running under such an account can impersonate a client on other remote servers on the network.
This parameter sets the **ADS_UF_TRUSTED_TO_AUTHENTICATE_FOR_DELEGATION** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -UseDESKeyOnly

Indicates whether an account is restricted to use only Data Encryption Standard encryption types for keys.
This parameter sets the **ADS_UF_USE_DES_KEY_ONLY** flag of the Active Directory UAC attribute.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADAccount

An account object is received by the *Identity* parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* This cmdlet does not work when connected to global catalog port.

## RELATED LINKS

- Get-ADComputer
- Get-ADServiceAccount
- Get-ADUser
