using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The rules of claim types, resource properties and claims transformation
// policies. Claim types follow samba-tool domain claim claim-type
// (samba/netcmd/domain/claim/claim_type.py and the ClaimType and ValueType
// models): a display name used once, the value type and single-valuedness
// taken from the source attribute, the ID made from the display name. The
// others have no samba-tool command, and follow [MS-ADTS], [MS-ADA2] and
// [MS-CTA].
public abstract partial class ADCmdlet
{
    // The value type object behind each attribute syntax a claim can be
    // sourced from (samba/domain/models/value_type.py,
    // SYNTAX_TO_VALUE_TYPE_CN).
    private static readonly Dictionary<string, string> SyntaxValueTypes = new(StringComparer.Ordinal)
    {
        ["2.5.5.1"] = "MS-DS-Text", ["2.5.5.2"] = "MS-DS-Text", ["2.5.5.8"] = "MS-DS-YesNo", ["2.5.5.9"] = "MS-DS-Number",
        ["2.5.5.12"] = "MS-DS-Text", ["2.5.5.15"] = "MS-DS-Text", ["2.5.5.16"] = "MS-DS-Number",
    };

    // An attribute a claim type is sourced from, with what the claim type
    // takes from it.
    protected sealed record ClaimAttribute(string DistinguishedName, string Name, long ValueType, bool SingleValued, string? AdminDescription);

    // The attribute a claim type is sourced from and the value type its
    // syntax gives, found as samba-tool finds them (AttributeSchema.find and
    // ValueType.find), with samba-tool's errors.
    protected ClaimAttribute ClaimSourceAttribute(string name)
    {
        var attribute = SchemaAttribute(name);
        string display = attribute.FirstString("lDAPDisplayName") ?? name;
        string syntax = attribute.FirstString("attributeSyntax") ?? "";
        if (!SyntaxValueTypes.TryGetValue(syntax, out string? valueTypeName))
        {
            throw new ArgumentException($"Unable to process attribute syntax {syntax}");
        }
        var valueType = ReadEntry("CN=" + valueTypeName + "," + DefaultBase(ADTypes.ResourcePropertyValueType), new[] { "msDS-ClaimValueType" });
        long? number = valueType == null ? null : NumberOf(valueType, "msDS-ClaimValueType");
        if (number == null)
        {
            throw new ADIdentityNotFoundException($"Could not find claim value type for {display}.");
        }
        return new ClaimAttribute(attribute.DistinguishedName, display, number.Value, IsTrue(attribute.FirstString("isSingleValued")),
                                  attribute.FirstString("adminDescription"));
    }

