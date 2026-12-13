---
source: docset/winserver2025-ps/ActiveDirectory/Disable-ADOptionalFeature.md
online: https://learn.microsoft.com/powershell/module/activedirectory/disable-adoptionalfeature
---

# Disable-ADOptionalFeature

## SYNOPSIS

Disables an Active Directory optional feature.

## DESCRIPTION

The `Disable-ADOptionalFeature` disables an Active Directory optional feature that is associated
with a particular domain mode or forest mode.

The **Identity** parameter specifies the Active Directory optional feature that you want to disable.
You can identify an optional feature by its distinguished name, feature GUID, or object GUID. You
can also set the parameter to an optional feature object variable, such as
`$<localOptionalFeatureObject>` or you can pass an optional feature object through the pipeline to
the **Identity** parameter. For example, you can use the `Get-ADOptionalFeature` cmdlet to retrieve
an optional feature object and then pass the object through the pipeline to the
`Disable-ADOptionalFeature` cmdlet.

The **Scope** parameter specifies the scope at which the optional feature is disabled.

The **Target** parameter specifies the domain or forest on which the optional feature is disabled.
You can identify the domain or forest by its fully-qualified domain name (FQDN), NetBIOS name, or
the distinguished name of the domain naming context.

## EXAMPLES

### Example 1: Disable an optional feature

```powershell
Disable-ADOptionalFeature -Identity 'Recycle Bin Feature' -Scope ForestOrConfigurationSet -Target 'fabrikam.com' -Server dc1.fabrikam.com
```

This command asks to disable the Recycle Bin in the forest fabrikam.com.

The Recycle Bin cannot be disabled once enabled, so the domain controller refuses, and the cmdlet
stops with the error it answers. SambaAD sends the **ChangeOptionalFeature** request of the Active
Directory Web Services with **Enable** set to false; samba-adws refuses to disable any feature.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory optional feature object by providing one of the following values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- FQDN
- Feature GUID (**featureGUID**)
- Object GUID (**objectGUID**)

The cmdlet searches the default naming context or partition to find the object. If two or more
objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to an
optional feature object instance.

SambaAD: a GUID is looked for both as the **objectGUID** of the feature's object and as its
**msDS-OptionalFeatureGUID**. The name of the feature, such as `Recycle Bin Feature`, names it too.

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet does not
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
- Distinguished name of the domain naming context

The following example shows how to set this parameter to a domain naming context.

`-Target "DC=corp,DC=Fabrikam,DC=com"`

SambaAD: for the forest, the name is that of the forest root domain, and its distinguished name is
accepted too; the scope is the partitions container. For a domain, the domain must be held by the
domain controller that **Server** names.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADOptionalFeature

An optional feature object is received by the **Identity** parameter.

## OUTPUTS

### None

## NOTES

- This cmdlet doesn't work with a read-only domain controller.

## RELATED LINKS

- Enable-ADOptionalFeature
- Get-ADOptionalFeature
