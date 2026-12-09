---
source: docset/winserver2025-ps/ActiveDirectory/Test-ADServiceAccount.md
online: https://learn.microsoft.com/powershell/module/activedirectory/test-adserviceaccount
---

# Test-ADServiceAccount

## SYNOPSIS

Tests a managed service account from a computer.

## DESCRIPTION

The **Test-ADServiceAccount** cmdlet tests a managed service account (MSA) from a local computer.

the *Identity* parameter specifies the Active Directory MSA account to test.
You can identify a MSA by its distinguished name (DN), GUID, security identifier (SID), or Security Account Manager (SAM) account name.
You can also set the parameter to a MSA object variable, such as `$<localMSA>` or pass a MSA object through the pipeline to the *Identity* parameter.
For example, you can use the Get-ADServiceAccount to get a MSA object and then pass that object through the pipeline to the **Test-ADServiceAccount** cmdlet.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Test-ADServiceAccount -Identity 'SQL-HR-svc-01' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Test-ADServiceAccount cannot be carried out against a Samba domain controller: it tests the local Windows computer's LSA.
```

A Samba domain controller cannot back **Test-ADServiceAccount**, because it tests the local Windows computer's LSA. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Identity

Specifies an Active Directory managed service account object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

## INPUTS

### None or SambaAD.Management.ADServiceAccount

A managed service account object is received by the *Identity* parameter.

## OUTPUTS

### None

## NOTES

## RELATED LINKS

- Get-ADServiceAccount
- Install-ADServiceAccount
- New-ADServiceAccount
- Remove-ADServiceAccount
- Set-ADServiceAccount
- Uninstall-ADServiceAccount
