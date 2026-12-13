---
source: docset/winserver2025-ps/ActiveDirectory/Enable-ADOptionalFeature.md
online: https://learn.microsoft.com/powershell/module/activedirectory/enable-adoptionalfeature
---

# Enable-ADOptionalFeature

## SYNOPSIS

Enables an Active Directory optional feature.

## DESCRIPTION

The `Enable-ADOptionalFeature` cmdlet enables an Active Directory optional feature that is
associated with a particular domain mode or forest mode. Active Directory optional features that
depend on a specified domain mode or forest mode must be explicitly enabled after the domain mode or
forest mode is set.

The **Identity** parameter specifies the Active Directory optional feature that you want to enable.
You can identify an optional feature by its distinguished name, feature GUID, or object GUID. You
can also set the parameter to an optional feature object variable, such as
`$<localOptionalFeatureObject>` or you can pass an optional feature object through the pipeline to
the **Identity** parameter. For example, you can use the `Get-ADOptionalFeature` cmdlet to retrieve
an optional feature object and then pass the object through the pipeline to the
`Enable-ADOptionalFeature` cmdlet.

The **Scope** parameter specifies the scope at which the optional feature is enabled.

The **Target** parameter specifies the domain or forest on which the optional feature is enabled.
You can identify the domain or forest by its fully-qualified domain name (FQDN), NetBIOS name, or
distinguished name of the domain naming context.

## EXAMPLES

### Example 1: Enable the Recycle Bin in a forest

```powershell
Enable-ADOptionalFeature -Identity 'Recycle Bin Feature' -Scope ForestOrConfigurationSet -Target 'fabrikam.com' -Server dc1.fabrikam.com
```

This command enables the Recycle Bin in the forest fabrikam.com. The feature cannot be disabled
once enabled: the cmdlet warns, and asks for confirmation unless *Confirm* is `$false`.

SambaAD sends the **ChangeOptionalFeature** request of the Active Directory Web Services, which
samba-adws turns into the rootDSE change **enableOptionalFeature**, with the distinguished name of
the partitions container and the feature GUID 766ddcd8-acd0-445e-f3b9-a7f9b6744f2a. A stock Samba
domain controller refuses it, *rootdse: Insufficient rights for enableoptionalfeature*, whoever
asks; the HardenSamba Samba build enables it with `harden:recycle bin = yes` in `smb.conf`, set on
every domain controller of the forest first. samba-adws up to 1.0.7 writes
**msDS-EnabledFeature** instead, which every domain controller refuses.

### Example 2: Enable a feature read with Get-ADOptionalFeature, without a prompt

```powershell
Get-ADOptionalFeature -Identity 'Recycle Bin Feature' -Server dc1.fabrikam.com |
    Enable-ADOptionalFeature -Scope ForestOrConfigurationSet -Target 'fabrikam.com' -Confirm:$false -PassThru -Server dc1.fabrikam.com
```

This command passes the Recycle Bin feature through the pipeline, enables it without asking for
confirmation, and returns the feature, whose **EnabledScopes** then lists the partitions container.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

This cmdlet asks for confirmation by default; `-Confirm:$false` enables the feature without asking.

### -Identity

Specifies an Active Directory optional feature object by providing one of the following values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A FQDN
- A feature GUID (**featureGUID**)
- An object GUID (**objectGUID**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
optional feature object instance.

SambaAD: a GUID is looked for both as the **objectGUID** of the feature's object and as its
**msDS-OptionalFeatureGUID**. The name of the feature, such as `Recycle Bin Feature`, names it too.

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -Scope

Specifies the scope at which the feature is enabled or disabled. The acceptable values for this
parameter are:

- `Domain` or `0`
- `Forest` or `1`

### -Target

Specifies the domain or forest in which to modify the optional feature. You can identify the target
domain or forest by providing one of the following values:

- FQDN of the forest or domain
- NetBIOS name of the forest or domain

When **Scope** is set to `Domain`, you can use the following value:

- Distinguished name of the domain naming context

SambaAD: for the forest, the name is that of the forest root domain, and its distinguished name is
accepted too; the scope written is the partitions container. For a domain, the domain must be held
by the domain controller that **Server** names.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADOptionalFeature

An optional feature object is received by the **Identity** parameter.

## OUTPUTS

### None

## NOTES

- This cmdlet doesn't work with a read-only domain controller.
- SambaAD checks before it sends anything that the feature applies to the scope given
  (**msDS-OptionalFeatureFlags**), that the forest, and for a domain the domain, is at the
  functional level the feature requires, and that it is not enabled there already.
- Recycle Bin Feature: Once the Active Directory Recycle Bin is enabled, all objects deleted before
  the Active Directory Recycle Bin was enabled (tombstone objects) become recycled objects. They are
  no longer visible in the Deleted Objects container and they cannot be recovered using Active
  Directory Recycle Bin. The only way to restore these objects is through an authoritative restore
  from an AD DS backup taken before the Active Directory Recycle Bin was enabled.

## RELATED LINKS

- Disable-ADOptionalFeature
- Get-ADOptionalFeature
