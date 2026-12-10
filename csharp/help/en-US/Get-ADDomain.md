---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADDomain.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-addomain
---

# Get-ADDomain

## SYNOPSIS

Gets an Active Directory domain.

## DESCRIPTION

The **Get-ADDomain** cmdlet gets the Active Directory domain specified by the parameters.
You can specify the domain by setting the *Identity* or *Current* parameters.

The *Identity* parameter specifies the Active Directory domain to get.
You can identify the domain object to get by its distinguished name, GUID, Security Identifier (SID), DNS domain name, or NetBIOS name.
You can also set the parameter to a domain object variable, such as `$<localDomainObject>` or pass a domain object through the pipeline to the *Identity* parameter.

To get the domain of the local computer or current logged on user set the *Current* parameter to LocalComputer or LoggedOnUser.
When you set the *Current* parameter, you do not need to set the *Identity* parameter.

When the *Current* parameter is set to LocalComputer or LoggedOnUser, the cmdlet uses the *Server* and *Credential* parameters according to the following rules.

- If both the *Server* and *Credential* parameters are not specified:
- The domain is set to the domain of the LocalComputer or LoggedOnUser and a server is located in this domain. The credentials of the current logged on user are used to get the domain.
- If the *Server* parameter is specified and the *Credential* parameter is not specified:
- The domain is set to the domain of the specified server and the cmdlet checks to make sure that the server is in the domain of the LocalComputer or LoggedOnUser. Then the credentials of the current logged on user are used to get the domain. An error is returned when the server is not in the domain of the LocalComputer or LoggedOnUser.
- If the *Server* parameter is not specified and the *Credential* parameter is specified:
- The domain is set to the domain of the LocalComputer or LoggedOnUser and a server is located in this domain. Then the credentials specified by the *Credential* parameter are used to get the domain.
- If the *Server* and *Credential* parameters are specified:
- The domain is set to the domain of the specified server and the cmdlet checks to make sure that the server is in the domain of the LocalComputer or LoggedOnUser. Then the credentials specified by the *Credential* parameter are used to get the domain. An error is returned when the server is not in the domain of the LocalComputer or LoggedOnUser.

## EXAMPLES

### Example 1: Get domain information from Active Directory

```powershell
Get-ADDomain -Identity fabrikam.com -Server dc1.fabrikam.com
```

This command gets the domain information for the domain fabrikam.com.
A domain of the forest that dc1.fabrikam.com does not hold is read from one of its own domain controllers, named by *Server*.

### Example 2: Get domain information of the current local computer domain

```powershell
Get-ADDomain -Current LocalComputer -Server dc1.fabrikam.com
```

This command gets the domain information of the current local computer domain. SambaAD reads the domain of the domain controller that *Server* names, whatever *Current* says.

### Example 3: Get domain information for the domain of the currently logged in user

```powershell
Get-ADDomain -Current LoggedOnUser -Server dc1.fabrikam.com
```

This command gets the domain information for the domain of the currently logged on user. SambaAD reads the domain of the domain controller that *Server* names, whatever *Current* says.

### Example 4: Get domain information for the domain of a domain controller

```powershell
Get-ADDomain -Server dc1.fabrikam.com
```

```output
AllowedDNSSuffixes                 : {}
ChildDomains                       : {}
ComputersContainer                 : CN=Computers,DC=User04,DC=com
DeletedObjectsContainer            : CN=Deleted Objects,DC=User04,DC=com
DistinguishedName                  : DC=User04,DC=com
DNSRoot                            : User04.com
DomainControllersContainer         : OU=Domain Controllers,DC=User04,DC=com
DomainMode                         : Windows2003Domain
DomainSID                          : S-1-5-21-41432690-3719764436-1984117282
ForeignSecurityPrincipalsContainer : CN=ForeignSecurityPrincipals,DC=User04,DC=com
Forest                             : User04.com
InfrastructureMaster               : User04-DC1.User04.com
LastLogonReplicationInterval       :
LinkedGroupPolicyObjects           : {CN={31B2F340-016D-11D2-945F-00C04FB984F9},CN=Policies,CN=System,DC=User04,DC=com}
LostAndFoundContainer              : CN=LostAndFound,DC=User04,DC=com
ManagedBy                          :
Name                               : User04
NetBIOSName                        : USER04
ObjectClass                        : domainDNS
ObjectGUID                         : b63b4f44-58b9-49cf-8911-b36e8575d5eb
ParentDomain                       :
PDCEmulator                        : User04-DC1.User04.com
QuotasContainer                    : CN=NTDS Quotas,DC=User04,DC=com
ReadOnlyReplicaDirectoryServers    : {CSD2722780.User04.com}
ReplicaDirectoryServers            : {User04-DC1.User04.com}
RIDMaster                          : User04-DC1.User04.com
SubordinateReferences              : {DC=ForestDnsZones,DC=User04,DC=com, DC=DomainDnsZones,DC=User04,DC=com, CN=Co
nfiguration,DC=User04,DC=com}
SystemsContainer                   : CN=System,DC=User04,DC=com
UsersContainer                     : CN=Users,DC=User04,DC=com
```

This command gets the domain information for the domain of the domain controller dc1.fabrikam.com.

## PARAMETERS

### -Current

Specifies whether to return the domain of the local computer or the current logged on user.
The acceptable values for this parameter are:

- LocalComputer or 0
- LoggedOnUser  or 1

SambaAD: this parameter is accepted and has no effect: the cmdlet reads the domain of the domain controller that *Server* names, since the module does not look up the domain of the logged-on user or of the local computer.

### -Identity

Specifies an Active Directory domain object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
All values are for the **domainDNS** object that represents the domain.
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

### None or SambaAD.Management.ADDomain

A domain object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADDomain

This cmdlet returns one or more domain objects.

The cmdlet returns all of the properties of the domain.
To view all of the properties for an **ADDomain** object, use the following command and replace \<domain\> with a domain controller identifier such as a DNS host name.

`Get-ADDomain`\<domain\>`| Get-Member`

## NOTES

## RELATED LINKS

- Set-ADDomain
- Set-ADDomainMode
