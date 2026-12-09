---
source: docset/winserver2025-ps/ActiveDirectory/Move-ADDirectoryServerOperationMasterRole.md
online: https://learn.microsoft.com/powershell/module/activedirectory/move-addirectoryserveroperationmasterrole
---

# Move-ADDirectoryServerOperationMasterRole

## SYNOPSIS

Moves operation master roles to an Active Directory directory server.

## DESCRIPTION

The **Move-ADDirectoryServerOperationMasterRole** cmdlet moves one or more operation master roles to a directory server.
You can move operation master roles to a directory server in a different domain if the credentials are the same in both domains.

The *Identity* parameter specifies the directory server that receives the roles.
You can specify a directory server object by one of the following values:

- Name of the server object (name)
- The distinguished name of the NTDS Settings object
- The distinguished name of the server object that represents the directory server
- GUID (objectGUID) of server object under the configuration partition
- GUID (objectGUID) of NTDS settings object under the configuration partition

The following is an example of this syntax:

`asia-w7-vm4$instance1`

When you type this value in Windows PowerShell, you must use the backtick (\`) as an escape character for the dollar sign ($).
Therefore, for this example, you would type the following:

*asia-w7-vm4\`$instance1*

You can also set the parameter to a directory server object variable, such as `$<localDirectoryServerObject>`.

The **Move-ADDirectoryServerOperationMasterRole** cmdlet provides two options for moving operation master roles:

**Role transfer**, which involves transferring roles to be moved by running the cmdlet using the *Identity* parameter to specify the current role holder and the *OperationMasterRole* parameter to specify the roles for transfer.
This is the recommended option.

Operation roles include PDCEmulator, RIDMaster, InfrastructureMaster, SchemaMaster, or DomainNamingMaster.
To specify more than one role, use a comma-separated list.

**Role seizure**, which involves seizing roles you previously attempted to transfer by running the cmdlet a second time using the same parameters as the transfer operation, and adding the *Force* parameter.
The *Force* parameter must be used as a switch to indicate that seizure, instead of transfer, of operation master roles is being performed.
This operation still attempts graceful transfer first, then seizes if transfer is not possible.

Unlike using Ntdsutil.exe to move operation master roles, the **Move-ADDirectoryServerOperationMasterRole** cmdlet can be remotely executed from any domain joined computer where the Active Directory module for Windows PowerShell administration module is installed and available for use.
This can make the process of moving roles simpler and easier to centrally administer as each of the two command operations required can be run remotely and do not have to be locally executed at each of the corresponding role holders involved in the movement of the roles, for instance, role transfer only allowed at the old role holder, role seizure only allowed at the new role holder.

## EXAMPLES

### Example 1: Move a PDC emulator to a domain controller

```powershell
Move-ADDirectoryServerOperationMasterRole -Identity "USER01-DC1" -OperationMasterRole PDCEmulator -Server dc1.fabrikam.com
```

This command moves the primary domain controller (PDC) Emulator role to the domain controller USER01-DC1.

SambaAD cannot transfer a role: a transfer is an operation of the controller that is to hold the role, which samba-adws does not offer. Without *Force*, the cmdlet raises **ADNotSupportedException** before anything is sent, if the role would move. Run `samba-tool fsmo transfer --role=pdc` on USER01-DC1 instead.

### Example 2: Seize specific roles for a specified user

```powershell
Move-ADDirectoryServerOperationMasterRole -Identity USER04-DC1 -OperationMasterRole RIDMaster,InfrastructureMaster,DomainNamingMaster -Force -Server dc1.fabrikam.com
```

This command seizes the roles RID master, infrastructure master, and domain naming master.

SambaAD seizes a role as `samba-tool fsmo seize --force` does: it replaces **fSMORoleOwner** of the role's object with the NTDS Settings object of USER04-DC1, through the Web Services of USER04-DC1, which must run samba-adws, and reads it back there. It writes a warning when another controller holds the role. Seize a role only when its holder is gone for good.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Force

Indicates that the cmdlet is used for seize operations on domain controllers with the flexible single master operations (FSMO) role.

### -Identity

Specifies an Active Directory server object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.

- Name of the server object (name)

Note: When you type this value in Windows PowerShell, you must use the backtick (\`) as an escape character for the dollar sign ($).
For instance, *asia-w7-vm4\`$instance1*.

For other Active Directory instances, use the value of the name property.

- The distinguished name of the NTDS Settings object
- The distinguished name of the server object that represents the directory server
- GUID (objectGUID) of server object under the configuration partition
- GUID (objectGUID) of NTDS settings object under the configuration partition

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -OperationMasterRole

Specifies one or more operation master roles to move to the specified directory server in Active Directory Domain Services.
The acceptable values for this parameter are:

- PDCEmulator or 0
- RIDMaster or 1
- InfrastructureMaster or 2
- SchemaMaster or 3
- DomainNamingMaster or 4

To specify multiple operation master roles, use a comma-separated list.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADDirectoryServer

A directory server object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADDirectoryServer

Returns the modified directory server object when the *PassThru* parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Move-ADDirectoryServer
