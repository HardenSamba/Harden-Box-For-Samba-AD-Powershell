---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADReplicationConnection.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adreplicationconnection
---

# Set-ADReplicationConnection

## SYNOPSIS

Sets properties on Active Directory replication connections.

## DESCRIPTION

The **Set-ADReplicationConnection** cmdlet sets properties on Active Directory replication connections.
Connections are used to enable domain controllers to replicate with each other.
A connection defines a one-way, inbound route from one domain controller, the source, to another domain controller, the destination.
The Kerberos consistency checker (KCC) reuses existing connections where it can, deletes unused connections, and creates new connections if none exist that meet the current need.

## EXAMPLES

### Example 1: Set a replication connection to a specified domain controller

```powershell
Set-ADReplicationConnection -Identity "5f98e288-19e0-47a0-9677-57f05ed54f6b" -ReplicateFromDirectoryServer corp-DC01 -Server dc1.fabrikam.com
```

This command sets the replication connection with GUID 5f98e288-19e0-47a0-9677-57f05ed54f6b to replicate from corp-DC01.

### Example 2: Set a daily replication schedule

```powershell
$Schedule = New-Object -TypeName SambaAD.Management.ActiveDirectorySchedule
$Schedule.ResetSchedule()
$Schedule.SetDailySchedule("Twenty","Zero","TwentyTwo","Thirty")
Get-ADReplicationConnection -Filter "ReplicateFromDirectoryServer -eq 'corp-DC01'" -Properties ReplicationSchedule -Server dc1.fabrikam.com | % {Set-ADReplicationConnection $_ -ReplicationSchedule $Schedule -Server dc1.fabrikam.com}
```

This command gets all of the replication connections in the directory that replicates from corp-DC01, and then sets the daily replication schedule on these connection objects.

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

### -Identity

Specifies an Active Directory object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

Derived types, such as the following are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -Instance

Specifies an instance of an Active Directory object to use as a template for a new Active Directory object.

You can use an instance of an existing Active Directory object as a template or you can construct a new Active Directory object by using the Windows PowerShell command line or by using a script.

Method 1: Use an existing Active Directory object as a template for a new object.
To retrieve an instance of an existing Active Directory object, use a cmdlet such as **Get-ADObject**.
Then provide this object to the *Instance* parameter of the New-ADObject cmdlet to create a new Active Directory object.
You can override property values of the new object by setting the appropriate parameters.

Method 2: Create a new **ADObject** and set the property values by using the Windows PowerShell command line interface.
Then pass this object to the *Instance* parameter of the **New-ADObject** cmdlet to create the new Active Directory object.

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

When you use the *Add*, *Remove*, *Replace*, and *Clear* parameters together, the operations are performed in the following order:

- **Remove**
- **Add**
- **Replace**
- **Clear**

### -ReplicateFromDirectoryServer

Specifies the domain controller to use as a source for this replication connection.

### -ReplicationSchedule

Specifies the schedule on which the source server is available for replication.

Replication occurs at intervals that administrators can schedule so that use of expensive WAN links is managed.
Use this parameter to specify the replication intervals.
For more information on how replication topology works, see [How Active Directory Replication Topology Works](https://go.microsoft.com/fwlink/?LinkId=223932) on TechNet.

To specify the replication schedule:

1. Create a new Active Directory schedule object.
    For example:

    `$Schedule = New-Object -TypeName SambaAD.Management.ActiveDirectorySchedule;`

2. Edit the schedule on the Active Directory schedule object.
    For example:

    `$Schedule.ResetSchedule();`

    `$Schedule.SetDailySchedule("Twenty","Zero","TwentyTwo","Thirty");`

3. Using the Active Directory schedule object, set the replication schedule of the connection.

    `Set-ADReplicationConnection "5f98e288-19e0-47a0-9677-57f05ed54f6b" -ReplicationSchedule $Schedule.`

For more information on the **ActiveDirectorySchedule** class, see [ActiveDirectorySchedule Class](https://go.microsoft.com/fwlink/?LinkId=223933) on the Microsoft Developer Network.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADReplicationConnection

A connection object is received by the *Identity* parameter.

A connection object that was retrieved by using the Get-ADReplicationConnection cmdlet and then modified is received by the *Instance* parameter.

## OUTPUTS

### None or SambaAD.Management.ADReplicationConnection

## NOTES

## RELATED LINKS

- Get-ADReplicationConnection
