---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADReplicationQueueOperation.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adreplicationqueueoperation
---

# Get-ADReplicationQueueOperation

## SYNOPSIS

Returns the contents of the replication queue for a specified server.

## DESCRIPTION

The **Get-ADReplicationQueueOperation** cmdlet returns all of the pending operations in the replication queue.
While replication operations are pending, this cmdlet can be useful for determining the status of queued operations.

You can call the **Get-ADReplicationQueueOperation** cmdlet from script to observe when operations are moved out of the queue as they are replicated.
It also allows for filtering on any of the properties on the **ADReplicationOperation** object.

The replication queue operates in the following manner: suppose a domain controller has five inbound replication connections.
As the domain controller formulates change requests, either by a schedule being reached or from a notification, it adds a work item for each request to the end of the queue of pending synchronization requests.
Each pending synchronization request represents one \<source domain controller, directory partition\> pair, such as synchronize the schema directory partition from DC1 or delete the ApplicationX directory partition.

When a work item has been received into the queue, notification and polling intervals do not apply.
Instead, the domain controller processes the item (begins synchronizing from its source) as soon as the work item reaches the front of the replication queue.
This process continues until either the destination is fully synchronized with the source domain controller, an error occurs, or the synchronization is pre-empted by a higher-priority operation.

## EXAMPLES

### Example 1: What the cmdlet does in SambaAD today

```powershell
try {
    Get-ADReplicationQueueOperation -Server dc1.fabrikam.com
} catch [System.NotImplementedException] {
    $_.Exception.Message
}
```

```output
Get-ADReplicationQueueOperation is not implemented in SambaAD yet.
```

SambaAD does not implement **Get-ADReplicationQueueOperation** yet. The call stops with the terminating error `System.NotImplementedException` before it contacts the domain controller, so a script can tell it apart from a failure on the server. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Filter

Specifies a filter in the provider's format or language.
The value of this parameter qualifies the *Path* parameter.
The syntax of the filter, including the use of wildcards, depends on the provider.
Filters are more efficient than other parameters, because the provider applies them when retrieving the objects, rather than having Windows PowerShell filter the objects after they are retrieved.

## INPUTS

### SambaAD.Management.ADDirectoryServer

A class structure that represents one or more Active Directory servers.

## OUTPUTS

### SambaAD.Management.ADReplicationOperation

A class structure that represents one or more Active Directory replication operations.

## NOTES

## RELATED LINKS