    protected static long? NumberOf(DirectoryEntry entry, string attribute) =>
        entry.ValuesOf(attribute).FirstOrDefault() is object value &&
        long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out long number)
            ? number : null;

    protected static bool IsTrue(string? text) => string.Equals(text, "TRUE", StringComparison.OrdinalIgnoreCase);

    protected static IReadOnlyList<DirectoryValue> One(string text) => new[] { DirectoryValue.Of(text) };

    protected static IReadOnlyList<DirectoryValue> TrueFalse(bool value) => One(value ? "TRUE" : "FALSE");

    protected static readonly IReadOnlyList<DirectoryValue> NoValue = Array.Empty<DirectoryValue>();

    // Stops when another object of the type has the display name already,
    // as samba-tool claim-type create and modify refuse it for a claim type
    // (ClaimType.get by display_name): the cmdlets find these objects by
    // display name too.
    protected void CheckDisplayNameFree(ADType type, string displayName, string? self, string kind)
    {
        string filter = $"(&(objectClass={type.ObjectClass})(displayName={LdapEscape.Value(displayName)}))";
        if (Find(DefaultBase(type), SearchScope.OneLevel, filter, new[] { "displayName" })
            .Any(e => self == null || !e.DistinguishedName.Equals(self, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ADIdentityAlreadyExistsException($"{kind} {displayName} already exists.", 8305, null, null);
        }
    }

    // The display name a plan writes, if any.
    protected static string? WrittenDisplayName(WritePlan plan) =>
        plan.Changes.LastOrDefault(c => c.Attribute.Equals("displayName", StringComparison.OrdinalIgnoreCase) && c.Values.Count > 0)
            ?.Values[0].Text;

    // The ID of each claim type named, the text a transformation rule
    // compares the type of a claim with.
    protected List<string> ClaimTypeIds(object? value) =>
        Enumerate(value).Select(v => ResolveEntry(ADTypes.ClaimType, v as ADEntity ?? new ADEntity(v.ToString() ?? ""), null,
                                                  new[] { "cn" }).FirstString("cn") ?? "").ToList();

    // The rules a New- or Set-ADClaimTransformPolicy plan names, by -Rule or
    // by one of the four forms of [MS-CTA] the cmdlets build: null when the
    // plan names none.
    protected string? TransformRulesOf(WritePlan plan)
    {
        string? rules = null;
        var given = new List<string>();
        foreach (string name in new[] { "Rule", "AllowAll", "DenyAll", "AllowAllExcept", "DenyAllExcept" })
        {
            if (!TakeSpecial(plan, name, out object? value))
            {
                continue;
            }
            switch (name)
            {
                case "Rule":
                    rules = value?.ToString() ?? "";
                    break;
                case "AllowAll" when value != null && Truth(name, value):
                    rules = ClaimDocuments.AllowAllRules();
                    break;
                case "DenyAll" when value != null && Truth(name, value):
                    rules = ClaimDocuments.DenyAllRules();
                    break;
                case "AllowAllExcept":
                    rules = ClaimDocuments.AllowAllExceptRules(ClaimTypeIds(value));
                    break;
                case "DenyAllExcept":
                    rules = ClaimDocuments.DenyAllExceptRules(ClaimTypeIds(value));
                    break;
                default:
                    continue;
            }
            given.Add(name);
        }
        if (given.Count > 1)
        {
            throw new ArgumentException($"Give only one of {string.Join(", ", given)}: each sets the rules of the policy.");
        }
        return rules;
    }

    // The value type number of a claim type, as the message of a refusal
    // names it.
    private static string ValueTypeName(long number) =>
        Enum.IsDefined(typeof(ADClaimValueType), (int)number) ? ((ADClaimValueType)(int)number).ToString() : number.ToString(CultureInfo.InvariantCulture);

    // A claim type sourced from a certificate: the OID of the certificate
    // policy the account signed in with, a single-valued Boolean.
    private const long BooleanValueType = 6;

    // The changes of Set-ADClaimType to its source: an attribute, a
    // certificate OID or a transformation policy. msDS-ClaimValueType and
    // msDS-ClaimIsSingleValued are system-only, set when the claim type is
    // created, so a new source must give the same.
    protected void ApplyClaimSource(string dn, WritePlan plan)
    {
        TakeSpecial(plan, "SourceAttribute", out object? attribute);
        TakeSpecial(plan, "SourceOID", out object? oid);
        TakeSpecial(plan, "SourceTransformPolicy", out object? transform);
        bool byTransform = transform != null && Truth("SourceTransformPolicy", transform);
        var sources = new[] { attribute != null ? "SourceAttribute" : null, oid != null ? "SourceOID" : null,
                              byTransform ? "SourceTransformPolicy" : null }.OfType<string>().ToList();
        if (sources.Count > 1)
        {
            throw new ArgumentException($"Give only one of {string.Join(", ", sources)}: each sets the source of the claim type.");
        }
        if (sources.Count == 0)
        {
            if (transform != null)
            {
                throw new ArgumentException("SourceTransformPolicy cannot be turned off alone: give the claim type a SourceAttribute or a SourceOID.");
            }
            return;
        }
        var current = ReadEntry(dn, new[] { "msDS-ClaimValueType", "msDS-ClaimIsSingleValued" })
                      ?? throw new ADIdentityNotFoundException("Directory object not found");
        long valueType = NumberOf(current, "msDS-ClaimValueType") ?? 0;
        bool single = IsTrue(current.FirstString("msDS-ClaimIsSingleValued"));
        string has = $"the claim type is {ValueTypeName(valueType)} and {(single ? "single" : "multi")}-valued, which msDS-ClaimValueType " +
                     "and msDS-ClaimIsSingleValued hold; both are system-only, set when it is created";
        if (attribute != null)
        {
            var source = ClaimSourceAttribute(attribute is ADEntity entity ? entity.IdentityDistinguishedName ?? entity.IdentityText
                                                                           : attribute.ToString() ?? "");
            if (source.ValueType != valueType || source.SingleValued != single)
            {
                throw new ArgumentException($"The attribute {source.Name} gives a {ValueTypeName(source.ValueType)} " +
                                            $"{(source.SingleValued ? "single" : "multi")}-valued claim, but {has}.");
            }
            plan.Replace("msDS-ClaimSourceType", One("AD"));
            plan.Replace("msDS-ClaimAttributeSource", One(source.DistinguishedName));
            plan.Replace("msDS-ClaimSource", NoValue);
        }
        else if (oid != null)
        {
            if (valueType != BooleanValueType || !single)
            {
                throw new ArgumentException($"A claim sourced from a certificate OID is a single-valued Boolean, but {has}.");
            }
            plan.Replace("msDS-ClaimSourceType", One("Certificate"));
            plan.Replace("msDS-ClaimSource", One(oid.ToString() ?? ""));
            plan.Replace("msDS-ClaimAttributeSource", NoValue);
        }
        else
        {
            plan.Replace("msDS-ClaimSourceType", One("TransformPolicy"));
            plan.Replace("msDS-ClaimSource", NoValue);
            plan.Replace("msDS-ClaimAttributeSource", NoValue);
        }
    }
}

public sealed partial class GetADClaimTypeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.ClaimType, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

// New-ADClaimType: from an attribute as samba-tool claim-type create makes
// one, from a certificate OID, or for a transformation policy to issue.
public sealed partial class NewADClaimTypeCommand
{
    protected override void ProcessRecord() => Guarded(DisplayName, () =>
    {
        var type = ADTypes.ClaimType;
        var plan = ServicesCreationPlan(type, Instance, OtherAttributes);
        var later = Deferred(plan);
        TakeSpecial(plan, "ID", out object? id);
        TakeSpecial(plan, "IsSingleValued", out object? singleValue);
        foreach (string source in new[] { "ValueType", "SourceAttribute", "SourceOID", "SourceTransformPolicy" })
        {
            TakeSpecial(plan, source, out _);
        }
        RefuseSpecial(plan);
        string displayName = DisplayName!;
        CheckDisplayNameFree(type, displayName, null, "Claim type");
        bool? single = singleValue == null ? null : Truth("IsSingleValued", singleValue);
        switch (ParameterSetName)
        {
            case "SourceOID":
                if (single == false)
                {
                    throw new ArgumentException("A claim sourced from a certificate OID is single-valued: IsSingleValued cannot be $false.");
                }
                plan.Replace("msDS-ClaimSourceType", One("Certificate"));
                plan.Replace("msDS-ClaimSource", One(SourceOID!));
                plan.Replace("msDS-ClaimValueType", One(BooleanValueTypeText));
                plan.Replace("msDS-ClaimIsSingleValued", TrueFalse(true));
                break;
            case "SourceTransformPolicy":
                if (ValueType == ADClaimValueType.Invalid)
                {
                    throw new ArgumentException("ValueType Invalid is not a value type a claim can have.");
                }
                plan.Replace("msDS-ClaimSourceType", One("TransformPolicy"));
                plan.Replace("msDS-ClaimValueType", One(((int)ValueType).ToString(CultureInfo.InvariantCulture)));
                plan.Replace("msDS-ClaimIsSingleValued", TrueFalse(single ?? false));
                break;
            default:
                var attribute = ClaimSourceAttribute(SourceAttribute!);
                if (single is bool wanted && wanted != attribute.SingleValued)
                {
                    throw new ArgumentException($"IsSingleValued cannot be ${wanted.ToString().ToLowerInvariant()}: the attribute {attribute.Name} is " +
                                                $"{(attribute.SingleValued ? "single" : "multi")}-valued, and a claim type sourced from it " +
                                                "takes that from it, as samba-tool claim-type create does.");
                }
                plan.Replace("msDS-ClaimSourceType", One("AD"));
                plan.Replace("msDS-ClaimAttributeSource", One(attribute.DistinguishedName));
                plan.Replace("msDS-ClaimValueType", One(attribute.ValueType.ToString(CultureInfo.InvariantCulture)));
                plan.Replace("msDS-ClaimIsSingleValued", TrueFalse(attribute.SingleValued));
                if (!Names(plan, "description"))
                {
                    plan.Replace("description", One(attribute.AdminDescription ?? displayName));
                }
                break;
        }
        if (!Names(plan, "Enabled"))
        {
            plan.Replace("Enabled", TrueFalse(true));
        }
        if (!Names(plan, "msDS-ClaimIsValueSpaceRestricted"))
        {
            plan.Replace("msDS-ClaimIsValueSpaceRestricted", TrueFalse(false));
        }
        string cn;
        if (id?.ToString() is { Length: > 0 } given)
        {
            if (ClaimTypeIdProblem(given) is string problem)
            {
                throw new ArgumentException($"The ID '{given}' is not a claim type ID: {problem}.");
            }
            cn = given;
        }
        else
        {
            cn = $"ad://ext/{displayName}:{RandomHex(upper: false)}";
            if (cn.Length > MaxCommonNameLength)
            {
                throw new ArgumentException($"The display name '{displayName}' is too long for the ID made from it, " +
                                            $"ad://ext/<display name>:<16 hexadecimal digits>, which is the claim type's cn and " +
                                            $"holds at most {MaxCommonNameLength} characters: give a shorter display name or an -ID.");
            }
        }
        string parent = DefaultBase(type);
        string rdn = "CN=" + EscapeRdn(cn);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, type.ObjectClass, plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });

    // The upper bound of cn in the schema (rangeUpper of common-name).
    private const int MaxCommonNameLength = 64;

    private static readonly string BooleanValueTypeText = ((int)ADClaimValueType.Boolean).ToString(CultureInfo.InvariantCulture);
}

public sealed partial class SetADClaimTypeCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.ClaimType, Identity, Instance, Add, Remove, Replace, Clear, PassThru, (dn, plan) =>
        {
            if (WrittenDisplayName(plan) is string displayName)
            {
                CheckDisplayNameFree(ADTypes.ClaimType, displayName, dn, "Claim type");
            }
            ApplyClaimSource(dn, plan);
        }));
}

