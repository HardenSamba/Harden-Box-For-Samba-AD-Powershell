---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADDomainControllerPasswordReplicationPolicyUsage.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-addomaincontrollerpasswordreplicationpolicyusage
---

# Get-ADDomainControllerPasswordReplicationPolicyUsage

## SYNOPSIS

Gets the Active Directory accounts that are authenticated by a read-only domain controller or that are in the revealed list of the domain controller.

## DESCRIPTION

The **Get-ADDomainControllerPasswordReplicationPolicyUsage** cmdlet gets the user or computer accounts that are authenticated by a read-only domain controller (RODC) or that have passwords that are stored on that RODC.
The list of accounts that are stored on a RODC is known as the revealed list.

To get accounts that are authenticated by the RODC, use the **AuthenticatedAccounts** parameter.
To get the accounts that have passwords stored on the RODC, use the **RevealedAccounts** parameter.

The **Identity** parameter specifies the RODC.
You can identify a domain controller by its GUID, IPV4Address, global IPV6Address, or DNS host name.
You can also identify a domain controller by the name of the server object that represents the domain controller, the distinguished name distinguished name of the NTDS settings object of the server object, the GUID of the NTDS settings object of the server object under the configuration partition, or the distinguished name of the computer object that represents the domain controller.
You can also set the **Identity** parameter to a domain controller object variable, such as **$\<localDomainControllerObject\>**, or pass a domain controller object through the pipeline to the **Identity** parameter.
For example, you can use the Get-ADDomainController  cmdlet to retrieve a domain controller object and then pass the object through the pipeline to the **Get-ADDomainControllerPasswordReplicationPolicyUsage** cmdlet.
If you specify a writeable domain controller for this cmdlet, the cmdlet returns a non-terminating error.

## EXAMPLES

### Example 1: Get authenticated accounts for a specific RODC

```powershell
Get-ADDomainControllerPasswordReplicationPolicyUsage -Identity "USER01-RODC1" -AuthenticatedAccounts -Server dc1.fabrikam.com | ft Name,ObjectClass -A
```

This command gets the authenticated accounts for the RODC specified by the **Identity** parameter.
The command displays the name and object class of each.

### Example 2: Get revealed accounts for a specified RODC

```powershell
Get-ADDomainControllerPasswordReplicationPolicyUsage -Identity "USER01-RODC1" -RevealedAccounts -Server dc1.fabrikam.com | ft Name,ObjectClass -A
```

This command gets the revealed accounts for the RODC specified by the **Identity** parameter.
The command displays the name and object class of each account returned.

### Example 3: Get a list of accounts cached across all RODCs

```powershell
Get-ADDomainController -Filter "IsReadOnly -eq `$true" -Server dc1.fabrikam.com | Get-ADDomainControllerPasswordReplicationPolicyUsage -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=krbtgt_35512,CN=Users,DC=User01,DC=com
Enabled           : False
Name              : krbtgt_35512
ObjectClass       : user
ObjectGUID        : 8c7268f9-add3-409c-968b-de029e517211
SamAccountName    : krbtgt_35512
SID               : S-1-5-21-41432690-3719764436-1984117282-1106
UserPrincipalName :

DistinguishedName : CN=CSD2722780,OU=Domain Controllers,DC=User01,DC=com
Enabled           : True
Name              : CSD2722780
ObjectClass       : computer
ObjectGUID        : 63a5e005-e01f-4fc9-ae71-9d9367f808bc
SamAccountName    : CSD2722780$
SID               : S-1-5-21-41432690-3719764436-1984117282-1105
UserPrincipalName :
```

This command gets the list of accounts cached across all RODCs in the domain.

## PARAMETERS

### -AuthenticatedAccounts

Specifies a search for accounts that have been authenticated by a read-only domain controller.

### -Identity

Specifies an Active Directory domain controller object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A GUID (objectGUID).
- An IPV4Address.
- A Global IPV6Address.
- A DNS Host Name (dNSHostName).
- A name of the server object.
- A distinguished name of the NTDS Settings object.
- A distinguished name of the server object that represents the domain controller.
- A GUID of NTDS settings object under the configuration partition.
- A GUID of server object under the configuration partition.
- A distinguished name of the computer object that represents the domain controller.

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get the object through the pipeline or you can set this parameter to an object instance.

### -RevealedAccounts

Specifies a search for accounts which have passwords that are stored on the read-only domain controller.

## INPUTS

### SambaAD.Management.ADDomainController

A domain controller object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADAccount

This cmdlet returns one or more account objects that represent the users, computers, and service accounts that are authenticated by the specified RODC or that have passwords that are stored on the RODC.

## NOTES

## RELATED LINKS

- Get-ADDomainController
- Add-ADDomainControllerPasswordReplicationPolicy
- Get-ADDomainControllerPasswordReplicationPolicy
- Remove-ADDomainControllerPasswordReplicationPolicy
