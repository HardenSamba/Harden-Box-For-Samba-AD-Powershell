---
source: docset/winserver2025-ps/ActiveDirectory/Undo-ADServiceAccountMigration.md
online: https://learn.microsoft.com/powershell/module/activedirectory/undo-adserviceaccountMigration
---

# Undo-ADServiceAccountMigration

## SYNOPSIS

Reverts the previous migration phase of a migration to an delegated managed service account. If the
migration process is currently in the start phase, the accounts will be unlinked from each other.
If the migration is in the completed phase, it'll return back to the state in the start phase.

## DESCRIPTION

The `Undo-ADServiceAccountMigration` cmdlet will undo the previous step of the migration process of
superseding a normal user account specified by the distinguished name string provided in the
**SupersededAccount** parameter to the delegated managed service account provided in the
**identity** parameter. They must've been previously linked via the
`Start-ADServiceAccountMigration` cmdlet.

The **Identity** parameter specifies the delegated managed service account to use. You can identify
a managed service account by its distinguished name, GUID, security identifier (SID), or Security
Account Manager (SAM) account name.

The **SupersededAccount** parameter specifies the user account that's linked to the delegated
managed service account. The superseded account must be identified by its distinguished name.

## EXAMPLES

### Example 1: What the cmdlet does against a Samba domain controller

```powershell
try {
    Undo-ADServiceAccountMigration -Identity 'delegatedSvc1' -SupersededAccount 'CN=User1,OU=Accounts,DC=fabrikam,DC=com' -Server dc1.fabrikam.com
} catch [SambaAD.Management.ADNotSupportedException] {
    $_.Exception.Message
}
```

```output
Undo-ADServiceAccountMigration cannot be carried out against a Samba domain controller: delegated managed service accounts are absent from the Samba schema.
```

A Samba domain controller cannot back **Undo-ADServiceAccountMigration**, because delegated managed service accounts are absent from the Samba schema. The call stops with the terminating error `ADNotSupportedException`, category NotImplemented, and changes nothing. Microsoft's documentation of the cmdlet, the first related link, shows what it does against a Windows domain controller.

## PARAMETERS

### -Identity

Specifies an Active Directory account object by providing one of the following property values.
The identifier in parentheses is the LDAP display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A security identifier (objectSid)
- A SAM account name (sAMAccountName)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

### -SupersededAccount

Specifies the user account that you want to be migrated to a delegated managed service account. The
account must be specified by it's distinguished name.

## INPUTS

### SambaAD.Management.ADServiceAccount

A delegated managed service account object is received by the **Identity** parameter.

## OUTPUTS

## NOTES

- This cmdlet doesn't work with a read-only domain controller.
- This cmdlet requires that you create a Microsoft Group Key Distribution Service (GKDS) root key
  first to begin using group managed service accounts in your Active Directory deployment. For more
  information on how to create the GKDS root key using Windows PowerShell, see
  [Create the Key Distribution Services KDS Root Key](https://go.microsoft.com/fwlink/?LinkId=253584).

## RELATED LINKS

- Complete-ADServiceAccountMigration
- Reset-ADServiceAccountMigration
- Start-ADServiceAccountMigration
- Get-ADServiceAccount
- New-ADServiceAccount
- Set-ADServiceAccount