public sealed partial class RemoveADClaimTypeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.ClaimType, Identity!, Force));
}

public sealed partial class GetADResourcePropertyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.ResourceProperty, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

// New-ADResourceProperty: the value type it links to, an ID of a prefix, an
// underscore and a suffix (the form Microsoft Learn gives the -ID
// parameter), enabled unless -Enabled says otherwise. msDS-ValueTypeReference
// is system-only, so it is set here once.
public sealed partial class NewADResourcePropertyCommand
{
    protected override void ProcessRecord() => Guarded(DisplayName, () =>
    {
        var type = ADTypes.ResourceProperty;
        var plan = ServicesCreationPlan(type, Instance, OtherAttributes);
        var later = Deferred(plan);
        TakeSpecial(plan, "ID", out object? id);
        TakeSpecial(plan, "ResourcePropertyValueType", out object? valueType);
        RefuseSpecial(plan);
        if (valueType == null)
        {
            throw new ArgumentException("ResourcePropertyValueType is required: msDS-ValueTypeReference can only be set when the resource property is created.");
        }
        plan.Replace("msDS-ValueTypeReference", One(DistinguishedNameOf(ADTypes.ResourcePropertyValueType,
            valueType as ADEntity ?? new ADEntity(valueType.ToString() ?? ""), null)));
        if (!Names(plan, "Enabled"))
        {
            plan.Replace("Enabled", TrueFalse(true));
        }
        string cn;
        if (id?.ToString() is { Length: > 0 } given)
        {
            if (ResourcePropertyIdProblem(given) is string problem)
            {
                throw new ArgumentException($"The ID '{given}' is not a resource property ID: {problem}.");
            }
            cn = given;
        }
        else
        {
            string prefix = new string(DisplayName!.Where(char.IsAsciiLetterOrDigit).Take(15).ToArray());
            cn = (prefix.Length > 0 ? prefix : "Property") + "_" + RandomHex(upper: true);
        }
        string parent = DefaultBase(type);
        string rdn = "CN=" + EscapeRdn(cn);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, type.ObjectClass, plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

public sealed partial class SetADResourcePropertyCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.ResourceProperty, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADResourcePropertyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.ResourceProperty, Identity!));
}

