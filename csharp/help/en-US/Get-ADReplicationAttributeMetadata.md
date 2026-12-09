---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationAttributeMetadata.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationattributemetadata
---

# Get-ADReplicationAttributeMetadata

## SYNOPSIS

Gets the replication metadata for one or more Active Directory replication partners.

## DESCRIPTION

The **Get-ADReplicationAttributeMetadata** cmdlet gets the replication metadata for one or more attributes on a given object.
The metadata is contained in the following two directory objects:

- Single-value attribute: **msDS-ReplAttributeMetaData**
- Multi-value attribute: **msDS-ReplValueMetaData**

The cmdlet parses the byte array(s) and returns the data in a readable format.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Get-ADReplicationAttributeMetadata -Object 'CN=Domain Admins,CN=Users,DC=fabrikam,DC=com' -Server dc1.fabrikam.com -ShowAllLinkedValues
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Get-ADReplicationAttributeMetadata is not implemented in SambaAD yet.
```

SambaAD does not implement **Get-ADReplicationAttributeMetadata** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Filter

Specifies a filter in the provider's format or language.
The value of this parameter qualifies the *Path* parameter.
The syntax of the filter, including the use of wildcards, depends on the provider.
Filters are more efficient than other parameters, because the provider applies them when retrieving the objects, rather than having Windows PowerShell filter the objects after they are retrieved.

### -IncludeDeletedObjects

Specifies to retrieve deleted objects and the deactivated forward and backward links.
When this parameter is specified, the cmdlet uses the following Lightweight Directory Access Protocol (LDAP) controls:

- Show Deleted Objects (1.2.840.113556.1.4.417)
- Show Deactivated Links (1.2.840.113556.1.4.2065)

Note: If this parameter is not specified, the cmdlet does not return or operate on deleted objects.

### -Object

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -Properties

Specifies a list of one or more attribute names as a comma separated list to return the metadata for replication partners.
This parameter also accepts * (wildcard) to indicate to return all attributes set on the object.

### -ShowAllLinkedValues

Indicates that the cmdlet returns all linked values if the attribute returned is multi-valued.

## INPUTS

### SambaAD.Management.ADObject

A class structure that represents the Active Directory objects.

## OUTPUTS

### SambaAD.Management.ADReplicationAttributeMetadata

A class structure that represents Active Directory replication attribute metadata objects.

## NOTES

* The default behavior for this cmdlet is to prompt for object identity. Other tools that have been provided to manage this feature in previous releases of Windows Server include the Repadmin.exe command-line tool.

## RELATED LINKS
