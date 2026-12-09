---
source: docset/winserver2025-ps/ActiveDirectory/Rename-ADObject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/rename-adobject
---

# Rename-ADObject

## SYNOPSIS

Changes the name of an Active Directory object.

## DESCRIPTION

The **Rename-ADObject** cmdlet renames an Active Directory object.
This cmdlet sets the **Name** property of an Active Directory object that has a Lightweight Directory Access Protocol (LDAP) display name (**ldapDisplayName**) of name.
To modify the given name, surname, and other name of a user, use the Set-ADUser cmdlet.
To modify the Security Account Manager (SAM) account name of a user, computer, or group, use the Set-ADUser, Set-ADComputer, or Set-ADGroup cmdlet.

The *Identity* parameter specifies the object to rename.
You can identify an object or container by its distinguished name or GUID.
You can also set the *Identity* parameter to an object variable such as `$<localObject>`, or you can pass an object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADObject** cmdlet to get an object and then pass the object through the pipeline to the Rename-ADObject cmdlet.
You can also use the **Get-ADGroup**, **Get-ADUser**, **Get-ADComputer**, **Get-ADServiceAccount**, **Get-ADOrganizationalUnit**, and **Get-ADFineGrainedPasswordPolicy** cmdlets to get an object that you can pass through the pipeline to this cmdlet.

The *NewName* parameter defines the new name for the object and must be specified.

## EXAMPLES

### Example 1: Rename a site

```powershell
Rename-ADObject -Identity "CN=HQ,CN=Sites,CN=Configuration,DC=FABRIKAM,DC=COM" -NewName "UnitedKingdomHQ" -Server dc1.fabrikam.com
```

This command renames the name of an existing site HQ to the new name UnitedKingdomHQ.
If the distinguished name is provided in the *Identity* parameter, then the *Partition* parameter is not required.

### Example 2: Rename an object

```powershell
Rename-ADObject -Identity "4777c8e8-cd29-4699-91e8-c507705a0966" -NewName "AmsterdamHQ" -Partition "CN=Configuration,DC=FABRIKAM,DC=COM" -Server dc1.fabrikam.com
```

This command renames the object with the GUID 4777c8e8-cd29-4699-91e8-c507705a0966 to AmsterdamHQ.
The *Partition* parameter is required because the naming context of the site object is not known from the GUID specified by the *Identity* parameter.

### Example 3: Rename an object by distinguished name

```powershell
Rename-ADObject -Identity "OU=ManagedGroups,OU=Managed,DC=Fabrikam,DC=Com" -NewName "Groups" -Server dc1.fabrikam.com
```

This command renames the object with the distinguished name OU=ManagedGroups,OU=Managed,DC=Fabrikam,DC=Com to Groups.

### Example 4: Rename an object by GUID

```powershell
Rename-ADObject -Identity "4777c8e8-cd29-4699-91e8-c507705a0966" -NewName "DavidChew" -Server dc1.fabrikam.com
```

This command renames the object with GUID 4777c8e8-cd29-4699-91e8-c507705a0966 to DavidChew.
The *Partition* parameter is not specified because the object is in the default naming context of the domain.

## PARAMETERS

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

Derived types, such as the following, are also accepted:

- **SambaAD.Management.ADGroup**
- **SambaAD.Management.ADUser**
- **SambaAD.Management.ADComputer**
- **SambaAD.Management.ADServiceAccount**
- **SambaAD.Management.ADFineGrainedPasswordPolicy**
- **SambaAD.Management.ADDomain**

### -NewName

Specifies the new name of the object.
This parameter sets the Name property of the Active Directory object.
The LDAP display name (**ldapDisplayName**) of this property is name.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADObject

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
- Move-ADObject
- New-ADObject
- Remove-ADObject
- Restore-ADObject
- Set-ADObject
