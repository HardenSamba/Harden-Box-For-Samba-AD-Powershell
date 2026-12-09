---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADReplicationSite.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adreplicationsite
---

# Set-ADReplicationSite

## SYNOPSIS

Sets the replication properties for an Active Directory site.

## DESCRIPTION

The **Set-ADReplicationSite** cmdlet is used to set the properties for an Active Directory site that is being used for replication.
Sites are used in Active Directory to either enable clients to discover network resources (published shares, domain controllers) close to the physical location of a client computer or to reduce network traffic over wide area network (WAN) links.
Sites can also be used to optimize replication between domain controllers.

## EXAMPLES

### Example 1: Set the replication site to prevent connections

```powershell
Set-ADReplicationSite -Identity NorthAmerica -InterSiteTopologyGenerator corp-DC02 -AutomaticInterSiteTopologyGenerationEnabled $False -Server dc1.fabrikam.com
```

The command sets the properties of the site with name NorthAmerica to prevent its intersite topology generator (ISTG) at corp-DC02 from generating connections for intersite replication.

### Example 2: Set replication start times for a filtered list of sites

```powershell
Get-ADReplicationSite -Filter * -Server dc1.fabrikam.com | % {Set-ADReplicationSite $_ -ScheduleHashingEnabled $True -Server dc1.fabrikam.com}
```

This command returns all the sites in the directory and sets the **ScheduleHashingEnabled** property to spread replication start times randomly across the entire schedule interval rather than just the first quarter of the interval.

### Example 3: Set the replication schedule for a site

```powershell
$Schedule = New-Object -TypeName SambaAD.Management.ActiveDirectorySchedule
$Schedule.ResetSchedule()
$Schedule.SetDailySchedule("Twenty","Zero","TwentyTwo","Thirty")
Set-ADReplicationSite -Identity "Asia" -ReplicationSchedule $Schedule -Server dc1.fabrikam.com
```

This example sets the daily replication schedule of the site with name Asia.

## PARAMETERS

### -Add

Specifies values to add to an object property.
Use this parameter to add one or more values to a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can specify multiple values to a property by specifying a comma-separated list of values and more than one property by separating them using a semicolon.
The format for this parameter is:

