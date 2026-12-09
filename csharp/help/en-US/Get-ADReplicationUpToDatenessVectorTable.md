---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationUpToDatenessVectorTable.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationuptodatenessvectortable
---

# Get-ADReplicationUpToDatenessVectorTable

## SYNOPSIS

Displays the highest Update Sequence Number (USN) for the specified domain controller.

## DESCRIPTION

The **Get-ADReplicationUpToDatenessVectorTable** cmdlet displays the highest Update Sequence Number (USN) for the specified domain controller(s).
This information shows how up-to-date a replica is with its replication partners.
During replication, each object that is replicated has USN and if the object is modified, the USN is incremented.
The value of the USN for a given object is local to each domain controller where it has replicated are number is different on each domain controller.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Get-ADReplicationUpToDatenessVectorTable -Target dc1.fabrikam.com -Partition Default -Server dc1.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Get-ADReplicationUpToDatenessVectorTable is not implemented in SambaAD yet.
```

SambaAD does not implement **Get-ADReplicationUpToDatenessVectorTable** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -EnumerationServer

Specifies the Active Directory Domain Services instance to connect to, by providing one of the following values for a corresponding domain name or directory server.

Specify the instance in one of the following ways:

Domain name values:

- Fully qualified domain name
- NetBIOS name

Directory server values:

- Fully qualified directory server name
- NetBIOS name
- Fully qualified directory server name and port

The default value for this parameter is determined by one of the following methods in the order that they are listed:

- By using the *Server* value from objects passed through the pipeline
- By using the domain of the computer running Windows PowerShell

### -Filter

Specifies a filter in the provider's format or language.
The value of this parameter qualifies the *Path* parameter.
The syntax of the filter, including the use of wildcards, depends on the provider.
Filters are more efficient than other parameters, because the provider applies them when retrieving the objects, rather than having Windows PowerShell filter the objects after they are retrieved.

### -Scope

Specifies the type of object used as input by the *Target* parameter.
The acceptable values for this parameter are:

- Server
- Site
- Domain
- Forest

### -Target

Specifies either one or more (using a comma separated list) of Active Directory domain controllers, sites, domains, or forests.
It will return results for all the domain controllers that are specified or that are part of the specified container.

## INPUTS

### SambaAD.Management.ADDirectoryServer

A class structure that contains one or more Active Directory server objects.

## OUTPUTS

### SambaAD.Management.ADReplicationUpToDatenessVector

A class structure that contains one or more Active Directory replication up-to-dateness (UTD) vector tables.

## NOTES

## RELATED LINKS
