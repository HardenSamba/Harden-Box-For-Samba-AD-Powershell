---
source: docset/winserver2025-ps/ActiveDirectory/Clear-ADClaimTransformLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/clear-adclaimtransformlink
---

# Clear-ADClaimTransformLink

## SYNOPSIS

Removes a claims transformation from being applied to one or more cross-forest trust relationships
in Active Directory.

## DESCRIPTION

The `Clear-ADClaimTransformLink` cmdlet removes a claims transformation from being applied to one or
more cross-forest trust relationships in Active Directory.

## EXAMPLES

### Example 1: Remove a specified policy from a trust relationship

```powershell
Clear-ADClaimTransformLink -Identity 'corp.contoso.com' -Policy DenyAllPolicy -Server dc1.contoso.com
```

This command removes the policy named `DenyAllPolicy` from the `corp.contoso.com` trust.

### Example 2: Remove all policies that are applied to a trusted forest

```powershell
Clear-ADClaimTransformLink -Identity 'corp.contoso.com' -TrustRole Trusted -Server dc1.contoso.com
```

This command removes any policies that are applied to where this forest acts as the trusted forest
in the `corp.contoso.com` trust. Effectively, this cmdlet removes any policies that are applied to
claims flowing out of this forest towards it trust partner.

### Example 3: Remove a claim transformation policy from being applied to the trust relationship

```powershell
$params = @{
    Identity = 'corp.contoso.com'
    Policy = 'DenyAllPolicy'
    TrustRole = 'Trusting'
    Server = 'dc1.contoso.com'
}
Clear-ADClaimTransformLink @params
```

This command removes DenyAllPolicy that is applied to where this forest acts as the trusting domain
in the `corp.contoso.com` trust. Effectively, this cmdlet removes `DenyAllPolicy` from applying to
claims coming into this from its trust partner.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory trust object by providing one of the following values. The identifier
in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (**objectGUID**)

This parameter can also get this object through the pipeline or you can set this parameter to an
object instance.

### -PassThru

Returns an object representing the item with which you're working. By default, this cmdlet doesn't
generate any output.

### -Policy

Removes the specified claim transformation policy from being applied to the trust relationship.

### -TrustRole

Specifies the role of the current forest in the trust relationship specified by the **Identity**
parameter. The allowable values for this parameter are as follows:

- `Trusted`: Specify this value if the current forest is the trusted forest.
- `Trusting`: Specify this value if the current forest is the trusting forest.

### -WhatIf

Shows what would happen if the cmdlet runs. The cmdlet isn't run.

## INPUTS

### SambaAD.Management.ADTrust

An account object (**SambaAD.Management.ADTrust**) is received by the **Identity**
parameter.

## OUTPUTS

### None

## NOTES

## RELATED LINKS

- Set-ADClaimTransformLink
