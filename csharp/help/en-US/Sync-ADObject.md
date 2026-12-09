---
source: docset/winserver2025-ps/ActiveDirectory/Sync-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/sync-adobject
---

# Sync-ADObject

## SYNOPSIS

Replicates a single object between any two domain controllers that have partitions in common.

## DESCRIPTION

The **Sync-ADObject** cmdlet replicates a single object between any two domain controllers that have partitions in common.
The two domain controllers do not need to be direct replication partners.
You can also use this cmdlet to populate passwords in a read-only domain controller (RODC) cache.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Sync-ADObject -Object 'CN=AccountManagers,OU=AccountDeptOU,DC=fabrikam,DC=com' -Source dc1.fabrikam.com -Destination dc2.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Sync-ADObject is not implemented in SambaAD yet.
```

SambaAD does not implement **Sync-ADObject** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Destination

Specifies the identity of the Active Directory server that acts as the destination for synchronizing this data.
This parameter works similarly to the **Server** parameter as used on the **Set-ADObject** cmdlet with some restrictions.
It does not allow domain or forest names to be used.
Valid formats for specifying the destination server are:

- Host name
- Host name and port
- Fully qualified directory server name and port
- IP address
- IP address and port

### -Object

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -PasswordOnly

Indicates that this cmdlet populates a read-only domain controller (RODC) password cache with the password of the account specified in the **Object** parameter.
If specified, no data other than the password is replicated.

### -Source

Specifies the identity of the Active Directory server that acts as the source for synchronizing this data.
This parameter works similarly to the **Server** parameter as used on the **Set-ADObject** cmdlet with some restrictions.
You cannot use domain or forest names.

Valid formats for specifying the destination server are the following:

- Host name
- Host name and port
- Fully qualified directory server name and port
- IP address
- IP address and port

## INPUTS

### SambaAD.Management.ADObject

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

## OUTPUTS

## NOTES

## RELATED LINKS

- Get-ADObject
- Move-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Restore-ADObject
- Set-ADObject
