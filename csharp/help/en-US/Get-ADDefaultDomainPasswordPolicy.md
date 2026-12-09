---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADDefaultDomainPasswordPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-addefaultdomainpasswordpolicy
---

# Get-ADDefaultDomainPasswordPolicy

## SYNOPSIS

Gets the default password policy for an Active Directory domain.

## DESCRIPTION

The **Get-ADDefaultDomainPasswordPolicy** cmdlet gets the default password policy for a domain.

The *Identity* parameter specifies the Active Directory domain.
You can identify a domain by its distinguished name, GUID, Security Identifier (SID), DNS domain name, or NETBIOS name.
You can also set the parameter to a domain object variable, such as `$<localDomainObject>` or pass a domain object through the pipeline to the *Identity* parameter.

## EXAMPLES

### Example 1: Get the default domain password policy of the logged on user's domain

```powershell
Get-ADDefaultDomainPasswordPolicy -Current LoggedOnUser -Server dc1.fabrikam.com
```

This command gets the default domain password policy. SambaAD reads the policy of the domain of the controller that *Server* names, whatever *Current* says.

### Example 2: Get the default domain password policy from the current local computer

```powershell
Get-ADDefaultDomainPasswordPolicy -Current LocalComputer -Server dc1.fabrikam.com
```

This command gets the default domain password policy. SambaAD reads the policy of the domain of the controller that *Server* names, whatever *Current* says.

### Example 3: Get the default domain password policy from a specified domain

```powershell
Get-ADDefaultDomainPasswordPolicy -Identity fabrikam.com -Server dc1.fabrikam.com
```

This command gets the default domain password policy from the domain specified by the *Identity* parameter.

### Example 4: Get the default domain password policy of the domain controller's domain

```powershell
Get-ADDefaultDomainPasswordPolicy -Server dc1.fabrikam.com
```

This command gets the default domain password policy of the domain that the domain controller dc1.fabrikam.com belongs to.

## PARAMETERS

### -Current

Specifies whether to return the domain of the local computer or the current logged on user.
The acceptable values for this parameter are:

- LocalComputer or 0
- LoggedOnUser or 1

SambaAD: this parameter is accepted and has no effect: the cmdlet reads the domain of the domain controller that *Server* names, since the module does not look up the domain of the logged-on user or of the local computer.

### -Identity

Specifies an Active Directory domain object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
All values are for the domainDNS object that represents the domain.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A DNS domain name
- A NetBIOS domain name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a domain object instance.

## INPUTS

### SambaAD.Management.ADDomain

A domain object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADDefaultDomainPasswordPolicy

Returns the default domain password policy object for the specified domain.

## NOTES

## RELATED LINKS

- Set-ADDefaultDomainPasswordPolicy
- Get-ADDomain
