---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADGroupMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adgroupmember
---

# Get-ADGroupMember

## SYNOPSIS

Gets the members of an Active Directory group.

## DESCRIPTION

The **Get-ADGroupMember** cmdlet gets the members of an Active Directory group.
Members can be users, groups, and computers.

The *Identity* parameter specifies the Active Directory group to access.
You can identify a group by its distinguished name, GUID, security identifier, or Security Account Manager (SAM) account name.
You can also specify the group by passing a group object through the pipeline.
For example, you can use the **Get-ADGroup** cmdlet to get a group object and then pass the object through the pipeline to the Get-ADGroupMember cmdlet.

If the *Recursive* parameter is specified, the cmdlet gets all members in the hierarchy of the group that do not contain child objects.
For example, if the group SaraDavisReports contains the user KarenToh and the group JohnSmithReports, and JohnSmithReports contains the user JoshPollock, then the cmdlet returns KarenToh and JoshPollock.

## EXAMPLES

### Example 1: Get all members of a group

```powershell
Get-ADGroupMember -Server dc1.fabrikam.com
```

```output
cmdlet Get-ADGroupMember at command pipeline position 1
Supply values for the following parameters: (Type !? for Help.)
Identity: Administrators

distinguishedName : CN=Domain Admins,CN=Users,DC=Fabrikam,DC=com
name              : Domain Admins
objectClass       : group
objectGUID        : 5ccc6037-c2c9-42be-8e92-c8f98afd0011
SamAccountName    : Domain Admins
SID               : S-1-5-21-41432690-3719764436-1984117282-512

distinguishedName : CN=Enterprise Admins,CN=Users,DC=Fabrikam,DC=com
name              : Enterprise Admins
objectClass       : group
objectGUID        : 0215b0a5-aea1-40da-b598-720efe930ddf
SamAccountName    : Enterprise Admins
SID               : S-1-5-21-41432690-3719764436-1984117282-519

distinguishedName : CN=LabAdmin,CN=Users,DC=Fabrikam,DC=com
name              : LabAdmin
objectClass       : user
objectGUID        : ab7c269d-aec5-4fcc-aebe-6cd1a2e6cd53
SamAccountName    : LabAdmin
SID               : S-1-5-21-41432690-3719764436-1984117282-1000

distinguishedName : CN=Administrator,CN=Users,DC=Fabrikam,DC=com
name              : Administrator
objectClass       : user
objectGUID        : 994f46e6-c62c-483f-a6cf-124197b6a959
SamAccountName    : Administrator
SID               : S-1-5-21-41432690-3719764436-1984117282-500
```

This command gets all the members of the Administrators group.

### Example 2: Get all group members of all domain local groups

```powershell
Get-ADGroup -Filter "GroupScope -eq 'DomainLocal'" -SearchBase "OU=AccountDeptOU,DC=Fabrikam,DC=com" -Server dc1.fabrikam.com | Get-ADGroupMember -Server dc1.fabrikam.com
```

```output
distinguishedName : CN=SanjayPatel,OU=AccountDeptOU,DC=Fabrikam,DC=com
name              : SanjayPatel
objectClass       : user
objectGUID        : d671de28-6e40-42a7-b32c-63d336de296d
SamAccountName    : SanjayPatel
SID               : S-1-5-21-41432690-3719764436-1984117282-1142
```

This command gets the members of all the domain local groups under the organizational unit OU=AccountDeptOU,DC=Fabrikam,DC=com.

### Example 3: Get all Administrators group members

```powershell
Get-ADGroupMember -Identity Administrators -Server dc1.fabrikam.com
```

```output
distinguishedName : CN=Domain Admins,CN=Users,DC=Fabrikam,DC=com
name              : Domain Admins
objectClass       : group
objectGUID        : 5ccc6037-c2c9-42be-8e92-c8f98afd0011
SamAccountName    : Domain Admins
SID               : S-1-5-21-41432690-3719764436-1984117282-512

distinguishedName : CN=Enterprise Admins,CN=Users,DC=Fabrikam,DC=com
name              : Enterprise Admins
objectClass       : group
objectGUID        : 0215b0a5-aea1-40da-b598-720efe930ddf
SamAccountName    : Enterprise Admins
SID               : S-1-5-21-41432690-3719764436-1984117282-519

distinguishedName : CN=LabAdmin,CN=Users,DC=Fabrikam,DC=com
name              : LabAdmin
objectClass       : user
objectGUID        : ab7c269d-aec5-4fcc-aebe-6cd1a2e6cd53
SamAccountName    : LabAdmin
SID               : S-1-5-21-41432690-3719764436-1984117282-1000

distinguishedName : CN=Administrator,CN=Users,DC=Fabrikam,DC=com
name              : Administrator
objectClass       : user
objectGUID        : 994f46e6-c62c-483f-a6cf-124197b6a959
SamAccountName    : Administrator
SID               : S-1-5-21-41432690-3719764436-1984117282-500
```

This command gets all the group members of the Administrators group.

### Example 4: Get members of a group including the members of child groups

```powershell
Get-ADGroupMember -Identity "Enterprise Admins" -Recursive -Server dc1.fabrikam.com
```

```output
distinguishedName : CN=Administrator,CN=Users,DC=Fabrikam,DC=com
name              : Administrator
objectClass       : user
objectGUID        : 994f46e6-c62c-483f-a6cf-124197b6a959
SamAccountName    : Administrator
SID               : S-1-5-21-41432690-3719764436-1984117282-500

distinguishedName : CN=Sagiv Hadaya,CN=Users,DC=Fabrikam,DC=com
name              : Sagiv Hadaya
objectClass       : user
objectGUID        : 64706230-f179-4fe4-b8c9-f0d334e66ab1
SamAccountName    : SHadaya
SID               : S-1-5-21-41432690-3719764436-1984117282-1158
```

This command gets all the members of the Enterprise Admins group including the members of any child groups.

## PARAMETERS

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A Security Account Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -Recursive

Specifies that the cmdlet get all members in the hierarchy of a group that do not contain child objects.

If the specified group does not have any members, then nothing is returned.

## INPUTS

### None or SambaAD.Management.ADGroup

A group object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADPrincipal

Returns one or more principal objects that represent users, computers or groups that are members of the specified group.

## NOTES

* This cmdlet does not work when a group has members located in a different forest, and the forest does not have Active Directory Web Service running.

## RELATED LINKS

- Add-ADGroupMember
- Add-ADPrincipalGroupMembership
- Get-ADGroup
- Get-ADPrincipalGroupMembership
- Remove-ADGroupMember
- Remove-ADPrincipalGroupMembership
