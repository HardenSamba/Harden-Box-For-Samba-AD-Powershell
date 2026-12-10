---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADReplicationSiteLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adreplicationsitelink
---

# Set-ADReplicationSiteLink

## SYNOPSIS

Sets the properties for an Active Directory site link.

## DESCRIPTION

The **Set-ADReplicationSiteLink** cmdlet sets properties on an Active Directory site link.
A site link connects two or more sites.
Replication site links reflect the administrative policy for how sites interconnect and the methods used to transfer replication traffic.
You must connect sites with site links so that domain controllers at each site can replicate Active Directory changes.

## EXAMPLES

### Example 1: Add and remove sites from a replication site link

```powershell
Set-ADReplicationSiteLink -Identity "Europe-Asia" -SitesIncluded @{Add="Asia2";Remove="Asia"} -Server dc1.fabrikam.com
```

This command adds the site Asia2 to the replication site link Europe-Asia, and removes the site Asia.

### Example 2: Set a property on filtered sites

```powershell
Get-ADReplicationSiteLink -Filter "ReplicationFrequencyInMinutes -ge 60" -Properties Cost -Server dc1.fabrikam.com | % {Set-ADReplicationSiteLink $_ -Cost 200 -Server dc1.fabrikam.com}
```

This command gets all the site links in the directory with replication frequency greater than or equal to 60 minutes, and then sets the **Cost** property on these site link objects to 200.

### Example 3: Set the daily replication schedule for a replication site link

```powershell
$Schedule = New-Object -TypeName SambaAD.Management.ActiveDirectorySchedule
$Schedule.ResetSchedule()
$Schedule.SetDailySchedule("Twenty","Zero","TwentyTwo","Thirty")
Set-ADReplicationSiteLink -Identity "NorthAmerica-SouthAmerica" -ReplicationSchedule $Schedule -Server dc1.fabrikam.com
```

This command sets the daily replication schedule of the site link with name NorthAmerica-SouthAmerica.

### Example 4: Enable change notification for a replication site link

```powershell
Set-ADReplicationSiteLink -Identity "Europe-Asia" -Replace @{'options'=1} -Server dc1.fabrikam.com
```

This command enables change notification on the site link with the name Europe-Asia.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the Lightweight Directory Access Protocol (LDAP) display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations will be performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Clear

Specifies an array of object properties that will be cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Clear Attribute1LDAPDisplayName, Attribute2LDAPDisplayName`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations will be performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Cost

Specifies the cost to be placed on the site link.
For more information on determining the cost, see [Determining the Cost](https://go.microsoft.com/fwlink/?LinkId=221871) in the TechNet Library: http://go.microsoft.com/fwlink/?LinkId=221871.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP display name (**ldapDisplayName**) for this property is description.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Instance

Specifies an instance of a site link object to use as a template for a new site link object.

You can use an instance of an existing site link object as a template or you can construct a new site link object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing site link object as a template for a new object.
To retrieve an instance of an existing site link object, use a cmdlet such as **Get-ADReplicationSiteLink**.
Then provide this object to the *Instance* parameter of the **New-ADReplicationSiteLink** cmdlet to create a new site link object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADReplicationSiteLink** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADReplicationSiteLink** cmdlet to create the new Active Directory object.

Note: Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters will be applied in the following sequence:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Replace

Specifies values for an object property that will replace the current values.
Use this parameter to replace one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Replace @{Attribute1LDAPDisplayName=value[],   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters will be applied in the following sequence:

- **Remove**
- **Add**
- **Replace**
- **Clear**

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
For **Set-ADReplicationSiteLink** operations, you can add or include new sites within an existing site link by specifying them using this parameter.
You do not have to specify all previously listed sites already within this link.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationSiteLink

A site link object is received by the *Identity* parameter.

A site link object that was retrieved by using the **Get-ADReplicationSiteLink** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationSiteLink

## NOTES

## RELATED LINKS

- Get-ADReplicationSiteLink
- New-ADReplicationSiteLink
- Remove-ADReplicationSiteLink
