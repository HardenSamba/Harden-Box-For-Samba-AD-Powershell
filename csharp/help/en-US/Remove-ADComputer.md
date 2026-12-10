---
source: docset/winserver2025-ps/ActiveDirectory/Remove-ADComputer.md
online: https://learn.microsoft.com/powershell/module/activedirectory/remove-adcomputer
---

# Remove-ADComputer

## SYNOPSIS

Removes an Active Directory computer.

## DESCRIPTION

The **Remove-ADComputer** cmdlet removes an Active Directory computer.

The *Identity* parameter specifies the Active Directory computer to remove.
You can identify a computer by its distinguished name, GUID, security identifier (SID), or Security Accounts Manager (SAM) account name.
You can also set the *Identity* parameter to a computer object variable, such as `$<localComputerobject>`, or you can pass a computer object through the pipeline to the *Identity* parameter.
For example, you can use the **Get-ADComputer** cmdlet to retrieve a computer object and then pass the object through the pipeline to the Remove-ADComputer cmdlet.

## EXAMPLES

### Example 1: Remove a specified computer from Active Directory

```powershell
Remove-ADComputer -Identity "USER04-SRV4" -Server dc1.fabrikam.com
```

This command removes a specified computer from Active Directory.

### Example 2: Remove all computers from a specified location using a filter

```powershell
Get-ADComputer -Filter 'Location -eq "NA/HQ/Building A"' -Server dc1.fabrikam.com | Remove-ADComputer -Server dc1.fabrikam.com
```

```output
Confirm
Are you sure you want to perform this action? Performing operation "Remove" on Target "CN=LabServer-01,CN=Computers,DC=Fabrikam,DC=com".
[Y] Yes  [A] Yes to All  [N] No  [L] No to All  [S] Suspend  [?] Help (default is "Y"): a
```

This command removes all computers in the location specified by using the *Filter* parameter.

### Example 3: Remove all computers from a specified location using a filter

```powershell
Get-ADComputer -Filter 'Location -eq "NA/HQ/Building A"' -Server dc1.fabrikam.com | Remove-ADComputer -Confirm:$False -Server dc1.fabrikam.com
```

This command removes all computers from the location specified by using the *Filter* parameter.
The command does not prompt you for confirmation.

### Example 4: Remove a computer and all leaf objects that are located under a specified directory

```powershell
Get-ADComputer -Identity "USER01-SRV4" -Server dc1.fabrikam.com | Remove-ADObject -Recursive -Server dc1.fabrikam.com
```

This command removes a computer and all leaf objects that are located underneath it in the directory.
Note that only a few computer objects create child objects, such as servers running the Clustering service.
This example can be useful for removing those objects and any child objects owned by and associated with them.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory computer object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A Security Accounts Manager account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If the identifier given is a distinguished name, the partition to search is computed from that distinguished name.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a computer object instance.

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### None or SambaAD.Management.ADComputer

A computer object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

* This cmdlet does not work with a read-only domain controller.
* By default, this cmdlet has the *Confirm* parameter set, which prompts you to confirm before a removal of the specified object type can occur. To bypass prompting for confirmation before removal, you can specify `-Confirm:$False` when using this cmdlet.

## RELATED LINKS

- Add-ADComputerServiceAccount
- Get-ADComputer
- Get-ADComputerServiceAccount
- New-ADComputer
- Remove-ADComputerServiceAccount
- Set-ADComputer
