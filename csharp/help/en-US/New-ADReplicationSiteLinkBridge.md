---
source: docset/winserver2025-ps/ActiveDirectory/New-ADReplicationSiteLinkBridge.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adreplicationsitelinkbridge
---

# New-ADReplicationSiteLinkBridge

## SYNOPSIS

Creates a site link bridge in Active Directory for replication.

## DESCRIPTION

The **New-ADReplicationSiteLinkBridge** cmdlet creates a site link bridge in Active Directory for use in replication.
A site link bridge connects two or more site links and enables transitivity between site links.
Each site link in a bridge must have a site in common with another site link in the bridge.

## EXAMPLES

### Example 1: Create a site link bridge

```powershell
New-ADReplicationSiteLinkBridge -Name "NorthAmerica-Asia" -SiteLinksIncluded "NorthAmerica-Europe","Europe-Asia" -Server dc1.fabrikam.com
```

This command creates a site link bridge named NorthAmerica-Asia that bridges the site links NorthAmerica-Europe and Europe-Asia.

### Example 2: Create a site link bridge and set the intersite transport protocol

```powershell
New-ADReplicationSiteLinkBridge -Name "NorthAmerica-Asia" -SiteLinksIncluded "NorthAmerica-Europe","Europe-Asia" -InterSiteTransportProtocol IP -Server dc1.fabrikam.com
```

This command creates a site link bridge named NorthAmerica-Asia that bridges the site links NorthAmerica-Europe and Europe-Asia, and sets the *InterSiteTransportProtocol* value on the new object.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of a site link bridge object to use as a template for a new site link bridge object.

You can use an instance of an existing site link bridge object as a template or you can construct a new site link bridge object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing site link bridge object as a template for a new object.
To retrieve an instance of an existing Active Directory object, use the Get-ADReplicationSiteLinkBridge cmdlet.
Then provide this object to the Instance parameter of the **New-ADReplicationSiteLinkBridge** cmdlet to create a new site link bridge object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADReplicationSiteLinkBridge** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADReplicationSiteLinkBridge** cmdlet to create the new site link bridge object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set raises an error.

### -InterSiteTransportProtocol

Specifies the intersite transport protocol for this site link bridge.
The acceptable values for this parameter are:

- IP
- SMTP

### -Name

Specifies the name of the replication site link bridge object.

### -OtherAttributes

Specifies object attribute values for attributes that are not represented by cmdlet parameters.
You can set one or more parameters at the same time with this parameter.
If an attribute takes more than one value, you can assign multiple values.
To identify an attribute, specify the LDAP display name (**ldapDisplayName**) defined for it in the Active Directory schema.

To specify a single value for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value}`

To specify multiple values for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value1,value2,...}`

You can specify values for more than one attribute by using semicolons to separate attributes.
The following syntax shows how to set values for multiple attributes:

`-OtherAttributes @{'Attribute1LDAPDisplayName'=value; 'Attribute2LDAPDisplayName'=value1,value2;...}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -SiteLinksIncluded

Specifies an array of site links that are included in this site link bridge.
Accepted values for this parameter are the distinguished name, a GUID, or the name of a site link.
This parameter must contain two sites upon creation or else the *Instance* parameter must be included and used.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSiteLinkBridge

A site link bridge object that is a template for the new site link bridge object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationSiteLinkBridge

## NOTES

* By default, all site links are bridged (transitive), and creating a site link design is not required. We recommend that you keep transitivity enabled by not changing this default. However, you must disable bridging for all site links and complete a site link bridge design if either of the following is true:

- Your IP network is not fully routed.
- You need to control the replication flow of the changes made in Active Directory Domain Services (AD DS).

## RELATED LINKS

- Get-ADReplicationSiteLinkBridge
- Remove-ADReplicationSiteLinkBridge
- Set-ADReplicationSiteLinkBridge
