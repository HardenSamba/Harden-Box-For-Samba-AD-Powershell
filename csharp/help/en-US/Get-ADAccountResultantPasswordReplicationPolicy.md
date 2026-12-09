---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADAccountResultantPasswordReplicationPolicy.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adaccountresultantpasswordreplicationpolicy
---

# Get-ADAccountResultantPasswordReplicationPolicy

## SYNOPSIS

Gets the resultant password replication policy for an Active Directory account.

## DESCRIPTION

The `Get-ADAccountResultantPasswordReplicationPolicy` cmdlet gets the resultant password replication
policy for a user, computer, or service account on the specified read-only domain controller.

The policy is one of the following values:

- `Allow` or `1`
- `DenyExplicit` or `0`
- `DenyImplicit` or `2`
- `Unknown` or `-1`

The **Identity** parameter specifies the account. You can identify a user, computer, or service
account object by its distinguished name, GUID, security identifier (SID), or Security Account
Manager (SAM) account name. You can also set the **Identity** parameter to an account object
variable, such as `$<localAccountObject>`, or pass an account object through the pipeline to the
**Identity** parameter. For example, you can use the `Get-ADUser`, `Get-ADComputer`,
`Get-ADServiceAccount`, or `Search-ADAccount` cmdlets to retrieve an account object and then pass
the object through the pipeline to the `Get-ADAccountResultantPasswordReplicationPolicy` cmdlet.

The **DomainController** parameter specifies the read-only domain controller. You can identify a
domain controller by its IPV4Address, global IPV6Address, or DNS host name. You can also identify a
domain controller by the distinguished name of the NT Directory Services (NTDS) settings object or
the server object, the GUID of the NTDS settings object or the server object under the configuration
partition, or the distinguished name, **SamAccountName**, GUID, SID of the computer object that
represents the domain controller. You can also set the **DomainController** parameter to a domain
controller object variable, such as `$<localDomainControllerObject>`.

## EXAMPLES

### Example 1: Get the password replication policy for a specified user

```powershell
Get-ADAccountResultantPasswordReplicationPolicy -Identity DavidChe -DomainController RODC1 -Server dc1.fabrikam.com
```

This command gets the password replication policy on the read-only domain controller specified by the
**DomainController** parameter for the user account specified by the **Identity** parameter.

### Example 2: Get the password replication policy for a specified user using a distinguished name

```powershell
$params = @{
    Identity = 'CN=Elisa Daugherty,OU=Europe,OU=Sales,OU=UserAccounts,DC=FABRIKAM,DC=COM'
    DomainController = 'RODC1'
    Server = 'dc1.fabrikam.com'
}
Get-ADAccountResultantPasswordReplicationPolicy @params
```

This command gets the password replication policy on the domain controller specified by the
**DomainController** parameter for the user account distinguished name specified by the **Identity**
parameter.

## PARAMETERS

### -DomainController

Specifies a read-only domain controller (RODC). The cmdlet returns the password replication policy
of the account for this RODC. You can identify the domain controller by providing one of the
following values:

- GUID (**objectGUID**)
- IPV4Address
- Global IPV6Address
- DNS Host Name (**dNSHostName**)
- Name of the server object
- A distinguished name of the NTDS Settings object
- A distinguished name of the server object that represents the domain controller
- GUID of NTDS settings object under the configuration partition
- GUID of server object under the configuration partition
- A distinguished Name of the computer object that represents the domain controller

> [!NOTE]
> The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for
> the attribute.

### -Identity

Specifies an Active Directory account object by providing one of the following property values. The
identifier in parentheses is the LDAP display name for the attribute. The acceptable values for this
parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
account object instance.

Derived types such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## INPUTS

### SambaAD.Management.ADAccount

An account object is received by the **Identity** parameter.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**

## OUTPUTS

### SambaAD.Management.ADResultantPasswordReplicationPolicy

This cmdlet returns an **ADResultantPasswordReplicationPolicy** enum value that represents the
resultant password replication policy for an account on the specified domain controller.

## NOTES

## RELATED LINKS

- Get-ADComputer
- Get-ADServiceAccount
- Get-ADUser
- Search-ADAccount