public sealed partial class GetADResourcePropertyValueTypeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.ResourcePropertyValueType, Identity, Filter, LDAPFilter, Properties));
}

public sealed partial class GetADResourcePropertyListCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.ResourcePropertyList, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

public sealed partial class NewADResourcePropertyListCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
        NewServicesObject(ADTypes.ResourcePropertyList, Name!, Instance, null, PassThru));
}

public sealed partial class SetADResourcePropertyListCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.ResourcePropertyList, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADResourcePropertyListCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.ResourcePropertyList, Identity!));
}

// Add-ADResourcePropertyListMember and its Remove- twin: the resource
// properties of msDS-MembersOfResourcePropertyList, only those that change
// written, as for group members.
public sealed partial class AddADResourcePropertyListMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeServicesMembers(ADTypes.ResourcePropertyList, Identity!, ADTypes.ResourceProperty, Members, add: true, PassThru));
}

public sealed partial class RemoveADResourcePropertyListMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeServicesMembers(ADTypes.ResourcePropertyList, Identity!, ADTypes.ResourceProperty, Members, add: false, PassThru));
}

public sealed partial class GetADClaimTransformPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.ClaimTransformPolicy, Identity, Filter, LDAPFilter, Properties));
}

// New-ADClaimTransformPolicy: the rules given, or built in one of the four
// forms, kept in msDS-TransformationRules in the document a claims
// transformation policy holds. Samba does not compile them into
// msDS-TransformationRulesCompiled, and neither does SambaAD: their [MS-CTA]
// syntax is not checked here.
public sealed partial class NewADClaimTransformPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.ClaimTransformPolicy;
        var plan = ServicesCreationPlan(type, Instance, null);
        var later = Deferred(plan);
        string rules = TransformRulesOf(plan) ?? ClaimDocuments.AllowAllRules();
        RefuseSpecial(plan);
        plan.Replace("msDS-TransformationRules", One(ClaimDocuments.TransformationDocument(rules)));
        string parent = DefaultBase(type);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, type.ObjectClass, plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

