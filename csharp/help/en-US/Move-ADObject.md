---
source: docset/winserver2025-ps/ActiveDirectory/Move-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/move-adobject
---

# Move-ADObject

## SYNOPSIS

Moves an Active Directory object or a container of objects to a different container or domain.

## DESCRIPTION

The **Move-ADObject** cmdlet moves an object or a container of objects from one container to another or from one domain to another within the same forest.

When an object is moved between domains, both the source DC and the target DC need to be the RID Master of their domains. If a different DC is being used, you will receive the following error:

move-adobject : The requested operation could not be performed because the directory service is not the master for that type of operation

The *Identity* parameter specifies the Active Directory object or container to move.
You can identify an object or container by its distinguished name or GUID.
You can also set the *Identity* parameter to an object variable such as `$<localObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADObject** cmdlet to retrieve an object and then pass the object through the pipeline to the Move-ADObject cmdlet.
You can also use the **Get-ADGroup**, **Get-ADUser**, **Get-ADComputer**, **Get-ADServiceAccount**, **Get-ADOrganizationalUnit**, and **Get-ADFineGrainedPasswordPolicy** cmdlets to get an object that you can pass through the pipeline to this cmdlet.

The *TargetPath* parameter must be specified.
This parameter identifies the new location for the object or container.

The cmdlet also moves the password when a user or computer object is moved across domains within a forest.

## EXAMPLES

### Example 1: Move an OU to a new location

```powershell
Move-ADObject -Identity "OU=ManagedGroups,DC=Fabrikam,DC=Com" -TargetPath "OU=Managed,DC=Fabrikam,DC=Com" -Server dc1.fabrikam.com
```

This command moves the organizational unit (OU) ManagedGroups to a new location.
The OU ManagedGroups must not be protected from accidental deletion for the successful move.

### Example 2: Move an object to a new location

```powershell
Move-ADObject -Identity "8d0bcc44-c826-4dd8-af5c-2c69960fbd47" -TargetPath "OU=Managed,DC=Fabrikam,DC=Com" -Server dc1.fabrikam.com
```

This command moves the object identified by the specified GUID to the new location.

### Example 3: Move an object to a location specified by GUID

```powershell
Move-ADObject -Identity "8d0bcc44-c826-4dd8-af5c-2c69960fbd47" -TargetPath "1c2ea8a8-c2b7-4a87-8190-0e8a166aee16" -Server dc1.fabrikam.com
```

This command moves an object to a new location.
Both the object and the target path are specified using GUIDs.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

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
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -TargetPath

Specifies the new location for the object.
This location must be the path to a container or organizational unit.

### -TargetServer

Specifies the Active Directory instance to use by providing the following value for a corresponding domain name or directory server.

Note: A cross-domain move requires a fully qualified server name and the use of the RID Master in both domains.

Domain name values:

- Fully qualified domain name (FQDN)

Directory server values:

- Fully qualified directory server name
- Fully qualified directory server name and port

SambaAD: a server other than the one *Server* names stops the cmdlet with `ADNotSupportedException`: samba-adws does not forward the cross-domain move control.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.AObject

An Active Directory object is received by the *Identity* parameter.
Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADOrganizationalUnit**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Get-ADObject
- New-ADObject
- Remove-ADObject
- Rename-ADObject
- Restore-ADObject
- Set-ADObject
- Sync-ADObject
