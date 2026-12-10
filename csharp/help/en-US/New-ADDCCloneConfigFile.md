---
source: docset/winserver2025-ps/ActiveDirectory/New-ADDCCloneConfigFile.md
online: https://learn.microsoft.com/powershell/module/activedirectory/new-addccloneconfigfile
---

# New-ADDCCloneConfigFile

## SYNOPSIS

Performs prerequisite checks for cloning a domain controller and generates a clone configuration file if all checks succeed.

## DESCRIPTION

The **New-ADDCCloneConfigFile** cmdlet performs prerequisite checks for cloning a domain controller when run locally on the domain controller being prepared for cloning.
This cmdlet generates a clone configuration file, DCCloneConfig.xml, at an appropriate location, if all prerequisite checks succeed.

There are two modes of operation for this cmdlet, depending on where it is executed.
When run on the domain controller that is being prepared for cloning, it will run the following pre-requisite checks to make sure this domain controller is adequately prepared for cloning:

- Is the PDC emulator FSMO role hosted on a domain controller running Windows Server 2012?
- Is this computer authorized for domain controller cloning (i.e.
is the computer a member of the Cloneable Domain Controllers group)?
- Are all program and services listed in the output of the Get-ADDCCloningExcludedApplicationList cmdlet captured in CustomDCCloneAllowList.xml?

If these pre-requisite checks all pass, the **New-ADDCCloneConfigFile** cmdlet will generate a DCCloneConfig.xml file at a suitable location based on the parameter values supplied.
This cmdlet can also be run from a client, with Remote Server Administration Tools, and used to generate a DCCloneConfig.xml against offline media of the domain controller being cloned; however, none of the pre-requisite checks is performed in this usage mode.
This usage is intended to generate DCCloneConfig.xml files with specific configuration values for each clone on copies of the offline media.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    New-ADDCCloneConfigFile -CloneComputerName 'DC2' -SiteName 'Default-First-Site-Name' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
New-ADDCCloneConfigFile cannot be carried out against a Samba domain controller: cloning a domain controller is a Windows Server virtualization feature.
```

A Samba domain controller cannot back **New-ADDCCloneConfigFile**, because cloning a domain controller is a Windows Server virtualization feature. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. A Samba domain controller is added to the domain with `samba-tool domain join` instead of being cloned. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -AlternateWINSServer

Specifies the name of the alternate Windows Internet Naming Service (WINS) server for the cloned domain controller to use if the preferred WINS Server is not available.

### -CloneComputerName

Specifies the computer name for the cloned domain controller.
If this parameter is not specified as a unique name within the enterprise of 15 characters or less, the following formula is used to programmatically generate a name:

- The first eight characters of the source domain controller computer name.
For instance, a source computer name of SourceComputer is truncated to a prefix string of SourceCo.
- A unique naming suffix of the format **-CL**nnnn is appended to the prefix string where nnnn is the next available value from 0001-9999 that the primary domain controller (PDC) determines is not currently in use.
For example, if 0047 is the next available number within the allowed range, using the above source computer prefix of SourceCo the derived name to use for the clone computer will be SourceCo-CL0047.

### -IPv4Address

Specifies the Internet Protocol version 4 (IPv4) address to be assigned to the cloned domain controller.

### -IPv4DefaultGateway

Specifies the Internet Protocol version 4 (IPv4) address for the default gateway to be used by the cloned domain controller.

### -IPv4DNSResolver

Specifies the Internet Protocol version 4 (IPv4) address for the DNS server to be used by the cloned domain controller to resolve names.
A maximum of four string values can be provided.

### -IPv4SubnetMask

Specifies the Internet Protocol version 4 (IPv4) subnet mask to use for the subnet where the cloned domain controller is to be located.

### -IPv6DNSResolver

Specifies the Internet Protocol version 6 (IPv6) address for the DNS server to be used by the cloned domain controller to resolve names.

### -Offline

Indicates whether the cmdlet is being run against an offline media or on the domain controller being prepared for cloning.

### -Path

Specifies the folder path to use when writing the clone configuration file.
If the cmdlet is run and all prerequisite checks succeed, a DCCloneConfig.xml file will be written and appear in this location as output.
The *Path* parameter is optional when running the cmdlet on the domain controller being prepared for cloning.
In this case, the default location of the DIT folder will be used and this parameter does not need to be specified.
When running the **New-ADCCLoneConfigFile** cmdlet in offline mode (i.e.
when the *Offline* parameter is specified), however, the *Path* parameter is required.

### -PreferredWINSServer

Specifies the name of the primary Windows Internet Naming Service (WINS) server to use as the preferred WINS Server for the cloned domain controller.

### -SiteName

Specifies the name of the Active Directory site in which to place the cloned domain controller.

### -Static

Indicates whether the TCP/IP configuration specified for the cloned domain controller is static or dynamic IP configuration.

## INPUTS

### None

## OUTPUTS

### None

## NOTES

## RELATED LINKS

- Get-ADDCCloningExcludedApplicationList