public sealed partial class SetADClaimTransformPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.ClaimTransformPolicy, Identity, Instance, Add, Remove, Replace, Clear, PassThru, (dn, plan) =>
        {
            if (TransformRulesOf(plan) is string rules)
            {
                plan.Replace("msDS-TransformationRules", One(ClaimDocuments.TransformationDocument(rules)));
            }
        }));
}

public sealed partial class RemoveADClaimTransformPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.ClaimTransformPolicy, Identity!));
}

// Set-ADClaimTransformLink: the policy applied to the claims that cross a
// trust, in the trusted domain object's msDS-EgressClaimsTransformationPolicy
// for the trusted role and msDS-IngressClaimsTransformationPolicy for the
// trusting role, the attributes the TrustedPolicy and TrustingPolicy
// properties of Get-ADTrust read.
public sealed partial class SetADClaimTransformLinkCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string trust = DistinguishedNameOf(ADTypes.Trust, Identity!, null);
        if (Policy == null)
        {
            throw new ArgumentException("Policy is required: it names the claims transformation policy to link.");
        }
        string policy = DistinguishedNameOf(ADTypes.ClaimTransformPolicy, Policy, null);
        if (!ShouldProcess(trust, "Set"))
        {
            return;
        }
        var plan = new WritePlan();
        plan.Replace(TransformLinkAttribute(TrustRole), One(policy));
        Apply(trust, plan);
        if (PassThru)
        {
            PassThruAs(ADTypes.Trust, trust);
        }
    });
}

