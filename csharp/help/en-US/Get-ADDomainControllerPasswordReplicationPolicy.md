---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADDomainControllerPasswordReplicationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-addomaincontrollerpasswordreplicationpolicy
---

# Get-ADDomainControllerPasswordReplicationPolicy

## SYNOPSIS

Gets the members of the allowed list or denied list of a read-only domain controller's password replication policy.

## DESCRIPTION

The **Get-ADDomainControllerPasswordReplicationPolicy** cmdlet gets the users, computers, service accounts and groups that are members of the applied list or denied list for a read-only domain controller's (RODC) password replication policy.
To get the members of the applied list, specify the *AppliedList* parameter.
To get the members of the denied list, specify the *DeniedList* parameter.

The *Identity* parameter specifies the RODC that uses the allowed and denied lists to apply the password replication policy.
You can identify a domain controller by its GUID, IPV4Address, IPV6Address, or DNS host name.
You can also identify a domain controller by the name of the server object that represents the domain controller, the distinguished name of the NTDS settings object or the server object, the GUID of the NTDS settings object or the server object under the configuration partition, or the distinguished name of the computer object that represents the domain controller.

You can also set the *Identity* parameter to a domain controller object variable, such as `$<localDomainControllerObject>`, or pass a domain controller object through the pipeline operator to the *Identity* parameter.
For example, you can use the **Get-ADDomainController** cmdlet to retrieve a domain controller object and then pass the object through the pipeline operator to the **Get-ADDomainControllerPasswordReplicationPolicy** cmdlet.

If you specify a writeable domain controller for this cmdlet, the cmdlet returns a non-terminating error.

## EXAMPLES

### Example 1: Get the allowed accounts of a read-only domain controller

```powershell
Get-ADDomainControllerPasswordReplicationPolicy -Identity "USER01-RODC1" -Allowed -Server dc1.fabrikam.com | ft Name,ObjectClass
```

This command gets from an RODC domain controller password replication policy the allowed accounts showing the name and object class of each.

### Example 2: Get the password replication policy allowed list from all RODCs in the domain

```powershell
Get-ADDomainController -Filter "IsReadOnly -eq `$true" -Server dc1.fabrikam.com | Get-ADDomainControllerPasswordReplicationPolicy -Allowed -Server dc1.fabrikam.com
```

```output
DistinguishedName : CN=Allowed RODC Password Replication Group,CN=Users,DC=Fabrikam,DC=com
Name              : Allowed RODC Password Replication Group
ObjectClass       : group
ObjectGUID        : 239b0470-7f49-472d-8fcb-4911e90b2c5e
SamAccountName    : Allowed RODC Password Replication Group
SID               : S-1-5-21-41432690-3719764436-1984117282-571
```

This command gets the password replication policy allowed lists from all RODCs in the domain.

## PARAMETERS

### -Allowed

Specifies a search for accounts that have been authenticated by a read-only domain controller.

### -Denied

Specifies the users, computers, groups or other accounts to add to the list of accounts that are denied the right to replicate their passwords to this read-only domain controller (RODC).
You can specify more than one value by using a comma-separated list.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

### -Identity

Specifies an Active Directory domain controller object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A GUID (objectGUID)
- An IPV4Address
- A Global IPV6Address
- A DNS Host Name (dNSHostName)
- A name of the server object
- A Distinguished Name of the NTDS Settings object
- A distinguished name of the server object that represents the domain controller
- A GUID of NTDS settings object under the configuration partition
- A GUID of server object under the configuration partition
- A distinguished name of the computer object that represents the domain controller.

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

## INPUTS

### SambaAD.Management.ADDomainController

A domain controller object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADPrincipal

Returns one or more objects that represent the users, computers, service accounts, and groups that are members of the applied list or denied list of the domain controller password replication policy.
The list returned depends on the parameters specified.

## NOTES

## RELATED LINKS

- Add-ADDomainControllerPasswordReplicationPolicy
- Remove-ADDomainControllerPasswordReplicationPolicy
