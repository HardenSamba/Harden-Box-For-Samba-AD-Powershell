---
source: docset/winserver2025-ps/ActiveDirectory/Set-ADClaimTransformLink.md
online: https://learn.microsoft.com/powershell/module/activedirectory/set-adclaimtransformlink
---

# Set-ADClaimTransformLink

## SYNOPSIS

Applies a claims transformation to one or more cross-forest trust relationships in Active Directory.

## DESCRIPTION

The **Set-ADClaimTransformLink** cmdlet can be used to apply a claims transformation to one or more cross-forest trust relationships in Active Directory.

## EXAMPLES

### Example 1: Set a claims transformation policy to a cross-forest trusted relationship in Active Directory

```powershell
New-ADClaimTransformPolicy -Name DenyAllPolicy -DenyAll -Server dc1.contoso.com
Set-ADClaimTransformLink "corp.contoso.com" -Policy DenyAllPolicy -TrustRole Trusted -Server dc1.contoso.com
Set-ADClaimTransformLink "corp.contoso.com" -Policy DenyAllPolicy -TrustRole Trusting -Server dc1.contoso.com
```

This command applies the claims transformation policy DenyAllPolicy to the trust corp.contoso.com.
The rule is applied to where this domain acts as both the trusted and trusting domain in the trust.
Effectively, the rule is applied to both claims coming in to this domain from its trust partner, and claims flowing out of this domain towards its trust partner.

Since the specified transformation rule denies all claims to be sent or received, this domain will now deny all claims from being sent to or received from the other domain, the trust partner.

### Example 2: Apply a policy to the claims that leave the domain through a trust

```powershell
New-ADClaimTransformPolicy -Name AllowAllExceptCompanyAndDepartmentPolicy -AllowAllExcept Company,Department -Server dc1.contoso.com
Get-ADTrust "corp.contoso.com" -Server dc1.contoso.com | Set-ADClaimTransformLink -Policy AllowAllExceptCompanyAndDepartmentPolicy -TrustRole Trusted -Server dc1.contoso.com
```

This command applies the claims transformation policy AllowAllExceptCompanyAndDepartmentPolicy to the trust corp.contoso.com.
The rule is applied to where this domain acts as the trusted domain in the trust.
Effectively, the rule is applied to claims flowing out of this domain towards its trust partner.

Since the specified transformation rule allows all claims to be sent or received except Company and Department, this domain will now allow all claims except the two from being sent to the other domain, the trust partner.

### Example 3: Apply a policy to the claims that enter the domain through a trust

```powershell
New-ADClaimTransformPolicy -Name HumanResourcesToHrPolicy -Rule 'C1:[Type=="ad://ext/Department:88ce6e1cc00e9524", Value=="Human Resources", ValueType=="string"] => issue(Type=C1.Type, Value="HR", ValueType=C1.ValueType);' -Server dc1.contoso.com
Set-ADClaimTransformLink -Identity "corp.contoso.com" -Policy HumanResourcesToHrPolicy -TrustRole Trusting -Server dc1.contoso.com
```

This command applies the claims transformation policy HumanResourcesToHrPolicy to the trust corp.contoso.com.
The rule is applied to where this domain acts as the trusting domain in the trust.
Effectively, the rule is applied to claims coming in to this domain from its trust partner.

Since the specified transformation rule transforms the value Human Resources into HR in the claim ad://ext/Department:88ce6e1cc00e9524, this domain will now transform the claim value received from the other domain, the trust partner, from Human Resources to HR.

## PARAMETERS

### -Confirm

Prompts you for confirmation before running the cmdlet.

### -Identity

Specifies an Active Directory group object by providing one of the following values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)

This parameter can also get this object through the pipeline or you can set this parameter to an object instance.

### -PassThru

Returns an object representing the item with which you are working.
By default, this cmdlet does not generate any output.

### -Policy

Specifies the claims transformation policy to apply to the cross-forest trust relationship.
This parameter does not receive pipeline input.

### -TrustRole

Specifies a trust role, as an enumeration of the link types.
Used to specify which links on the trust relationships that the claims transformation apply to.
The acceptable values for this parameter are:

- Trusted
- Trusting

### -WhatIf

Shows what would happen if the cmdlet runs.
The cmdlet is not run.

## INPUTS

### SambaAD.Management.ADTrust

A trust object is received by the *Identity* parameter.

## OUTPUTS

### None or SambaAD.Management.ADTrust

## NOTES

## RELATED LINKS

- Clear-ADClaimTransformLink
