---
source: docset/winserver2025-ps/ActiveDirectory/Add-ADCentralAccessPolicyMember.md
online: https://learn.microsoft.com/powershell/module/activedirectory/add-adcentralaccesspolicymember
---

# Add-ADCentralAccessPolicyMember

## SYNOPSIS

Adds central access rules to a central access policy in Active Directory.

## DESCRIPTION

The `Add-ADCentralAccessPolicyMember` cmdlet adds central access rules to a central access policy
in Active Directory.

## EXAMPLES

### Example 1: Add two rules to a central access policy

```powershell
$params = @{
    Identity = 'Finance Policy'
    Members = 'Finance Documents Rule', 'Corporate Documents Rule'
    Server = 'dc1.fabrikam.com'
}
Add-ADCentralAccessPolicyMember @params
```

This command adds the central access rules `Finance Documents Rule` and `Corporate Documents Rule`
to the central access policy Finance Policy.

### Example 2: Add a rule to the policies found with a filter

```powershell
Get-ADCentralAccessPolicy -Filter "Name -like 'Corporate*'" -Server dc1.fabrikam.com |
    Add-ADCentralAccessPolicyMember -Members 'Corporate Documents Rule' -Server dc1.fabrikam.com
```

This command gets all central access policies that have a name that starts with `Corporate` and then
passes this information to `Add-ADCentralAccessPolicyMember` by using the pipeline operator. The
`Add-ADCentralAccessPolicyMember` cmdlet then adds the central access rule with the name
`Corporate Documents Rule` to it.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory object by providing one of the following property values. The
identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the
attribute. The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)
- A security identifier (**objectSid**)
- A SAM account name (**sAMAccountName**)

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

### -Members

Specifies a set of central access rule (CAR) objects in a comma-separated list to add to a central
access policy. To identify each object, use one of the following property values:

- Name
- A distinguished name
- GUID (**objectGUID**)

> [!NOTE]
> The identifier in parentheses is the LDAP display name.

You can also provide objects to this parameter directly.

You cannot pass objects through the pipeline to this parameter.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

An **ADCentralAccessPolicy** object is received by the **Identity** parameter.

## OUTPUTS

### None or SambaAD.Management.ADCentralAccessPolicy

Returns the modified **ADCentralAccessPolicy** object when the **PassThru** parameter is specified.
By default, this cmdlet does not generate any output.

## NOTES

- This cmdlet does not work with a read-only domain controller.

## RELATED LINKS

- Remove-ADCentralAccessPolicyMember
