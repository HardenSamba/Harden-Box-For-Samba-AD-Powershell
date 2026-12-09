---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADDomainControllerPasswordReplicationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-addomaincontrollerpasswordreplicationpolicy
---

# Add-ADDomainControllerPasswordReplicationPolicy

## SYNOPSIS

Adds users, computers, and groups to the allowed or denied list of a read-only domain controller
password replication policy.

## DESCRIPTION

The `Add-ADDomainControllerPasswordReplicationPolicy` cmdlet adds one or more users, computers,
and groups to the allowed or denied list of a read-only domain controller (RODC) password
replication policy.

The **Identity** parameter specifies the read-only domain controller (RODC) that uses the allowed
and denied lists to apply the password replication policy. You can identify a domain controller by
its GUID, IPV4Address, global IPV6Address, or DNS host name. You can also identify a domain
controller by the name of the server object that represents the domain controller, the distinguished
name of the NTDS settings object of the server object, the GUID of the NTDS settings object of the
server object under the configuration partition, or the distinguished name of the computer object
that represents the domain controller. You can also set the **Identity** parameter to a domain
controller object variable, such as `$<localDomainControllerObject>`, or pass a domain controller
object through the pipeline to the **Identity** parameter. For example, you can use the
`Get-ADDomainController` cmdlet to get a domain controller object and then pass the object through
the pipeline to the `Add-ADDomainControllerPasswordReplicationPolicy` cmdlet. You must specify a
read-only domain controller. If you specify a writeable domain controller for this parameter, the
cmdlet returns a non-terminating error.

The **AllowedList** parameter specifies the users, computers, and groups to add to the allowed list.
Similarly, the **DeniedList** parameter specifies the users, computers, and groups to add to the
denied list. You must specify either one or both of the **AllowedList** and **DeniedList**
parameters. You can identify a user, computer, or group by distinguished name, GUID, security
identifier (SID) or Security Accounts Manager (SAM) account name. You can also specify user,
computer, or group variables, such as `$<localUserObject>`. If you are specifying more than one
item, use a comma-separated list. If a specified user, computer, or group is not on the allowed or
denied list, the cmdlet does not return an error.

## EXAMPLES

### Example 1: Add accounts to the allowed list of a read-only domain controller

```powershell
$params = @{
    Identity = 'USER01-RODC1'
    AllowedList = 'PattiFuller', 'DavidChew'
    Server = 'dc1.fabrikam.com'
}
Add-ADDomainControllerPasswordReplicationPolicy @params
```

This command adds user accounts with the specified SamAccountNames to the Allowed list on the RODC
specified by the **Identity** parameter.

### Example 2: Add accounts to the denied list of a read-only domain controller

```powershell
$params = @{
    Identity = 'USER02-RODC1'
    DeniedList = 'ElisaDaugherty', 'EvanNarvaez'
    Server = 'dc1.fabrikam.com'
}
Add-ADDomainControllerPasswordReplicationPolicy @params
```

This command adds user accounts with the specified SamAccountNames to the Denied list on the RODC
specified by the **Identity** parameter.

## PARAMETERS

### -AllowedList

Specifies the users, computers, groups or other accounts to add to the list of accounts allowed to
replicate their passwords to this RODC. You can specify more than one value by using a
comma-separated list. The acceptable values for this parameter are:

- A distinguished name
- A GUID  (**objectGUID**)
- A security identifier (**objectSid**)
- A Security Accounts Manager (SAM) account name  (**sAMAccountName**)

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -DeniedList

Specifies the users, computers, groups or other accounts to add to the list of accounts that are
denied the right to replicate their passwords to this RODC. You can specify more than one value by
using a comma-separated list. The acceptable values for this parameter are:

- A distinguished name
- A GUID  (**objectGUID**)
- A security identifier (**objectSid**)
- A Security Accounts Manager (SAM) account name  (**sAMAccountName**)

### -Identity

Specifies an Active Directory domain controller object by providing one of the following values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A GUID (**objectGUID**)
- An IPV4Address
- A Global IPV6Address
- A   DNS Host Name (**dNSHostName**)
- A name of the server object
- A distinguished name of the NTDS Settings object
- A distinguished name of the server object that represents the domain controller
- A GUID of NTDS settings object under the configuration partition
- A GUID of server object under the configuration partition
- A distinguished name of the computer object that represents the domain controller

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADDomainController

An RODC object is received by the **Identity** parameter.

## OUTPUTS

### None

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADDomainController
- Get-ADDomainControllerPasswordReplicationPolicy
