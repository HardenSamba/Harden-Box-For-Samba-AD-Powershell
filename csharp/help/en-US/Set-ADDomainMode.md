---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADDomainMode.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-addomainmode
---

# Set-ADDomainMode

## SYNOPSIS

Sets the domain mode for an Active Directory domain.

## DESCRIPTION

The `Set-ADDomainMode` cmdlet sets the domain mode for a domain. You specify the domain mode by
setting the **DomainMode** parameter.

The **Identity** parameter specifies the Active Directory domain to modify. You can identify a
domain by its distinguished name, GUID, security identifier (SID), DNS domain name, or NetBIOS
name. You can also set the **Identity** parameter to a domain object variable such as
`$<localADDomainObject>`, or you can pass a domain object through the pipeline to the **Identity**
parameter. For example, you can use the `Get-ADDomain` cmdlet to retrieve a domain object and then
pass the object through the pipeline operator to the `Set-ADDomainMode` cmdlet.

The `Set-ADDomainMode` cmdlet always prompts for permission unless you specify **Confirm:$False**.

## EXAMPLES

### Example 1: Raise the domain mode of a domain to Windows2016Domain

```powershell
Set-ADDomainMode -Identity user01.com -DomainMode Windows2016Domain -Server dc1.user01.com
```

This command sets the **DomainMode** property of the `user01.com` domain to `Windows2016Domain`.
SambaAD raises the level as `samba-tool domain level raise` does: the level must be above the current one, and at most that of every domain controller; a level is never lowered, and only the levels of Windows Server 2003 to 2016 can be set.

### Example 2: Raise the domain mode on the PDC emulator

```powershell
$Domain = Get-ADDomain -Server dc1.fabrikam.com
Set-ADDomainMode -Identity $Domain -Server $Domain.PDCEmulator -DomainMode Windows2016Domain
```

This example sets the **DomainMode** of the domain of dc1.fabrikam.com to Windows2016Domain.
The set operation targets the domain controller that holds the PDC emulator role, which **Get-ADDomain** gives.

## PARAMETERS

### -DomainMode

Specifies the domain functional level of the first domain in the creation of a new forest.
Supported values for this parameter can be either a valid integer or a corresponding enumerated
string value. For example, to set the domain mode level to Windows Server 2008 R2, you can specify
either a value of **4** or **Windows2008R2Domain**.

The following are the currently supported values:

- Windows Server 2000: **0** or **Windows2000Domain**
- Windows Server 2003 Interim Domain: **1** or **Windows2003InterimDomain**
- Windows Server 2003: **2** or **Windows2003Domain**
- Windows Server 2008: **3** or **Windows2008Domain**
- Windows Server 2008 R2: **4** or **Windows2008R2Domain**
- Windows Server 2012: **5** or **Windows2012Domain**
- Windows Server 2012 R2: **6** or **Windows2012R2Domain**
- Windows Server 2016: **7** or **WinThreshold**
- Windows Server 2025: **10** or **Windows2025Domain**

The domain functional level cannot be lower than the forest functional level, but it can be higher.
The functional level can be increased, and also decreased as long as no feature that requires that
functional level is in use, such as the Active Directory Recycle Bin. The default is automatically
computed and set.

### -Identity

Specifies an Active Directory domain object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. All values are for the domainDNS object that represents the domain. The acceptable
values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A DNS domain name
- A NetBIOS domain name

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a
domain object instance.

### -PassThru

Returns an object representing the item with which you are working. By default, this cmdlet does
not generate any output.

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADDomain

A domain object is received by the **Identity** parameter.

## OUTPUTS

### None or SambaAD.Management.ADDomain

This cmdlet returns the modified domain object when the **PassThru** parameter is specified. By
default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.
- This cmdlet does not work when connected to Global Catalog port.

## RELATED LINKS

- Get-ADDomain
