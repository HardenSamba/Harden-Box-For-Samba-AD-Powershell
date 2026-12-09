---
source: docset/winserver2025-ps/ActiveDirectory/New-ADReplicationSiteLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-adreplicationsitelink
---

# New-ADReplicationSiteLink

## SYNOPSIS

Creates a new Active Directory site link for in managing replication.

## DESCRIPTION

The **New-ADReplicationSiteLink** cmdlet can be used to create a new Active Directory site link.
A site link connects two or more sites.
Site links reflect the administrative policy for how sites are to be interconnected and the methods used to transfer replication traffic.
You must connect sites with site links so that domain controllers at each site can replicate Active Directory changes.

## EXAMPLES

### Example 1: Create a replication site link

```powershell
New-ADReplicationSiteLink -Name "NorthAmerica-Europe" -SitesIncluded NorthAmerica,Europe -Server dc1.fabrikam.com
```

This command creates a new site link named NorthAmerica-Europe linking the two sites NorthAmerica and Europe.

### Example 2: Create a replication site link and set properties for it

```powershell
New-ADReplicationSiteLink -Name "Europe-Asia" -SitesIncluded Europe,Asia -Cost 100 -ReplicationFrequencyInMinutes 15 -InterSiteTransportProtocol IP -Server dc1.fabrikam.com
```

This command creates a new site link named Europe-Asia linking two sites Europe and Asia, and set the *Cost*, *ReplicationFrequencyInMinutes*, and *InterSiteTransportProtocol* on the new object.

### Example 3: Create a replication site link and set its replication schedule

```powershell
$Schedule = New-Object -TypeName SambaAD.Management.ActiveDirectorySchedule
$Schedule.ResetSchedule()
$Schedule.SetDailySchedule("Twenty","Zero","TwentyTwo","Thirty")
New-ADReplicationSiteLink -Name "NorthAmerica-SouthAmerica" -SitesIncluded NorthAmerica,SouthAmerica -ReplicationSchedule $Schedule -Server dc1.fabrikam.com
```

This example creates a new site link named NorthAmerica-SouthAmerica linking two sites NorthAmerica and SouthAmerica, and set the daily *ReplicationSchedule* from 20:00 to 22:30.

### Example 4: Create a replication site link and enable change notification for it

```powershell
New-ADReplicationSiteLink -Name "Europe-Asia" -SitesIncluded Europe,Asia -OtherAttributes @{'options'=1} -Server dc1.fabrikam.com
```

This command creates a new site link named Europe-Asia to link two sites, Europe and Asia.
The command also enables change notification on the new object.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Cost

Specifies the cost to be placed on the site link.
For more information on determining the cost, see [Determining the Cost](https://go.microsoft.com/fwlink/?LinkId=221871) in the TechNet Library: http://go.microsoft.com/fwlink/?LinkId=221871.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) for this property is description.

### -Instance

Specifies an instance of a site link object to use as a template for a new site link object.

You can use an instance of an existing site link object as a template or you can construct a new site link object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing site link object as a template for a new object.
To retrieve an instance of an existing site link object, use a cmdlet such as **Get-ADReplicationSiteLink**.
Then provide this object to the *Instance* parameter of the **New-ADReplicationSiteLink** cmdlet to create a new Active Directory object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADReplicationSiteLink** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the Instance parameter of the **New-ADReplicationSiteLink** cmdlet to create the new site link object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set raises an error.

### -InterSiteTransportProtocol

Specifies a valid intersite transport protocol option.
The acceptable values for this parameter are:

- IP
- SMTP

### -Name

Specifies the name of the site link.
This parameter sets the **Name** property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -OtherAttributes

Specifies object attribute values for attributes that are not represented by cmdlet parameters.
You can set one or more parameters at the same time with this parameter.
If an attribute takes more than one value, you can assign multiple values.
To identify an attribute, specify the LDAPDisplayName (**ldapDisplayName**) defined for it in the Active Directory schema.

Syntax:

To specify a single value for an attribute:

`-OtherAttributes @{'AttributeLDAPDisplayName'=value}`

To specify multiple values for an attribute

`-OtherAttributes @{'AttributeLDAPDisplayName'=value1,value2,...}`

You can specify values for more than one attribute by using semicolons to separate attributes.
The following syntax shows how to set values for multiple attributes:

`-OtherAttributes @{'Attribute1LDAPDisplayName'=value; 'Attribute2LDAPDisplayName'=value1,value2;...}`

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ReplicationFrequencyInMinutes

Species the frequency, in minutes, for which replication will occur where this site link is in use between sites.
Active Directory preserves bandwidth between sites by minimizing the frequency of replication and by allowing you to schedule the availability of site links for replication.
By default, intersite replication across each site link occurs every 180 minutes (3 hours).
You can adjust this frequency to match your specific needs.
Be aware that increasing this frequency increases the amount of bandwidth used by replication.

### -ReplicationSchedule

Specifies the default replication schedule for any connections within this site link (intra-site replication).
This allows you to schedule the availability of site links for use by replication.
By default, a site link is available to carry replication traffic 24 hours a day, 7 days a week.
You can limit this schedule to specific days of the week and times of day.
You can, for example, schedule intersite replication so that it only occurs after normal business hours.

### -SitesIncluded

Specifies the list of sites included in the site link.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSiteLink

A site link object that is a template for the new site link object is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationSiteLink

## NOTES

## RELATED LINKS

- Get-ADReplicationSiteLink
- Remove-ADReplicationSiteLink
- Set-ADReplicationSiteLink
