---
source: docset/winserver2025-ps/ActiveDirectory/Get-ADFineGrainedPasswordPolicySubject.md
online: https://learn.microsoft.com/powershell/module/activedirectory/get-adfinegrainedpasswordpolicysubject
---

# Get-ADFineGrainedPasswordPolicySubject

## SYNOPSIS

Gets the users and groups to which a fine-grained password policy is applied.

## DESCRIPTION

The **Get-ADFineGrainedPasswordPolicySubject** cmdlet gets users and groups that are subject to a fine-grained password policy.

The *Identity* parameter specifies the fine-grained password policy.
You can identify a fine-grained password policy by its distinguished name, GUID, or name.
You can also set the *Identity* parameter to a fine-grained password policy object variable, such as `$<localPasswordPolicyObject>`, or pass a fine-grained password policy object through the pipeline operator to the *Identity* parameter.
For example, you can use the **Get-ADFineGrainedPasswordPolicy** cmdlet to retrieve a fine-grained password policy object and then pass the object through the pipeline operator to the **Get-ADFineGrainedPasswordPolicySubject** cmdlet.

## EXAMPLES

### Example 1: Get the subject of a fine-grained password policy

```powershell
Get-ADFineGrainedPasswordPolicySubject -Identity DomainUsersPSO -Server dc1.fabrikam.com | FT Name,ObjectClass,DistinguishedName -AutoSize
```

```output
Name                     ObjectClass DistinguishedName
----                     ----------- -----------------
Domain Users group       CN=Domain   Users,CN=Users,DC=FABRIKAM,DC=COM
```

This command gets the fine-grained password policy subject of the password policy named DomainUsersPSO.

## PARAMETERS

### -Identity

Specifies an Active Directory fine-grained password policy object by providing one of the following property values.
The identifier in parentheses is the Lightweight Directory Access Protocol (LDAP) display name for the attribute.
The acceptable values for this parameter are:

- A distinguished name
- A GUID (objectGUID)
- A name (name)

The cmdlet searches the default naming context or partition to find the object.
If two or more objects are found, the cmdlet returns a non-terminating error.

This parameter can also get this object through the pipeline or you can set this parameter to a fine-grained password policy object instance.

## INPUTS

### SambaAD.Management.ADFineGrainedPasswordPolicy

A fine-grained password policy object is received by the *Identity* parameter.

## OUTPUTS

### SambaAD.Management.ADPrincipal

Returns principal objects that represent the users and groups to which the fine-grained password policy is applied.

## NOTES

## RELATED LINKS

- Add-ADFineGrainedPasswordPolicySubject
- Remove-ADFineGrainedPasswordPolicySubject
