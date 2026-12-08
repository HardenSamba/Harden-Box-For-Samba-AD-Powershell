using System;
using System.Linq;
using SambaAD.Management;

namespace SambaAD.Data;

// The objects of Dynamic Access Control and of authentication policies, all in
// the Services container of the configuration partition: claim types,
// resource properties and their lists and value types, claims transformation
// policies, central access rules and policies under CN=Claims Configuration,
// and authentication policies and silos under CN=AuthN Policy Configuration.
// Microsoft publishes no default property set for them; each type shows the
// object's own properties and those its New- cmdlet sets, with the links
// that name the objects using it.
public static partial class ADTypes
{
    private const string ClaimsConfiguration = "CN=Claims Configuration,CN=Services";
    private const string AuthNConfiguration = "CN=AuthN Policy Configuration,CN=Services";

    // A claim type's relative name is its ID; -Identity takes its display
    // name too, as Microsoft's examples name claim types ("Title").
    public static readonly ADType ClaimType = Build("ADClaimType", new[] { "ADClaimType", "ADObject" },
        "msDS-ClaimType", "(objectClass=msDS-ClaimType)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("AppliesToClasses", "msDS-ClaimTypeAppliesToClass", true, e => Strings(e, "msDS-ClaimTypeAppliesToClass")),
            Text("Description", "description", true),
            Text("DisplayName", "displayName", true),
            Def("Enabled", new[] { "Enabled" }, true, e => Flag(e, "Enabled")),
            Def("ID", new[] { "cn" }, true, e => e.FirstString("cn") ?? RdnValue(e.DistinguishedName)),
            Def("IsSingleValued", new[] { "msDS-ClaimIsSingleValued" }, true, e => Flag(e, "msDS-ClaimIsSingleValued")),
            Def("RestrictValues", new[] { "msDS-ClaimIsValueSpaceRestricted" }, true, e => Flag(e, "msDS-ClaimIsValueSpaceRestricted")),
            Text("SourceAttribute", "msDS-ClaimAttributeSource", true),
            Def("SourceOID", new[] { "msDS-ClaimSource", "msDS-ClaimSourceType" }, true,
                e => SourceType(e, "Certificate") ? e.FirstString("msDS-ClaimSource") : null),
            Def("SourceTransformPolicy", new[] { "msDS-ClaimSourceType" }, true, e => SourceType(e, "TransformPolicy")),
            Def("SuggestedValues", new[] { "msDS-ClaimPossibleValues" }, true,
                e => ClaimDocuments.SuggestedValues(e.FirstString("msDS-ClaimPossibleValues"))),
            Def("ValueType", new[] { "msDS-ClaimValueType" }, true, e => ClaimValueType(e)),
        }), container: ADContainer.Configuration, baseRdn: "CN=Claim Types," + ClaimsConfiguration, displayNameIdentity: true);

    public static readonly ADType ResourceProperty = Build("ADResourceProperty", new[] { "ADResourceProperty", "ADObject" },
        "msDS-ResourceProperty", "(objectClass=msDS-ResourceProperty)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("AppliesToResourceTypes", "msDS-AppliesToResourceTypes", true, e => Strings(e, "msDS-AppliesToResourceTypes")),
            Text("Description", "description", true),
            Text("DisplayName", "displayName", true),
            Def("Enabled", new[] { "Enabled" }, true, e => Flag(e, "Enabled")),
            Def("ID", new[] { "cn" }, true, e => e.FirstString("cn") ?? RdnValue(e.DistinguishedName)),
            Def("IsSecured", new[] { "msDS-IsUsedAsResourceSecurityAttribute" }, true, e => Flag(e, "msDS-IsUsedAsResourceSecurityAttribute")),
            Text("ResourcePropertyValueType", "msDS-ValueTypeReference", true),
            Text("SharesValuesWith", "msDS-ClaimSharesPossibleValuesWith", true),
            Def("SuggestedValues", new[] { "msDS-ClaimPossibleValues" }, true,
                e => ClaimDocuments.SuggestedValues(e.FirstString("msDS-ClaimPossibleValues"))),
        }), container: ADContainer.Configuration, baseRdn: "CN=Resource Properties," + ClaimsConfiguration, displayNameIdentity: true);

    public static readonly ADType ResourcePropertyList = Build("ADResourcePropertyList", new[] { "ADResourcePropertyList", "ADObject" },
        "msDS-ResourcePropertyList", "(objectClass=msDS-ResourcePropertyList)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Multi("Members", "msDS-MembersOfResourcePropertyList", true, e => Strings(e, "msDS-MembersOfResourcePropertyList")),
        }), container: ADContainer.Configuration, baseRdn: "CN=Resource Property Lists," + ClaimsConfiguration);

    public static readonly ADType ResourcePropertyValueType = Build("ADResourcePropertyValueType",
        new[] { "ADResourcePropertyValueType", "ADObject" },
        "msDS-ValueType", "(objectClass=msDS-ValueType)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Text("DisplayName", "displayName", true),
            Def("IsSingleValued", new[] { "msDS-ClaimIsSingleValued" }, true, e => Flag(e, "msDS-ClaimIsSingleValued")),
            Def("RestrictValues", new[] { "msDS-ClaimIsValueSpaceRestricted" }, true, e => Flag(e, "msDS-ClaimIsValueSpaceRestricted")),
            Multi("ResourceProperties", "msDS-ValueTypeReferenceBL", true, e => Strings(e, "msDS-ValueTypeReferenceBL")),
            Def("ValueType", new[] { "msDS-ClaimValueType" }, true, e => ClaimValueType(e)),
        }), container: ADContainer.Configuration, baseRdn: "CN=Value Types," + ClaimsConfiguration, displayNameIdentity: true);

    public static readonly ADType ClaimTransformPolicy = Build("ADClaimTransformPolicy", new[] { "ADClaimTransformPolicy", "ADObject" },
        "msDS-ClaimsTransformationPolicyType", "(objectClass=msDS-ClaimsTransformationPolicyType)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Multi("IncomingTrust", "msDS-TDOIngressBL", true, e => Strings(e, "msDS-TDOIngressBL")),
            Multi("OutgoingTrust", "msDS-TDOEgressBL", true, e => Strings(e, "msDS-TDOEgressBL")),
            new PropertyDefinition("Rule", new[] { "msDS-TransformationRules" }, true,
                e => ClaimDocuments.TransformationRules(e.FirstString("msDS-TransformationRules")))
            {
                FilterNote = "the rules are stored inside the XML document of msDS-TransformationRules",
            },
        }), container: ADContainer.Configuration, baseRdn: "CN=Claims Transformation Policies," + ClaimsConfiguration);

    // The conditions and permissions of a central access rule are SDDL text
    // in Unicode string attributes ([MS-ADA2] msAuthz-EffectiveSecurityPolicy).
    public static readonly ADType CentralAccessRule = Build("ADCentralAccessRule", new[] { "ADCentralAccessRule", "ADObject" },
        "msAuthz-CentralAccessRule", "(objectClass=msAuthz-CentralAccessRule)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("CurrentAcl", "msAuthz-EffectiveSecurityPolicy", true),
            Text("Description", "description", true),
            Text("ProposedAcl", "msAuthz-ProposedSecurityPolicy", true),
            Text("ResourceCondition", "msAuthz-ResourceCondition", true),
        }), container: ADContainer.Configuration, baseRdn: "CN=Central Access Rules," + ClaimsConfiguration);

    public static readonly ADType CentralAccessPolicy = Build("ADCentralAccessPolicy", new[] { "ADCentralAccessPolicy", "ADObject" },
        "msAuthz-CentralAccessPolicy", "(objectClass=msAuthz-CentralAccessPolicy)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Multi("Members", "msAuthz-MemberRulesInCentralAccessPolicy", true, e => Strings(e, "msAuthz-MemberRulesInCentralAccessPolicy")),
            Def("PolicyID", new[] { "msAuthz-CentralAccessPolicyID" }, true, e => Decoded(e, "msAuthz-CentralAccessPolicyID")),
        }), container: ADContainer.Configuration, baseRdn: "CN=Central Access Policies," + ClaimsConfiguration);

    public static readonly ADType AuthenticationPolicy = Build("ADAuthenticationPolicy", new[] { "ADAuthenticationPolicy", "ADObject" },
        "msDS-AuthNPolicy", "(objectClass=msDS-AuthNPolicy)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("AppliesTo", "msDS-AssignedAuthNPolicyBL", true, e => Strings(e, "msDS-AssignedAuthNPolicyBL")),
            DescriptorText("ComputerAllowedToAuthenticateTo", "msDS-ComputerAllowedToAuthenticateTo"),
            Def("ComputerTGTLifetimeMins", new[] { "msDS-ComputerTGTLifetime" }, true, e => Minutes(e, "msDS-ComputerTGTLifetime")),
            Text("Description", "description", true),
            Def("Enforce", new[] { "msDS-AuthNPolicyEnforced" }, true, e => Flag(e, "msDS-AuthNPolicyEnforced")),
            Def("RollingNTLMSecret", new[] { "msDS-StrongNTLMPolicy" }, true,
                e => int.TryParse(e.FirstString("msDS-StrongNTLMPolicy"), out int p) && Enum.IsDefined(typeof(ADStrongNTLMPolicyType), p)
                    ? (ADStrongNTLMPolicyType)p : null),
            Def("ServiceAllowedNTLMNetworkAuthentication", new[] { "msDS-ServiceAllowedNTLMNetworkAuthentication" }, true,
                e => Flag(e, "msDS-ServiceAllowedNTLMNetworkAuthentication")),
            DescriptorText("ServiceAllowedToAuthenticateFrom", "msDS-ServiceAllowedToAuthenticateFrom"),
            DescriptorText("ServiceAllowedToAuthenticateTo", "msDS-ServiceAllowedToAuthenticateTo"),
            Def("ServiceTGTLifetimeMins", new[] { "msDS-ServiceTGTLifetime" }, true, e => Minutes(e, "msDS-ServiceTGTLifetime")),
            Def("UserAllowedNTLMNetworkAuthentication", new[] { "msDS-UserAllowedNTLMNetworkAuthentication" }, true,
                e => Flag(e, "msDS-UserAllowedNTLMNetworkAuthentication")),
            DescriptorText("UserAllowedToAuthenticateFrom", "msDS-UserAllowedToAuthenticateFrom"),
            DescriptorText("UserAllowedToAuthenticateTo", "msDS-UserAllowedToAuthenticateTo"),
            Def("UserTGTLifetimeMins", new[] { "msDS-UserTGTLifetime" }, true, e => Minutes(e, "msDS-UserTGTLifetime")),
        }), container: ADContainer.Configuration, baseRdn: "CN=AuthN Policies," + AuthNConfiguration);

    public static readonly ADType AuthenticationPolicySilo = Build("ADAuthenticationPolicySilo",
        new[] { "ADAuthenticationPolicySilo", "ADObject" },
        "msDS-AuthNPolicySilo", "(objectClass=msDS-AuthNPolicySilo)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("AppliesTo", "msDS-AssignedAuthNPolicySiloBL", true, e => Strings(e, "msDS-AssignedAuthNPolicySiloBL")),
            Text("ComputerAuthenticationPolicy", "msDS-ComputerAuthNPolicy", true),
            Text("Description", "description", true),
            Def("Enforce", new[] { "msDS-AuthNPolicySiloEnforced" }, true, e => Flag(e, "msDS-AuthNPolicySiloEnforced")),
            Multi("Members", "msDS-AuthNPolicySiloMembers", true, e => Strings(e, "msDS-AuthNPolicySiloMembers")),
            Text("ServiceAuthenticationPolicy", "msDS-ServiceAuthNPolicy", true),
            Text("UserAuthenticationPolicy", "msDS-UserAuthNPolicy", true),
        }), container: ADContainer.Configuration, baseRdn: "CN=AuthN Silos," + AuthNConfiguration);

    // A TGT lifetime as the minutes the Windows module shows: the attribute
    // holds 100-nanosecond units, 600000000 to the minute.
    public const long TicksPerMinute = 600_000_000;

    private static object? Minutes(DirectoryEntry entry, string attribute) =>
        long.TryParse(entry.FirstString(attribute), out long ticks) ? (int)Math.Min(ticks / TicksPerMinute, int.MaxValue) : null;

    // Whether a claim type's msDS-ClaimSourceType is the one named.
    private static bool SourceType(DirectoryEntry entry, string sourceType) =>
        string.Equals(entry.FirstString("msDS-ClaimSourceType"), sourceType, StringComparison.OrdinalIgnoreCase);

    // msDS-ClaimValueType as the claim value type it numbers
    // (CLAIM_SECURITY_ATTRIBUTE_TYPE, [MS-DTYP] 2.4.10.1).
    private static object? ClaimValueType(DirectoryEntry entry) =>
        long.TryParse(entry.FirstString("msDS-ClaimValueType"), out long type)
            ? Enum.IsDefined(typeof(ADClaimValueType), (int)type) ? (ADClaimValueType)(int)type : type
            : null;

    // A security descriptor attribute of an authentication policy, shown as
    // its SDDL text; the cmdlet that reads it converts it with the domain's
    // SID.
    private static PropertyDefinition DescriptorText(string name, string attribute) =>
        new(name, new[] { attribute }, true, e => e.ValuesOf(attribute).FirstOrDefault() is byte[] bytes ? new StoredDescriptor(bytes) : null)
        {
            FilterNote = "it is a security descriptor, stored in its binary form",
        };
}

// A security descriptor read from an attribute, before the cmdlet that read it
// writes it as SDDL text.
public sealed class StoredDescriptor
{
    public byte[] Bytes { get; }

    public StoredDescriptor(byte[] bytes) => Bytes = bytes;
}
