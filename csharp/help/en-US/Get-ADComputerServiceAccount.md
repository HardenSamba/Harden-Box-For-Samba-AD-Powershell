---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADComputerServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adcomputerserviceaccount
---

# Get-ADComputerServiceAccount

## SYNOPSIS

Gets the service accounts hosted by a computer.

## DESCRIPTION

The **Get-ADComputerServiceAccount** cmdlet gets all of the service accounts that are hosted by the specified computer.

The *Computer* parameter specifies the Active Directory computer that hosts the service accounts.
You can identify a computer by its distinguished name, GUID, security identifier (SID) or Security Accounts Manager (SAM) account name.
You can also set the *Computer* parameter to a computer object variable, such as `$<localComputerobject>`, or pass a computer object through the pipeline to the *Computer* parameter.
For example, you can use the **Get-ADComputer** cmdlet to retrieve a computer object and then pass the object through the pipeline to the **Get-ADComputerServiceAccount** cmdlet.

## EXAMPLES

### Example 1: Get all service accounts hosted on a specified computer account

```powershell
Get-ADComputerServiceAccount -Identity ComputerAcct1 -Server dc1.fabrikam.com
```

```output
Enabled           : True
Name              : SvcAcct1
UserPrincipalName :
SamAccountName    : SvcAcct1$
ObjectClass       : msDS-ManagedServiceAccount
SID               : S-1-5-21-159507390-2980359153-3438059098-1104
ObjectGUID        : 8d759d66-ef68-4360-aff6-ec3bb3425ac1
HostComputers     : {CN=ComputerAcct1,CN=Computers,DC=contoso,DC=com}
DistinguishedName : CN=SvcAcct1,CN=Managed Service Accounts,DC=contoso,DC=com
```

This command gets the service accounts hosted on a computer account ComputerAcct1.

## PARAMETERS

### -Identity

Specifies an Active Directory computer object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- Security Accounts Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If the identifier given is a distinguished name, the partition to search is computed from that distinguished name.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a computer object instance.

## INPUTS

### SambaAD.Management.ADComputer

A computer object is received by the Computer parameter.

## OUTPUTS

### SambaAD.Management.ADServiceAccount

Returns one or more objects that represent the service accounts hosted by the specified computer.

## NOTES

## RELATED LINKS

- Add-ADComputerServiceAccount
- Get-ADComputer
- Remove-ADComputerServiceAccount
