---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADDomainControllerPasswordReplicationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-addomaincontrollerpasswordreplicationpolicy
---

# Remove-ADDomainControllerPasswordReplicationPolicy

## SYNOPSIS

Removes users, computers, and groups from the allowed or denied list of a read-only domain controller password replication policy.

## DESCRIPTION

The **Remove-ADDomainControllerPasswordReplicationPolicy** cmdlet removes one or more users, computers, and groups from the allowed or denied list of a read-only domain controller (RODC) password replication policy.

The *Identity* parameter specifies the RODC that uses the allowed and denied lists to apply the password replication policy.
You can identify a domain controller by its GUID, IPV4Address, global IPV6Address, or DNS host name.
You can also identify a domain controller by the name of the server object that represents the domain controller, the distinguished name of the NTDS settings object or the server object, the GUID of the NTDS settings object or the server object under the configuration partition, or the distinguished name of the computer object that represents the domain controller.
You can also set the *Identity* parameter to a domain controller object variable, such as `$<localDomainControllerObject>`, or pass a domain controller object through the pipeline operator to the *Identity* parameter.
For example, you can use the **Get-ADDomainController** cmdlet to retrieve a domain controller object and then pass the object through the pipeline operator to the **Remove-ADDomainControllerPasswordReplicationPolicy** cmdlet.
You must provide a read-only domain controller.

The *AllowedList* parameters specify the users, computers and groups to remove from the allowed list.
Similarly, the *DeniedList* parameter specifies the users, computers and groups to remove from the denied list.
You must specify either one or both of the *AllowedList* and *DeniedList* parameters.
You can identify a user, computer or group by distinguished name (DN), GUID, security identifier (SID) or security accounts manager (SAM) account name.
You can also specify user, computer or group variables, such as `$<localUserObject>`.
If you are specifying more than one item, use a comma-separated list.

## EXAMPLES

### Example 1: Remove specific users from the Allowed list on a RODC

```powershell
Remove-ADDomainControllerPasswordReplicationPolicy -Identity "USER01-RODC1" -AllowedList "PattiFuller", "DavidChew" -Server dc1.fabrikam.com
```

This command removes the users with samAccountNames PattiFuller and DavidChew from the Allowed list on the RODC USER01-RODC1.

### Example 2: Remove specific users from the Denied list on a RODC

```powershell
Remove-ADDomainControllerPasswordReplicationPolicy -Identity "USER01-RODC1" -DeniedList "ElisaDaugherty", "EvanNarvaez" -Server dc1.fabrikam.com
```

This command removes the users with samAccountNames Elisa Daugherty and Evan Narvaez from the Denied list on the RODC FABRIKAM-RODC1.

## PARAMETERS

### -AllowedList

Specifies the users, computers, groups or other accounts to add to the list of accounts allowed to replicate their passwords to this RODC.
You can specify more than one value by using a comma-separated list.
The acceptable values for this parameter are:

- A distinguished name
- A GUID  (objectGUID)
- A security identifier (objectSid)
- A Security Accounts Manager (SAM) account name  (sAMAccountName)

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DeniedList

Specifies the users, computers, groups or other accounts to add to the list of accounts that are denied the right to replicate their passwords to this RODC.
You can specify more than one value by using a comma-separated list.
The acceptable values for this parameter are:

- A distinguished name
- A GUID  (objectGUID)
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
- A  name of the server object
- A distinguished name of the NTDS Settings object
- A distinguished name of the server object that represents the domain controller
- A GUID of NTDS settings object under the configuration partition
- A GUID of server object under the configuration partition
- A distinguished name of the computer object that represents the domain controller

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADDomainController

A read-only domain controller object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADDomainController

This cmdlet returns the modified read-only domain controller object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADDomainControllerPasswordReplicationPolicy
- Get-ADDomainController
- Get-ADDomainControllerPasswordReplicationPolicy
