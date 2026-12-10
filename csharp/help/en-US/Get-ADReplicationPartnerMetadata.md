---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationPartnerMetadata.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationpartnermetadata
---

# Get-ADReplicationPartnerMetadata

## SYNOPSIS

Returns the replication metadata for a set of one or more replication partners.

## DESCRIPTION

The **Get-ADReplicationPartnerMetadata** cmdlet returns an Active Directory replication partner metadata object for each of its replication partners which contains all of the relevant replication data for the partners involved.
This includes attributes such as **LastReplicationSuccess** or **LastReplicationAttempt** and other data specific to each pairing of replication partners.
If the results are too verbose for your needs, you can use the *Partition* parameter to specify a partition to narrow down the results.
Optionally, you can use the *Filter* parameter to narrow down results as well.
If no partition or filter are specified for the results, the default naming context is used and metadata for all replication partners is returned.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Get-ADReplicationPartnerMetadata -Target dc1.fabrikam.com -PartnerType Inbound -Server dc1.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Get-ADReplicationPartnerMetadata is not implemented in SambaAD yet.
```

SambaAD does not implement **Get-ADReplicationPartnerMetadata** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. On a domain controller, `samba-tool drs showrepl` reports the replication partners of that controller. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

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

### -Partition

Specifies the partitions whose replication metadata the cmdlet returns, by distinguished name or by one of the keywords `Default`, `Schema` and `Configuration`; `*` names every partition the targets hold.
Without this parameter, or with `Default`, the cmdlet returns the metadata of the default naming context.

### -PartnerType

Specifies an enumeration of the replication types returned by this cmdlet.
The acceptable values for this parameter are:

- Inbound
- Outbound
- Both

### -Scope

Specifies the scope type for the Target parameter when used as input.
The acceptable values for this parameter are:

- Server
- Site
- Domain
- Forest

Server

Site

Domain

Forest

### -Target

Specifies the target for returning replication partner metadata as either one or more domain controllers, sites, domains, or forests.
If multiple values for the target are to be specified, they need to be separated by commas.
This parameter will return results for all the domain controllers specified or for part of the specified container.

## INPUTS

### SambaAD.Management.ADDirectoryServer

A class structure that represents Active Directory server objects.

## OUTPUTS

### SambaAD.Management.ADReplicationPartnerMetadata

A class structure that represents Active Directory replication partner metadata objects.

## NOTES

* The default behavior for this cmdlet is to prompt for server identity. Other tools that have been made available in prior releases of Windows Server to manage replication partnerships include Active Directory Sites and Services and the Repadmin.exe tool. If this cmdlet is aliased, it should use ReplSummary as the alias name value.

## RELATED LINKS
