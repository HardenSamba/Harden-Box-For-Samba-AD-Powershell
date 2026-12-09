---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADForest.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adforest
---

# Get-ADForest

## SYNOPSIS

Gets an Active Directory forest.

## DESCRIPTION

The **Get-ADForest** cmdlet gets the specified Active Directory forest.
You can specify the forest by setting the *Identity* or *Current* parameters.

The *Identity* parameter specifies the Active Directory forest to get.
You can identify a forest by its fully qualified domain name (FQDN), DNS host name, or NetBIOS name.
You can also set the parameter to a forest object variable, such as `$<localForestObject>`, or you can pass a forest object through the pipeline to the *Identity* parameter.

To get the forest of the local computer or current logged on user, set the *Current* parameter to LocalComputer or LoggedOnUser.
When you set the *Current*parameter, you do not need to set the *Identity* parameter.

When the *Current* parameter is set to LocalComputer or LoggedOnUser, the cmdlet uses the *Server* and *Credential* parameter values to determine the domain and the credentials to use to identify the domain of the forest according to the following rules:

- If both the *Server* and *Credential* parameters are not specified:

The domain is set to the domain of the LocalComputer or LoggedOnUser and a server is located in this domain.
The credentials of the current logged on user are used to get the domain.

- If the *Server* parameter is specified and the *Credential* parameter is not specified:

The domain is set to the domain of the specified server and the cmdlet checks to make sure that the server is in the domain of the LocalComputer or LoggedOnUser.
Then the credentials of the current logged on user are used to get the domain.
An error is returned when the server is not in the domain of the LocalComputer or LoggedOnUser.

- If the *Server* parameter is not specified and the *Credential* parameter is specified:

The domain is set to the domain of the LocalComputer or LoggedOnUser and a server is located in this domain.
Then the credentials specified by the *Credential* parameter are used to get the domain.

- If the *Server* and *Credential* parameters are specified:

The domain is set to the domain of the specified server and the cmdlet checks to make sure that the server is in the domain of the LocalComputer or LoggedOnUser.
Then the credentials specified by the *Credential* parameter are used to get the domain.
An error is returned when the server is not in the domain of the LocalComputer or LoggedOnUser.

## EXAMPLES

### Example 1: Get information for a domain forest

```powershell
Get-ADForest -Identity Fabrikam.com -Server dc1.fabrikam.com
```

This command gets information for the Fabrikam.com forest.

### Example 2: Get information for a local computer forest

```powershell
Get-ADForest -Current LocalComputer -Server dc1.fabrikam.com
```

This command gets the information for the current local computer's forest. SambaAD reads the forest of the domain controller that *Server* names, whatever *Current* says.

### Example 3: Get information for the current user's forest

```powershell
Get-ADForest -Current LoggedOnUser -Server dc1.fabrikam.com
```

This command gets the forest information of the currently logged on user. SambaAD reads the forest of the domain controller that *Server* names, whatever *Current* says.

### Example 4: Get information for the forest of a domain controller

```powershell
Get-ADForest -Server dc1.fabrikam.com
```

```output
ApplicationPartitions  : {DC=ForestDnsZones,DC=Fabrikam,DC=com, DC=DomainDnsZones,DC=Fabrikam,DC=com}
CrossForestReferences  : {CN=northwind,CN=Partitions,CN=Configuration,DC=Fabrikam,DC=com}
DomainNamingMaster     : Fabrikam-DC1.Fabrikam.com
Domains                : {Fabrikam.com}
ForestMode             : Windows2003Forest
GlobalCatalogs         : {Fabrikam-DC1.Fabrikam.com, CSD2722780.Fabrikam.com}
Name                   : Fabrikam.com
PartitionsContainer    : CN=Partitions,CN=Configuration,DC=Fabrikam,DC=com
RootDomain             : Fabrikam.com
SchemaMaster           : Fabrikam-DC1.Fabrikam.com
Sites                  : {Default-First-Site-Name, UnitedKingdomHQ, BO3, RODC-Site-Name}
SPNSuffixes            : {}
UPNSuffixes            : {}
```

This command gets the forest information of the domain controller dc1.fabrikam.com.

### Example 5: Get the global catalogs of a forest

```powershell
(Get-ADForest -Server dc1.fabrikam.com).GlobalCatalogs
```

This command gets the host names of the global catalog servers of the forest.

## PARAMETERS

### -Current

Specifies whether to return the domain of the local computer or the current logged on user.
The acceptable values for this parameter are:

- LocalComputer or 0
- LoggedOnUser  or 1

SambaAD: this parameter is accepted and has no effect: the cmdlet reads the forest of the domain controller that *Server* names, since the module does not look up the domain of the logged-on user or of the local computer.

### -Identity

Specifies an Active Directory forest object by providing one of the following attribute values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A fully qualified domain name
- A GUID (objectGUID)
- A DNS host name
- A NetBIOS name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a forest object instance.

## INPUTS

### None or SambaAD.Management.ADForest

A forest object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADForest

Returns one or more forest objects.

This cmdlet returns all of the properties of the forest.
To view all of the properties for an **ADForest** object, use the following command and replace \<forest\> with a forest identifier such as a DNS host name.

`Get-ADForest`\<forest\>`| Get-Member`

## NOTES

## RELATED LINKS

- Set-ADForest
