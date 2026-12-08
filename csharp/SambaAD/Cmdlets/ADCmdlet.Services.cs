using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management.Automation;
using System.Security.Cryptography;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// What the cmdlets of claim types, resource properties, central access rules
// and policies, claims transformation policies, and authentication policies
// and silos share: the objects of the Services container of the
// configuration partition. Their properties are written as the attributes
// [MS-ADA2] names; where samba-tool manages the same objects (claim types,
// authentication policies and silos), its checks are made first, as its
// sources make them, before anything is written through Web Services.
public abstract partial class ADCmdlet
{
    private static readonly HashSet<ADType> ServicesTypes = new()
    {
        ADTypes.ClaimType, ADTypes.ResourceProperty, ADTypes.ResourcePropertyList, ADTypes.ResourcePropertyValueType,
        ADTypes.ClaimTransformPolicy, ADTypes.CentralAccessRule, ADTypes.CentralAccessPolicy, ADTypes.AuthenticationPolicy,
        ADTypes.AuthenticationPolicySilo,
    };

    protected static bool IsServicesType(ADType type) => ServicesTypes.Contains(type);

    // The properties that the cmdlets resolve themselves, kept aside in the
    // plan: the source and value type of a claim type, IDs, the value type
    // of a resource property, the rules of a transformation policy.
    private static readonly HashSet<string> SpecialProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "ID", "IsSingleValued", "SourceAttribute", "SourceOID", "SourceTransformPolicy", "ValueType",
        "ResourcePropertyValueType", "Rule", "AllowAll", "DenyAll", "AllowAllExcept", "DenyAllExcept", "PolicyID",
    };

    // The properties that are back links, which the directory computes from
    // the objects that link to this one.
    private static readonly HashSet<string> BackLinkProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "AppliesTo", "IncomingTrust", "OutgoingTrust", "ResourceProperties",
    };

    // The minimum and maximum TGT lifetimes samba-tool accepts, in minutes
    // (samba/domain/models/auth_policy.py, MIN_TGT_LIFETIME and
    // MAX_TGT_LIFETIME).
    private const long MinTgtLifetime = 45;
    private const long MaxTgtLifetime = 2147483647;

    // A property of an object of the Services container, written as its
    // attribute; false for a name these rules leave to the common ones, such
    // as Description.
    private bool ApplyServicesProperty(WritePlan plan, ADType type, string name, object? value)
    {
        if (name.Equals("ProtectedFromAccidentalDeletion", StringComparison.OrdinalIgnoreCase))
        {
            plan.Protect = value == null ? null : Truth(name, value);
            plan.LeaveParent = true;
            return true;
        }
        if (SpecialProperties.Contains(name) && type.Property(name) != null ||
            SpecialProperties.Contains(name) && type == ADTypes.ClaimTransformPolicy)
        {
            plan.Special[name] = value;
            return true;
        }
        if (BackLinkProperties.Contains(name) && type.Property(name) != null)
        {
            throw new ArgumentException($"The {name} property cannot be written: it is a back link, which the directory computes from " +
                                        "the objects that link to this one.");
        }
        switch (name.ToLowerInvariant())
        {
            case "enabled" when type == ADTypes.ClaimType || type == ADTypes.ResourceProperty:
                plan.Replace("Enabled", BooleanValue(name, value));
                return true;
            case "restrictvalues" when type == ADTypes.ClaimType:
                plan.Replace("msDS-ClaimIsValueSpaceRestricted", BooleanValue(name, value));
                return true;
            case "suggestedvalues" when type == ADTypes.ClaimType || type == ADTypes.ResourceProperty:
                var entries = Enumerate(value).Select(v => v as ADSuggestedValueEntry ?? Converted<ADSuggestedValueEntry>(name, v)).ToList();
                string? document = ClaimDocuments.SuggestedValuesDocument(entries);
                plan.Replace("msDS-ClaimPossibleValues", document == null ? Array.Empty<DirectoryValue>() : new[] { DirectoryValue.Of(document) });
                return true;
            case "appliestoclasses" when type == ADTypes.ClaimType:
                plan.Replace("msDS-ClaimTypeAppliesToClass", Enumerate(value).Select(v => DirectoryValue.Of(SchemaClass(v.ToString() ?? ""))).ToList());
                return true;
            case "appliestoresourcetypes" when type == ADTypes.ResourceProperty:
                ApplyListParameter(plan, "msDS-AppliesToResourceTypes", value);
                return true;
            case "issecured" when type == ADTypes.ResourceProperty:
                plan.Replace("msDS-IsUsedAsResourceSecurityAttribute", BooleanValue(name, value));
                return true;
            case "sharesvalueswith" when type == ADTypes.ResourceProperty:
                plan.Replace("msDS-ClaimSharesPossibleValuesWith", DistinguishedNames(ADTypes.ClaimType, value));
                return true;
            case "members" when type == ADTypes.ResourcePropertyList:
                ApplyLinkList(plan, "msDS-MembersOfResourcePropertyList", ADTypes.ResourceProperty, value);
                return true;
            case "members" when type == ADTypes.CentralAccessPolicy:
                ApplyLinkList(plan, "msAuthz-MemberRulesInCentralAccessPolicy", ADTypes.CentralAccessRule, value);
                return true;
            case "members" when type == ADTypes.AuthenticationPolicySilo:
                ApplyLinkList(plan, "msDS-AuthNPolicySiloMembers", ADTypes.Account, value);
                return true;
            case "currentacl" when type == ADTypes.CentralAccessRule:
                plan.Replace("msAuthz-EffectiveSecurityPolicy", CheckedSddl(name, value));
                return true;
            case "proposedacl" when type == ADTypes.CentralAccessRule:
                plan.Replace("msAuthz-ProposedSecurityPolicy", CheckedSddl(name, value));
                return true;
            case "resourcecondition" when type == ADTypes.CentralAccessRule:
                plan.Replace("msAuthz-ResourceCondition", CheckedCondition(name, value));
                return true;
            case "enforce" when type == ADTypes.AuthenticationPolicy:
                plan.Replace("msDS-AuthNPolicyEnforced", BooleanValue(name, value));
                return true;
            case "enforce" when type == ADTypes.AuthenticationPolicySilo:
                plan.Replace("msDS-AuthNPolicySiloEnforced", BooleanValue(name, value));
                return true;
            case "rollingntlmsecret" when type == ADTypes.AuthenticationPolicy:
                plan.Replace("msDS-StrongNTLMPolicy", value == null ? Array.Empty<DirectoryValue>()
                    : new[] { DirectoryValue.Of(((int)Converted<ADStrongNTLMPolicyType>(name, value)).ToString(CultureInfo.InvariantCulture)) });
                return true;
            case "userallowedntlmnetworkauthentication" when type == ADTypes.AuthenticationPolicy:
                plan.Replace("msDS-UserAllowedNTLMNetworkAuthentication", BooleanValue(name, value));
                return true;
            case "serviceallowedntlmnetworkauthentication" when type == ADTypes.AuthenticationPolicy:
                plan.Replace("msDS-ServiceAllowedNTLMNetworkAuthentication", BooleanValue(name, value));
                return true;
            case "usertgtlifetimemins" or "servicetgtlifetimemins" or "computertgtlifetimemins" when type == ADTypes.AuthenticationPolicy:
                plan.Replace(type.Property(name)!.Attributes[0], TgtLifetime(name, value));
                return true;
            case "userallowedtoauthenticatefrom" or "serviceallowedtoauthenticatefrom" when type == ADTypes.AuthenticationPolicy:
                plan.Replace(type.Property(name)!.Attributes[0], PolicyDescriptor(name, value, allowDevice: false));
                return true;
            case "userallowedtoauthenticateto" or "serviceallowedtoauthenticateto" or "computerallowedtoauthenticateto"
                when type == ADTypes.AuthenticationPolicy:
                plan.Replace(type.Property(name)!.Attributes[0], PolicyDescriptor(name, value, allowDevice: true));
                return true;
            case "userauthenticationpolicy" or "serviceauthenticationpolicy" or "computerauthenticationpolicy"
                when type == ADTypes.AuthenticationPolicySilo:
                plan.Replace(type.Property(name)!.Attributes[0], value == null || value is string { Length: 0 }
                    ? Array.Empty<DirectoryValue>()
                    : new[] { DirectoryValue.Of(AuthenticationPolicyOf(value)) });
                return true;
            default:
                return false;
        }
    }

    // A Boolean, including a switch, as TRUE or FALSE; $null clears it.
    private static IReadOnlyList<DirectoryValue> BooleanValue(string name, object? value) =>
        value == null ? Array.Empty<DirectoryValue>() : new[] { DirectoryValue.Of(Truth(name, value) ? "TRUE" : "FALSE") };

    protected static bool Truth(string name, object value) => value is SwitchParameter flag ? flag.IsPresent : AsBool(name, value);

    // A TGT lifetime in minutes as the 100-nanosecond count the attribute
    // holds, checked first as samba-tool checks it: from 45 to 2147483647
    // minutes.
    private static IReadOnlyList<DirectoryValue> TgtLifetime(string name, object? value)
    {
        if (value == null)
        {
            return Array.Empty<DirectoryValue>();
        }
        long minutes = Converted<long>(name, value);
        if (minutes < MinTgtLifetime || minutes > MaxTgtLifetime)
        {
            throw new ArgumentException($"{name} must be between {MinTgtLifetime} and {MaxTgtLifetime}, as samba-tool domain auth policy requires.");
        }
        return new[] { DirectoryValue.Of((minutes * ADTypes.TicksPerMinute).ToString(CultureInfo.InvariantCulture)) };
    }

    // An SDDL condition of an authentication policy as the binary security
    // descriptor the attribute holds, converted as samba-tool converts it,
    // with the domain's SID; a device-relative expression is refused where
    // the attribute is about the device the account signs in from.
    private IReadOnlyList<DirectoryValue> PolicyDescriptor(string name, object? value, bool allowDevice)
    {
        string? sddl = value?.ToString();
        if (string.IsNullOrEmpty(sddl))
        {
            return Array.Empty<DirectoryValue>();
        }
        return new[] { DirectoryValue.Of(Sddl.ToBinary(sddl, DomainSid, allowDevice)) };
    }

    // The SDDL text of a central access rule's permissions, checked to be an
    // SDDL security descriptor ([MS-DTYP] 2.5.1) and stored as given.
    private IReadOnlyList<DirectoryValue> CheckedSddl(string name, object? value)
    {
        string? sddl = value?.ToString();
        if (string.IsNullOrEmpty(sddl))
        {
            return Array.Empty<DirectoryValue>();
        }
        Sddl.ToBinary(sddl, DomainSid, allowDevice: true);
        return new[] { DirectoryValue.Of(sddl) };
    }

    // A central access rule's resource condition, checked to be a conditional
    // expression ([MS-DTYP] 2.5.1.1) and stored as given.
    private IReadOnlyList<DirectoryValue> CheckedCondition(string name, object? value)
    {
        string? condition = value?.ToString();
        if (string.IsNullOrEmpty(condition))
        {
            return Array.Empty<DirectoryValue>();
        }
        try
        {
            Sddl.ToBinary("D:(XA;;FA;;;WD;" + condition + ")", DomainSid, allowDevice: true);
        }
        catch (SddlException)
        {
            throw new ArgumentException($"The {name} '{condition}' is not a conditional expression ([MS-DTYP] 2.5.1.1) in parentheses.");
        }
        return new[] { DirectoryValue.Of(condition) };
    }

    // The distinguished name of the authentication policy a value names, as
    // samba-tool finds one (AuthenticationPolicy.find): by distinguished name
    // or by name, and here by GUID too.
    protected string AuthenticationPolicyOf(object value)
    {
        var identity = value as ADEntity ?? new ADEntity(value.ToString() ?? "");
        try
        {
            return DistinguishedNameOf(ADTypes.AuthenticationPolicy, identity, null);
        }
        catch (ADIdentityNotFoundException)
        {
            throw new ADIdentityNotFoundException($"Authentication policy {identity.IdentityText} not found.");
        }
    }

    // The classSchema object of a class named by lDAPDisplayName or
    // distinguished name, as samba-tool finds one (ClassSchema.find).
    protected string SchemaClass(string name) => SchemaObject("classSchema", name, new[] { "objectClass" }, "class").DistinguishedName;

    // The attributeSchema object of an attribute, with the attributes the
    // claim type rules read: its syntax, whether it is single-valued, its
    // description, as samba-tool finds one (AttributeSchema.find).
    protected DirectoryEntry SchemaAttribute(string name) =>
        SchemaObject("attributeSchema", name, new[] { "attributeSyntax", "isSingleValued", "adminDescription", "lDAPDisplayName" }, "attribute");

    private DirectoryEntry SchemaObject(string objectClass, string name, string[] attributes, string kind)
    {
        if (string.IsNullOrEmpty(name))
        {
            throw new ArgumentException(kind == "class" ? "Class name is required." : "Attribute name is required.");
        }
        string schema = NamingContext("schemaNamingContext");
        var identity = new ADEntity(name);
        DirectoryEntry? found = identity.IdentityDistinguishedName != null
            ? ReadEntry(identity.IdentityDistinguishedName, attributes.Append("objectClass"))
            : Find(schema, SearchScope.OneLevel, $"(&(objectClass={objectClass})(lDAPDisplayName={LdapEscape.Value(name)}))",
                   attributes).FirstOrDefault();
        if (found == null || identity.IdentityDistinguishedName != null &&
            !found.ValuesOf("objectClass").OfType<string>().Any(c => c.Equals(objectClass, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ADIdentityNotFoundException($"Could not locate {name} in {kind} schema.");
        }
        return found;
    }

    // The plan of a New- cmdlet of the Services container: the template's
    // properties but those that name the object or that the directory
    // computes, then the parameters, then -OtherAttributes.
    protected WritePlan ServicesCreationPlan(ADType type, ADEntity? template, Hashtable? otherAttributes)
    {
        var plan = new WritePlan { LeaveParent = true };
        if (template != null)
        {
            ApplyProperties(plan, type, InstanceProperties(template, changedOnly: false)
                .Where(p => !p.Key.Equals("ID", StringComparison.OrdinalIgnoreCase) &&
                            !p.Key.Equals("PolicyID", StringComparison.OrdinalIgnoreCase) &&
                            !BackLinkProperties.Contains(p.Key)));
        }
        ApplyProperties(plan, type, BoundProperties());
        ApplyTables(plan, null, null, otherAttributes, null);
        return plan;
    }

    // Takes a special property out of a plan.
    protected static bool TakeSpecial(WritePlan plan, string name, out object? value)
    {
        if (plan.Special.Remove(name, out value))
        {
            return true;
        }
        value = null;
        return false;
    }

    // Stops on a special property a Set- cmdlet cannot change, before
    // anything is written.
    protected static void RefuseSpecial(WritePlan plan)
    {
        foreach (string name in plan.Special.Keys)
        {
            throw new ArgumentException(name.ToLowerInvariant() switch
            {
                "id" => "The ID property cannot be changed: it is the object's relative name, set when it is created.",
                "policyid" => "The PolicyID property cannot be changed: it is set when the central access policy is created.",
                "valuetype" or "issinglevalued" or "resourcepropertyvaluetype" =>
                    $"The {name} property cannot be changed: its attribute is system-only, set when the object is created, " +
                    "and the directory refuses to change it.",
                _ => $"The {name} property cannot be written here.",
            });
        }
    }

    // Set- of an object of the Services container: the special properties
    // resolved by the cmdlet's own rules, then refused when any is left.
    protected void SetServicesObject(ADType type, ADEntity? identity, ADEntity? instance, Hashtable? add, Hashtable? remove,
                                     Hashtable? replace, string[]? clear, bool passThru, Action<string, WritePlan>? special = null)
    {
        SetObject(type, identity, instance, null, add, remove, replace, clear, passThru, (dn, plan) =>
        {
            plan.LeaveParent = true;
            special?.Invoke(dn, plan);
            RefuseSpecial(plan);
        });
    }

    // Remove- of an object of the Services container. With -Force, where the
    // cmdlet has it, no confirmation is asked; -WhatIf still only reports.
    // An object protected from accidental deletion is refused here: its
    // protection is the deny of Delete and Delete Subtree that samba-tool's
    // protect writes on the object alone, and the directory still lets an
    // account that may delete the container's children delete it ([MS-ADTS]
    // takes either right), where Windows also denies Delete Child on the
    // container, a shared built-in object these cmdlets leave as it is.
    protected void RemoveServicesObject(ADType type, ADEntity identity, bool force = false)
    {
        string dn = DistinguishedNameOf(type, identity, null);
        RefuseProtected(dn);
        if (force && !WhatIfRequested() || ShouldProcess(dn, "Remove"))
        {
            Directory(c => { c.Delete(dn, false); return 0; });
        }
    }

    private void RefuseProtected(string dn)
    {
        if (ReadEntry(dn, new[] { "nTSecurityDescriptor" })?.ValuesOf("nTSecurityDescriptor").FirstOrDefault() is byte[] descriptor &&
            SecurityDescriptor.Parse(descriptor).DeniesDeletion)
        {
            throw new ADAccessDeniedException($"Access is denied: '{dn}' is protected from accidental deletion; set its " +
                                              "ProtectedFromAccidentalDeletion property to $false first.");
        }
    }

    // The same refusal for Remove-ADObject, for an object of the Services
    // container of the configuration partition, whose protection the
    // directory does not enforce by itself.
    protected void RefuseProtectedServicesObject(string dn)
    {
        string services = ",CN=Services," + NamingContext("configurationNamingContext");
        if (dn.EndsWith(services, StringComparison.OrdinalIgnoreCase))
        {
            RefuseProtected(dn);
        }
    }

    private bool WhatIfRequested() =>
        MyInvocation.BoundParameters.TryGetValue("WhatIf", out object? asked) && asked is SwitchParameter { IsPresent: true } ||
        SessionState.PSVariable.GetValue("WhatIfPreference") is bool preference && preference ||
        SessionState.PSVariable.GetValue("WhatIfPreference") is SwitchParameter { IsPresent: true };

    // The Get- cmdlets of the Services container: one object by -Identity,
    // or those -Filter or -LDAPFilter selects under the type's container.
    protected void GetServicesObjects(ADType type, ADEntity? identity, string? filter, string? ldapFilter, string[]? properties,
                                      int pageSize = 0, int? setSize = null)
    {
        CheckProperties(type, properties);
        if (filter == null && ldapFilter == null && identity != null)
        {
            WriteObject(Resolve(type, identity, null, properties).ToPSObject());
            return;
        }
        string ldap = filter != null ? new FilterTranslator(ServicesFilterTerms(type), ResolveVariable).Translate(filter)
            : ldapFilter != null ? ldapFilter.Trim() : "(objectClass=*)";
        WriteEntities(Search(type, DefaultBase(type), ADSearchScope.Subtree, ldap, properties, pageSize > 0 ? pageSize : 256,
                             setSize ?? 0));
    }

    // What a -Filter property of these types stands for: the links take the
    // object they name by name as well as by distinguished name, as
    // Microsoft's examples write them ("SharesValuesWith -eq 'Country'"); the
    // Booleans, value types and TGT lifetimes are written as stored.
    protected Func<string, FilterTerm> ServicesFilterTerms(ADType type)
    {
        var common = FilterTerms.For(type);
        return name =>
        {
            var property = type.Property(name);
            if (property?.FilterNote != null)
            {
                return common(name);
            }
            switch (name.ToLowerInvariant())
            {
                case "enabled" when property != null:
                    return new FilterTerm("Enabled", v => Truth(name, v is long n ? n != 0 : v) ? "TRUE" : "FALSE");
                case "sourceoid" when type == ADTypes.ClaimType:
                    return new FilterTerm("msDS-ClaimSource");
                case "sourcetransformpolicy" when type == ADTypes.ClaimType:
                    return new FilterTerm("msDS-ClaimSourceType", rewrite: (op, v) =>
                    {
                        bool wanted = Truth(name, v is long n ? n != 0 : v) == (op == "-eq");
                        if (op is not ("-eq" or "-ne"))
                        {
                            throw new FilterException($"Operator '{op}' cannot compare a flag property.");
                        }
                        return wanted ? "(msDS-ClaimSourceType=TransformPolicy)" : "(!(msDS-ClaimSourceType=TransformPolicy))";
                    });
                case "valuetype" when property != null:
                    return new FilterTerm("msDS-ClaimValueType", v => EnumNumber<ADClaimValueType>(name, v));
                case "rollingntlmsecret" when type == ADTypes.AuthenticationPolicy:
                    return new FilterTerm("msDS-StrongNTLMPolicy", v => EnumNumber<ADStrongNTLMPolicyType>(name, v));
                case "usertgtlifetimemins" or "servicetgtlifetimemins" or "computertgtlifetimemins" when type == ADTypes.AuthenticationPolicy:
                    return new FilterTerm(property!.Attributes[0],
                        v => (Converted<long>(name, v) * ADTypes.TicksPerMinute).ToString(CultureInfo.InvariantCulture));
                case "sourceattribute" when type == ADTypes.ClaimType:
                    return new FilterTerm("msDS-ClaimAttributeSource", v => LinkInFilter(v, text => SchemaAttribute(text).DistinguishedName));
                case "appliestoclasses" when type == ADTypes.ClaimType:
                    return new FilterTerm("msDS-ClaimTypeAppliesToClass", v => LinkInFilter(v, SchemaClass));
            }
            var target = LinkTarget(type, name);
            if (target != null && property != null)
            {
                return new FilterTerm(property.Attributes[0], v => LinkInFilter(v, text =>
                    DistinguishedNameOf(target, new ADEntity(text), null)));
            }
            return common(name);
        };
    }

    // The type of the objects a link property of these types names.
    private static ADType? LinkTarget(ADType type, string name) => name.ToLowerInvariant() switch
    {
        "sharesvalueswith" when type == ADTypes.ResourceProperty => ADTypes.ClaimType,
        "resourcepropertyvaluetype" when type == ADTypes.ResourceProperty => ADTypes.ResourcePropertyValueType,
        "members" when type == ADTypes.ResourcePropertyList => ADTypes.ResourceProperty,
        "resourceproperties" when type == ADTypes.ResourcePropertyValueType => ADTypes.ResourceProperty,
        "members" when type == ADTypes.CentralAccessPolicy => ADTypes.CentralAccessRule,
        "incomingtrust" or "outgoingtrust" when type == ADTypes.ClaimTransformPolicy => ADTypes.Trust,
        "appliesto" when type == ADTypes.AuthenticationPolicy || type == ADTypes.AuthenticationPolicySilo => ADTypes.Account,
        "members" when type == ADTypes.AuthenticationPolicySilo => ADTypes.Account,
        "userauthenticationpolicy" or "serviceauthenticationpolicy" or "computerauthenticationpolicy"
            when type == ADTypes.AuthenticationPolicySilo => ADTypes.AuthenticationPolicy,
        _ => null,
    };

    // A link in a filter value: the distinguished name of the object a name
    // stands for; a pattern, or a name that names nothing, as it is written,
    // which then matches nothing.
    private static string LinkInFilter(object value, Func<string, string> resolve)
    {
        string text = value is ADEntity entity ? entity.IdentityDistinguishedName ?? entity.IdentityText
                                               : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        if (text.Contains('*') || new ADEntity(text).IdentityDistinguishedName != null)
        {
            return text;
        }
        try
        {
            return resolve(text);
        }
        catch (Exception error) when (error is ADIdentityNotFoundException or ADMultipleMatchingIdentitiesException)
        {
            return text;
        }
    }

    private static string EnumNumber<T>(string name, object value) where T : struct, Enum =>
        Convert.ToInt64(value is T typed ? typed : Converted<T>(name, value), CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    // Sixteen random hexadecimal digits, the instance part of a generated ID.
    protected static string RandomHex(bool upper) =>
        upper ? Convert.ToHexString(RandomNumberGenerator.GetBytes(8)) : Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();

    // Characters a claim type or resource property ID cannot hold, those not
    // valid in a file name ("valid file characters", Microsoft Learn).
    private static bool IsFileCharacter(char c) => c >= 0x20 && "\\*?\"<>|".IndexOf(c) < 0;

    // Why an ID given to New-ADClaimType is not one, after the rules of its
    // Microsoft Learn page: at most 37 characters, at least one slash, a
    // colon before the first slash, no slash at the end, valid file
    // characters only; null when it is one.
    protected static string? ClaimTypeIdProblem(string id)
    {
        int slash = id.IndexOf('/');
        return id.Length > 37 ? "it is longer than 37 characters"
            : slash < 0 ? "it holds no slash"
            : id.IndexOf(':') is var colon && (colon < 0 || colon > slash) ? "it has no colon before its first slash"
            : id.EndsWith('/') ? "it ends with a slash"
            : !id.All(IsFileCharacter) ? "it holds a character that is not valid in a file name"
            : null;
    }

    // Why an ID given to New-ADResourceProperty is not one, after the rules
    // of its Microsoft Learn page: a prefix of 1 to 15 characters, an
    // underscore, a suffix of 1 to 16 characters, valid file name characters
    // only; null when it is one.
    protected static string? ResourcePropertyIdProblem(string id)
    {
        int underscore = id.LastIndexOf('_');
        return underscore < 1 ? "it has no prefix and underscore"
            : underscore > 15 ? "its prefix is longer than 15 characters"
            : id.Length - underscore - 1 is < 1 or > 16 ? "its suffix is not 1 to 16 characters long"
            : !id.All(c => IsFileCharacter(c) && c is not ('/' or ':')) ? "it holds a character that is not valid in a file name"
            : null;
    }
}