`-Add @{Attribute1LDAPDisplayName=value1, value2, ...;   Attribute2LDAPDisplayName=value1, value2, ...; AttributeNLDAPDisplayName=value1, value2, ...}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -AutomaticInterSiteTopologyGenerationEnabled

Indicates whether the cmdlet prevents the Knowledge Consistency Checker (KCC) that functions as the intersite topology generator (ISTG) from generating connections for intersite replication.
Use this option when you want to create manual intersite connections (disable the ISTG) but retain the KCC to generate intrasite connections.

### -AutomaticTopologyGenerationEnabled

Indicates whether to enable automatic topology generation.
When enabled, prevents the KCC from generating intrasite connections on all servers in the site.
Disable this option if you use manual connections and do not want the KCC to build connections automatically.

### -Clear

Specifies an array of object properties that are cleared in the directory.
Use this parameter to clear one or more values of a property that cannot be modified using a cmdlet parameter.
To modify an object property, you must use the LDAP display name.
You can modify more than one property by specifying a comma-separated list.
The format for this parameter is:

`-Clear Attribute1LDAPDisplayName, Attribute2LDAPDisplayName`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Description

Specifies a description of the object.
This parameter sets the value of the **Description** property for the object.
The LDAP Display Name (**ldapDisplayName**) for this property is description.

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A connection name
- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Instance

Specifies an instance of a site object to use as a template for a new site object.

You can use an instance of an existing site object as a template or you can construct a new site object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing site object as a template for a new object.
To retrieve an instance of an existing site object, use a cmdlet such as **Get-ADReplicationSite**.
Then provide this object to the Instance parameter of the **New-ADReplicationSite** cmdlet to create a new site object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADReplicationSite** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADReplicationSite** cmdlet to create the new Active Directory object.

Note:  Specified attributes are not validated, so attempting to set attributes that do not exist or cannot be set will raise an error.

### -InterSiteTopologyGenerator

Specifies the server acting as the inter-site topology generator for this site.

### -ManagedBy

Specifies the user or group that manages the object by providing one of the following property values:

- Distinguished name
- GUID (objectGUID)
- Security identifier (objectSid)
- SAM account name (sAMAccountName)

 Note: The identifier in parentheses is the LDAP display name for the property.

This parameter sets the Active Directory attribute with an LDAP display name of managedBy.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -ProtectedFromAccidentalDeletion

Specifies whether to prevent the object from being deleted.
When this property is set to $True, you cannot delete the corresponding object without changing the value of the property.
The acceptable values for this parameter are:

- $False or 0
- $True or 1

### -RedundantServerTopologyEnabled

Indicates whether the cmdlet creates redundant connections between sites before a failure takes place.
When enabled, disables KCC failover.
Requires that automatic detection of failed connections also be disabled (+IS_TOPL_DETECT_STALE_DISABLED).

### -Remove

Specifies that the cmdlet remove values of an object property.
Use this parameter to remove one or more values of a property that cannot be modified using a cmdlet parameter.
To remove an object property, you must use the LDAP display name.
You can remove more than one property by specifying a semicolon-separated list.
The format for this parameter is:

`-Remove @{Attribute1LDAPDisplayName=value[];   Attribute2LDAPDisplayName=value[]}`

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters are applied in the following sequence:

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

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the parameters are applied in the following sequence:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -ReplicationSchedule

Specifies the default replication schedule for connections within this site (intra-site replication).

### -ScheduleHashingEnabled

Indicates whether the cmdlet spreads replication start times randomly across the entire schedule interval rather than just the first quarter of the interval.

### -TopologyCleanupEnabled

Indicates whether the cmdlet enables topology cleanup.
When enabled,  this optional parameter prevents the Knowledge Consistency Checker(KCC) from removing connection objects that it does not need.
Disable this option if you want to take responsibility for removing old redundant connections.
Alternatively, to control or augment the topology, you can use manual connections, which the KCC does not delete.

### -TopologyDetectStaleEnabled

Indicates whether the cmdlet enables topology detect stale.
This parameter option prevents the Knowledge Consistency Checker (KCC) from excluding servers that are unreachable from the topology; that is, the KCC does use an alternate server to reroute replication.
Use this option only if network communication is very unstable and brief outages are expected.

### -TopologyMinimumHopsEnabled

Indicates whether the cmdlet enables topology minimum hops.
When enabled, this parameter prevents the Knowledge Consistency Checker (KCC) from generating optimizing connections in the ring topology of intrasite replication.
Optimizing connections reduce the replication latency in the site and disabling them is not recommended.

### -UniversalGroupCachingEnabled

Indicates whether the cmdlet enables universal group caching.
If this parameter is true, it indicates this site caches universal groups, which are those groups cached on global catalog (GC) servers.
It can be useful in sites with no GC servers available locally.

### -UniversalGroupCachingRefreshSite

Specifies the name of a site.
If universal group caching is enabled, this parameter sets the name of the site from which the cache is pulled.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

### -WindowsServer2000BridgeheadSelectionMethodEnabled

Indicates whether the cmdlet implements the Windows 2000 Server method of selecting a single bridgehead server per directory partition and transport.

### -WindowsServer2000KCCISTGSelectionBehaviorEnabled

Indicates whether the cmdlet implements the Windows 2000 Server method of Intersite Topology Generator (ISTG) selection.
By default, it is disabled.

### -WindowsServer2003KCCBehaviorEnabled

Indicates whether the cmdlet implements Knowledge Consistency Checker (KCC) operation that is consistent with Windows Server 2003 forest functional level.
This option can be set if all domain controllers in the site are running Windows Server 2003.

### -WindowsServer2003KCCIgnoreScheduleEnabled

Indicates whether to ignore schedules.
When the forest functional level Windows Server 2003 or Windows Server 2003 interim is in effect, provides KCC control of the ability to ignore schedules (replication occurs at the designated intervals and is always available).

### -WindowsServer2003KCCSiteLinkBridgingEnabled

Indicates whether the cmdlet enables site link bridging.
When the forest functional level Windows Server 2003 or Windows Server 2003 interim is in effect, provides Knowledge Consistency Checker (KCC) control of the ability to enable or disable site link bridging.

## INPUTS

### None or SambaAD.Management.ADReplicationSite

A site object is received by the *Identity* parameter.

A site object that was retrieved by using the **Get-ADReplicationSite** cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationSite

## NOTES

## RELATED LINKS

- Get-ADReplicationSite
- New-ADReplicationSite
- Remove-ADReplicationSite