// Clear-ADClaimTransformLink: the policy unlinked from the trust, for the
// role given or for both; with -Policy, only where that policy is linked.
public sealed partial class ClearADClaimTransformLinkCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string trust = DistinguishedNameOf(ADTypes.Trust, Identity!, null);
        string? policy = Policy == null ? null : DistinguishedNameOf(ADTypes.ClaimTransformPolicy, Policy, null);
        var roles = Bound("TrustRole") ? new[] { TrustRole } : new[] { ADTrustRole.Trusted, ADTrustRole.Trusting };
        var attributes = roles.Select(TransformLinkAttribute).ToList();
        var current = ReadEntry(trust, attributes) ?? throw new ADIdentityNotFoundException("Directory object not found");
        var plan = new WritePlan();
        foreach (string attribute in attributes)
        {
            string? linked = current.FirstString(attribute);
            if (linked != null && (policy == null || linked.Equals(policy, StringComparison.OrdinalIgnoreCase)))
            {
                plan.Replace(attribute, NoValue);
            }
        }
        if (!ShouldProcess(trust, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(trust, plan);
        }
        if (PassThru)
        {
            PassThruAs(ADTypes.Trust, trust);
        }
    });
}

public abstract partial class ADCmdlet
{
    protected static string TransformLinkAttribute(ADTrustRole role) =>
        role == ADTrustRole.Trusted ? "msDS-EgressClaimsTransformationPolicy" : "msDS-IngressClaimsTransformationPolicy";

    // New- of an object of the Services container named by -Name, with no
    // rule of its own beyond the properties: resource property lists and
    // central access rules.
    protected string? NewServicesObject(ADType type, string name, ADEntity? template, System.Collections.Hashtable? otherAttributes,
                                        bool passThru, Action<WritePlan>? fill = null)
    {
        var plan = ServicesCreationPlan(type, template, otherAttributes);
        var later = Deferred(plan);
        fill?.Invoke(plan);
        RefuseSpecial(plan);
        string parent = DefaultBase(type);
        string rdn = "CN=" + EscapeRdn(name);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return null;
        }
        string dn = CreateObject(rdn, parent, type.ObjectClass, plan);
        Apply(dn, later);
        if (passThru)
        {
            PassThruAs(type, dn);
        }
        return dn;
    }

    // Add- and Remove- of the members of a list of the Services container:
    // only the values that change are written.
    protected void ChangeServicesMembers(ADType type, ADEntity identity, ADType memberType, IEnumerable<ADEntity>? members, bool add,
                                         bool passThru)
    {
        string dn = DistinguishedNameOf(type, identity, null);
        var names = (members ?? Enumerable.Empty<ADEntity>()).Select(m => DistinguishedNameOf(memberType, m, null)).ToList();
        if (!ShouldProcess(dn, "Set"))
        {
            return;
        }
        string attribute = type == ADTypes.CentralAccessPolicy ? "msAuthz-MemberRulesInCentralAccessPolicy" : "msDS-MembersOfResourcePropertyList";
        ChangeMembers(dn, names, add, strict: false, attribute: attribute);
        if (passThru)
        {
            PassThruAs(type, dn);
        }
    }
}
