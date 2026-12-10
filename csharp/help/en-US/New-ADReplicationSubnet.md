---
source: docset/winserver2025-ps/ActiveDirectory/New-ADReplicationSubnet.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adreplicationsubnet
---

# New-ADReplicationSubnet

## SYNOPSIS

Creates an Active Directory replication subnet object.

## DESCRIPTION

The **New-ADReplicationSubnet** cmdlet creates a new Active Directory subnet object.
Subnet objects (class subnet) define network subnets in Active Directory.
A network subnet is a segment of a TCP/IP network to which a set of logical IP addresses is assigned.
Subnets group computers in a way that identifies their physical proximity on the network.
Subnet objects in Active Directory are used to map computers to sites.

## EXAMPLES

### Example 1: Create a subnet

```powershell
New-ADReplicationSubnet -Name "10.0.0.0/25" -Server dc1.fabrikam.com
```

This command creates a subnet named 10.0.0.0/25.

### Example 2: Create a subnet for a specified location

```powershell
New-ADReplicationSubnet -Name "10.10.0.0/22" -Site Asia -Location "Tokyo,Japan" -Server dc1.fabrikam.com
```

This command creates a new subnet named 10.10.0.0/22 with Asia as its associated site, and sets the **Location** property to Tokyo,Japan.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP Display Name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of a subnet object to use as a template for a new subnet object.

You can use an instance of an existing subnet object as a template or you can construct a new subnet object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing subnet object as a template for a new subnet object.
To retrieve an instance of an existing subnet object, use the Get-ADReplicationSubnet cmdlet.
Then provide this object to the *Instance* parameter of the **New-ADReplicationSubnet** cmdlet to create a new subnet object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADReplicationSubnet** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADReplicationSubnet** cmdlet to create the new subnet object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set raises an error.

### -Location

Specifies a description of the physical location of this subnet.

### -Name

Specifies the name of the subnet.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

Subnet names in Active Directory take the form network/bits masked.
For example, the subnet object 172.16.72.0/22 has a subnet of 172.16.72.0 and a 22-bit subnet mask.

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

The following examples show how to use this parameter.

To set the value of a custom attribute called favColors that takes a set of Unicode strings, use the following syntax:

`-OtherAttributes @{'favColors'="pink","purple"}`

To set values for favColors and dateOfBirth simultaneously, use the following syntax:

`-OtherAttributes @{'favColors'="pink","purple"; 'dateOfBirth'=" 01/01/1960"}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Site

Specifies the site associated with this subnet.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSubnet

A subnet object that is a template for the new subnet object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationSubnet

## NOTES

## RELATED LINKS

- Get-ADReplicationSubnet
- Remove-ADReplicationSubnet
- Set-ADReplicationSubnet
