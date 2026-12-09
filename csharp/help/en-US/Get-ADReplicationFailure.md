---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationFailure.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationfailure
---

# Get-ADReplicationFailure

## SYNOPSIS

Returns a collection of data describing an Active Directory replication failure.

## DESCRIPTION

The return object is of type **ADReplicationFailure**.
This cmdlet returns the list of failures in the **ADReplicationSummary** object for a specific server.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Get-ADReplicationFailure -Target dc1.fabrikam.com -Server dc1.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Get-ADReplicationFailure is not implemented in SambaAD yet.
```

SambaAD does not implement **Get-ADReplicationFailure** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. On a domain controller, `samba-tool drs showrepl` reports the replication partners of that controller and the failures of each. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -EnumeratingServer

Specifies the Active Directory Domain Services (AD DS) instance to connect to, by providing one of the following values for a corresponding domain name or directory server.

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
It returns results for all the domain controllers that are specified or that are part of the specified container.

## INPUTS

### SambaAD.Management.ADDirectoryServer

A class structure that contains one or more Active Directory server objects.

## OUTPUTS

### SambaAD.Management.ADReplicationFailure

A class structure that represents Active Directory replication failure objects.

## NOTES

## RELATED LINKS
