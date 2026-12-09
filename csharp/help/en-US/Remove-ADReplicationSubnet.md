---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADReplicationSubnet.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adreplicationsubnet
---

# Remove-ADReplicationSubnet

## SYNOPSIS

Deletes the specified Active Directory replication subnet object from the directory.

## DESCRIPTION

The **Remove-ADReplicationSubnet** cmdlet deletes the specified Active Directory replication subnet object from the directory.
Subnet objects (class subnet) define network subnets in Active Directory.
A network subnet is a segment of a TCP/IP network to which a set of logical IP addresses is assigned.
Subnets group computers in a way that identifies their physical proximity on the network.
Subnet objects in Active Directory are used to map computers to sites.

## EXAMPLES

### Example 1: Remove a specified subnet

```powershell
Remove-ADReplicationSubnet -Identity "10.0.0.0/25" -Server dc1.fabrikam.com
```

This cmdlet removes the subnet identified as 10.0.0.0/25.

### Example 2: Remove a filtered list of subnets

```powershell
Get-ADReplicationSubnet -Filter "Location -like '*Japan'" -Server dc1.fabrikam.com | Remove-ADReplicationSubnet -Server dc1.fabrikam.com
```

This command gets all the subnets in Japan and removes them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSubnet

A subnet object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Get-ADReplicationSubnet
- New-ADReplicationSubnet
- Set-ADReplicationSubnet
