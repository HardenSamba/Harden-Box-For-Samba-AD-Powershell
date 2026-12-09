---
source: docset/winserver2025-ps/ActiveDirectory/Move-ADDirectoryServer.md
online: https://learn.microsoft.com/powershell/module/activedirectory/move-addirectoryserver
---

# Move-ADDirectoryServer

## SYNOPSIS

Moves a directory server in Active Directory to a new site.

## DESCRIPTION

The **Move-ADDirectoryServer** cmdlet moves a directory server in Active Directory to a new site within the same domain.

The *Identity* parameter specifies the directory server to move.
You can specify a directory server object by one of the following values:

- Name of the server object (name)
- A distinguished name  of the NTDS Settings object
- A distinguished name of the server object that represents the directory server
- GUID (objectGUID) of server object under the configuration partition
- GUID (objectGUID) of NTDS settings object under the configuration partition

You can also set the *Identity* parameter to a directory server object variable such as `$<localDirectoryServerObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADDomainController** cmdlet to get a directory server object and then pass that object through the pipeline to the **Move-ADDirectoryServer** cmdlet.

The *Site* parameter specifies the new site for the directory server.
You can identify a site by its distinguished name or GUID.

## EXAMPLES

### Example 1: Move a domain controller to an existing site

```powershell
Move-ADDirectoryServer -Identity "USER01-DC2" -Site "Branch-Office-Site" -Server dc1.fabrikam.com
```

This command moves the domain controller USER01-DC2 to the site Branch-Office-Site.

### Example 2: Move read-only domain controllers to an existing site

```powershell
Get-ADDomainController -Filter "IsReadOnly -eq `$True" -Server dc1.fabrikam.com | Move-ADDirectoryServer -Site "RODC-Site-Name" -Server dc1.fabrikam.com
```

This command moves all Read-Only domain controllers to the site RODC-Site-Name.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory server object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.

- Name of the server object (name)

Note: When you type this value in Windows PowerShell, you must use the backtick (\`) as an escape character for the dollar sign ($), for example, *asia-w7-vm4`$instance1*.

For other Active Directory instances, use the value of the name property.

- A distinguished Name of the NTDS Settings object
- A distinguished name of the server object that represents the directory server
- GUID (objectGUID) of server object under the configuration partition
- GUID (objectGUID) of NTDS settings object under the configuration partition

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Site

Specifies the new site for the directory server.
You can identify the site by one of the following property values.
Note: The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A name (name)

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADDirectoryServer

A directory server object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Move-ADDirectoryServerOperationMasterRole
