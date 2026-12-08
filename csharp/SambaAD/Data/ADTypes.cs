using System;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Management;

namespace SambaAD.Data;

// One property a cmdlet's objects carry: its name as the Windows module shows
// it, the LDAP attributes it is read from, whether it is in the default set,
// and how its value is computed from the entry.
public sealed class PropertyDefinition
{
    public string Name { get; }
    public string[] Attributes { get; }
    public bool IsDefault { get; }
    public Func<DirectoryEntry, object?> Read { get; }

    // Whether the attributes are those of the type's companion object, such
    // as the NTDS Site Settings object of a site, rather than its own.
    public bool OnCompanion { get; init; }

    // Why -Filter cannot test the property, when no attribute stores it as
    // the property shows it; null when it can.
    public string? FilterNote { get; init; }

    public PropertyDefinition(string name, string[] attributes, bool isDefault, Func<DirectoryEntry, object?> read)
    {
        Name = name;
        Attributes = attributes;
        IsDefault = isDefault;
        Read = read;
    }
}

// The shape of one object type: its type name, the LDAP class it reads, the
// filter that selects it, the identity forms it accepts, and its properties.
public sealed class ADType
{
    public string Name { get; }
    public Type ClrType { get; }
    public string[] TypeNames { get; }
    public string ObjectClass { get; }
    public string ClassFilter { get; }
    public bool AcceptsAccountName { get; }
    public bool AcceptsSid { get; }
    public string NameAttribute { get; }
    public string AccountSuffix { get; init; } = "";
    public ADContainer Container { get; init; } = ADContainer.Domain;

    // The container of the partition the type's objects are searched under
    // when no base is named, relative to it, such as CN=Sites; empty for the
    // partition itself.
    public string BaseRdn { get; init; } = "";

    // The relative name of the child object that holds some of the type's
    // properties, such as CN=NTDS Site Settings under a site; null for none.
    public string? CompanionRdn { get; init; }

    // Whether a name given as -Identity may also be the object's display
    // name, as for claim types and resource properties, whose relative name
    // is their generated ID.
    public bool DisplayNameIdentity { get; init; }
    public IReadOnlyList<PropertyDefinition> Properties { get; }
    private readonly Dictionary<string, PropertyDefinition> byName;

    public ADType(string name, string[] typeNames, string objectClass, string classFilter, bool acceptsAccountName,
                  bool acceptsSid, string nameAttribute, IEnumerable<PropertyDefinition> properties)
    {
        Name = name;
        ClrType = typeof(ADEntity).Assembly.GetType("SambaAD.Management." + name)
                  ?? throw new InvalidOperationException($"No .NET type for {name}.");
        TypeNames = typeNames;
        ObjectClass = objectClass;
        ClassFilter = classFilter;
        AcceptsAccountName = acceptsAccountName;
        AcceptsSid = acceptsSid;
        NameAttribute = nameAttribute;
        Properties = properties.ToList();
        byName = new Dictionary<string, PropertyDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in Properties)
        {
            byName.TryAdd(property.Name, property);
        }
    }

    public PropertyDefinition? Property(string name) =>
        byName.TryGetValue(name, out var property) ? property : null;

    public IEnumerable<PropertyDefinition> Defaults => Properties.Where(p => p.IsDefault);
}

// The partition where a type's objects live, searched when no base is named.
public enum ADContainer
{
    Domain,
    Configuration,
}

// The object types of the module and their properties, the default and the
// extended ones, after the property tables Microsoft publishes for its
// ActiveDirectory module (about_ActiveDirectory_ObjectModel).
public static partial class ADTypes
{
    private const string Ns = "SambaAD.Management.";
    private const string MsNs = "Microsoft.ActiveDirectory.Management.";

    public static readonly ADType Object = Build("ADObject", new[] { "ADObject" }, "", "(objectClass=*)", false, false, "name",
        ObjectProperties(defaults: true));

    public static readonly ADType OrganizationalUnit = Build("ADOrganizationalUnit", new[] { "ADOrganizationalUnit", "ADObject" },
        "organizationalUnit", "(objectClass=organizationalUnit)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("City", "l", true), Text("Country", "c", true), Text("ManagedBy", "managedBy", true),
            Text("PostalCode", "postalCode", true), Text("State", "st", true), Text("StreetAddress", "street", true),
            Multi("LinkedGroupPolicyObjects", "gPLink", true, e => GpLinks(e.FirstString("gPLink"))),
            Text("Description", "description"), Text("DisplayName", "displayName"),
        }));

    public static readonly ADType Group = Build("ADGroup", new[] { "ADGroup", "ADPrincipal", "ADObject" },
        "group", "(objectClass=group)", true, true, "name",
        PrincipalProperties().Concat(new[]
        {
            Def("GroupCategory", new[] { "groupType" }, true, e => GroupCategory(e)),
            Def("GroupScope", new[] { "groupType" }, true, e => GroupScope(e)),
            Text("Description", "description"), Text("DisplayName", "displayName"), Text("ManagedBy", "managedBy"),
            Multi("Members", "member", false, e => Strings(e, "member")),
            Multi("MemberOf", "memberOf", false, e => Strings(e, "memberOf")),
            Text("HomePage", "wWWHomePage"),
        }));

    public static readonly ADType Computer = Build("ADComputer", new[] { "ADComputer", "ADAccount", "ADPrincipal", "ADObject" },
        "computer", "(&(objectClass=computer)(!(objectClass=msDS-ManagedServiceAccount))(!(objectClass=msDS-GroupManagedServiceAccount)))", true, true, "name",
        AccountProperties().Concat(new[]
        {
            Text("DNSHostName", "dNSHostName", true),
            Text("UserPrincipalName", "userPrincipalName", true),
            Text("OperatingSystem", "operatingSystem"), Text("OperatingSystemVersion", "operatingSystemVersion"),
            Text("OperatingSystemServicePack", "operatingSystemServicePack"), Text("Location", "location"),
            Text("OperatingSystemHotfix", "operatingSystemHotfix"),
            Text("ManagedBy", "managedBy"), Multi("ServicePrincipalNames", "servicePrincipalName", false, e => Strings(e, "servicePrincipalName")),
            Multi("IPv4Address", "dNSHostName", false, e => null),
        }), accountSuffix: "$");

    public static readonly ADType User = Build("ADUser", new[] { "ADUser", "ADAccount", "ADPrincipal", "ADObject" },
        "user", "(&(objectClass=user)(!(objectClass=computer)))", true, true, "name",
        AccountProperties().Concat(new[]
        {
            Text("GivenName", "givenName", true), Text("Surname", "sn", true),
            Text("UserPrincipalName", "userPrincipalName", true),
            Text("City", "l"), Text("Company", "company"), Text("Country", "c"), Text("Department", "department"),
            Text("Division", "division"), Text("EmailAddress", "mail"), Text("EmployeeID", "employeeID"),
            Text("EmployeeNumber", "employeeNumber"), Text("Fax", "facsimileTelephoneNumber"),
            Text("HomeDirectory", "homeDirectory"), Text("HomeDrive", "homeDrive"), Text("HomePage", "wWWHomePage"),
            Text("HomePhone", "homePhone"), Text("Initials", "initials"), Text("Manager", "manager"),
            Text("MobilePhone", "mobile"), Text("Office", "physicalDeliveryOfficeName"),
            Text("OfficePhone", "telephoneNumber"), Text("Organization", "o"), Text("OtherName", "middleName"),
            Text("POBox", "postOfficeBox"), Text("PostalCode", "postalCode"), Text("ProfilePath", "profilePath"),
            Text("ScriptPath", "scriptPath"), Text("State", "st"), Text("StreetAddress", "streetAddress"),
            Text("Title", "title"), Text("LogonWorkstations", "userWorkstations"),
        }));

    public static readonly ADType ServiceAccount = Build("ADServiceAccount", new[] { "ADServiceAccount", "ADAccount", "ADPrincipal", "ADObject" },
        "msDS-GroupManagedServiceAccount", "(|(objectClass=msDS-GroupManagedServiceAccount)(objectClass=msDS-ManagedServiceAccount))",
        true, true, "name",
        AccountProperties().Concat(new[]
        {
            Text("UserPrincipalName", "userPrincipalName", true),
            Multi("HostComputers", "msDS-HostServiceAccountBL", true, e => Strings(e, "msDS-HostServiceAccountBL")),
            Text("DNSHostName", "dNSHostName"),
            Multi("PrincipalsAllowedToRetrieveManagedPassword", "msDS-GroupMSAMembership", false, e => Trustees(e, "msDS-GroupMSAMembership")),
            Multi("PrincipalsAllowedToDelegateToAccount", "msDS-AllowedToActOnBehalfOfOtherIdentity", false,
                  e => Trustees(e, "msDS-AllowedToActOnBehalfOfOtherIdentity")),
            Def("ManagedPasswordIntervalInDays", new[] { "msDS-ManagedPasswordInterval" }, false, e => Decoded(e, "msDS-ManagedPasswordInterval")),
        }), accountSuffix: "$");

    public static readonly ADType FineGrainedPasswordPolicy = Build("ADFineGrainedPasswordPolicy", new[] { "ADFineGrainedPasswordPolicy", "ADObject" },
        "msDS-PasswordSettings", "(objectClass=msDS-PasswordSettings)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("AppliesTo", "msDS-PSOAppliesTo", true, e => Strings(e, "msDS-PSOAppliesTo")),
            Def("ComplexityEnabled", new[] { "msDS-PasswordComplexityEnabled" }, true, e => Flag(e, "msDS-PasswordComplexityEnabled")),
            Def("LockoutDuration", new[] { "msDS-LockoutDuration" }, true, e => Interval(e, "msDS-LockoutDuration")),
            Def("LockoutObservationWindow", new[] { "msDS-LockoutObservationWindow" }, true, e => Interval(e, "msDS-LockoutObservationWindow")),
            Def("LockoutThreshold", new[] { "msDS-LockoutThreshold" }, true, e => Decoded(e, "msDS-LockoutThreshold")),
            Def("MaxPasswordAge", new[] { "msDS-MaximumPasswordAge" }, true, e => Interval(e, "msDS-MaximumPasswordAge")),
            Def("MinPasswordAge", new[] { "msDS-MinimumPasswordAge" }, true, e => Interval(e, "msDS-MinimumPasswordAge")),
            Def("MinPasswordLength", new[] { "msDS-MinimumPasswordLength" }, true, e => Decoded(e, "msDS-MinimumPasswordLength")),
            Def("PasswordHistoryCount", new[] { "msDS-PasswordHistoryLength" }, true, e => Decoded(e, "msDS-PasswordHistoryLength")),
            Def("Precedence", new[] { "msDS-PasswordSettingsPrecedence" }, true, e => Decoded(e, "msDS-PasswordSettingsPrecedence")),
            Def("ReversibleEncryptionEnabled", new[] { "msDS-PasswordReversibleEncryptionEnabled" }, true, e => Flag(e, "msDS-PasswordReversibleEncryptionEnabled")),
            Text("Description", "description"), Text("DisplayName", "displayName"),
        }));

    public static readonly ADType OptionalFeature = Build("ADOptionalFeature", new[] { "ADOptionalFeature", "ADObject" },
        "msDS-OptionalFeature", "(objectClass=msDS-OptionalFeature)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Multi("EnabledScopes", "msDS-EnabledFeatureBL", true, e => Strings(e, "msDS-EnabledFeatureBL")),
            Def("FeatureGUID", new[] { "msDS-OptionalFeatureGUID" }, true, e => e.ValuesOf("msDS-OptionalFeatureGUID").FirstOrDefault() is byte[] b && b.Length == 16 ? new Guid(b) : null),
            Def("FeatureScope", new[] { "msDS-OptionalFeatureFlags" }, true, e => FeatureScope(e)),
            Def("IsDisableable", new[] { "msDS-OptionalFeatureFlags" }, true, e => int.TryParse(e.FirstString("msDS-OptionalFeatureFlags"), out int f) ? (f & 0x4) != 0 : null),
            Def("RequiredDomainMode", new[] { "msDS-RequiredDomainBehaviorVersion" }, true, e => DomainMode(e.FirstString("msDS-RequiredDomainBehaviorVersion"))),
            Def("RequiredForestMode", new[] { "msDS-RequiredForestBehaviorVersion" }, true, e => ForestMode(e.FirstString("msDS-RequiredForestBehaviorVersion"))),
        }), container: ADContainer.Configuration);

    public static readonly ADType Trust = Build("ADTrust", new[] { "ADTrust", "ADObject" },
        "trustedDomain", "(objectClass=trustedDomain)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Def("Direction", new[] { "trustDirection" }, true, e => int.TryParse(e.FirstString("trustDirection"), out int d) ? d switch { 1 => "Inbound", 2 => "Outbound", 3 => "BiDirectional", _ => "Disabled" } : null),
            Def("TrustType", new[] { "trustType" }, true, e => int.TryParse(e.FirstString("trustType"), out int t) ? t switch { 1 => "DownLevel", 2 => "Uplevel", 3 => "MIT", 4 => "DCE", _ => "Unknown" } : null),
            Def("TrustAttributes", new[] { "trustAttributes" }, true, e => Decoded(e, "trustAttributes")),
            Def("Target", new[] { "trustPartner" }, true, e => e.FirstString("trustPartner")),
            Def("Source", new[] { "distinguishedName" }, true, e => ParentDomain(e.DistinguishedName)),
            Def("ForestTransitive", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x8)),
            Def("IntraForest", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x20)),
            Def("DisallowTransivity", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x1)),
            Def("UplevelOnly", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x2)),
            Def("SIDFilteringQuarantined", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x4)),
            Def("SelectiveAuthentication", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x10)),
            Def("SIDFilteringForestAware", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x40)),
            Def("TGTDelegation", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x800)),
            Def("UsesAESKeys", new[] { "msDS-SupportedEncryptionTypes" }, true, e => int.TryParse(e.FirstString("msDS-SupportedEncryptionTypes"), out int k) ? (k & 0x18) != 0 : false),
            Def("UsesRC4Encryption", new[] { "trustAttributes" }, true, e => TrustFlag(e, 0x80)),
            Text("TrustedPolicy", "msDS-EgressClaimsTransformationPolicy", true),
            Text("TrustingPolicy", "msDS-IngressClaimsTransformationPolicy", true),
            Def("IsTreeParent", new[] { "trustAttributes" }, true, e => null),
            Def("IsTreeRoot", new[] { "trustAttributes" }, true, e => null),
        }));

    // Any security principal, as Get-ADGroupMember and the subject cmdlets
    // return it.
    public static readonly ADType Principal = Build("ADPrincipal", new[] { "ADPrincipal", "ADObject" },
        "", "(objectSid=*)", true, true, "name", PrincipalProperties());

    // An account of any kind, with the properties Search-ADAccount shows.
    public static readonly ADType Account = Build("ADAccount", new[] { "ADAccount", "ADPrincipal", "ADObject" },
        "user", "(objectClass=user)", true, true, "name",
        Promote(AccountProperties().Append(Text("UserPrincipalName", "userPrincipalName")),
                "AccountExpirationDate", "LastLogonDate", "LockedOut", "PasswordExpired", "PasswordNeverExpires",
                "UserPrincipalName"), accountSuffix: "$");

    // The types built from several reads, whose properties a cmdlet fills itself.
    public static readonly ADType Domain = Build("ADDomain", new[] { "ADDomain", "ADPartition", "ADObject" },
        "domainDNS", "(objectClass=domainDNS)", false, false, "name", Array.Empty<PropertyDefinition>());

    public static readonly ADType Forest = Build("ADForest", new[] { "ADForest" },
        "crossRefContainer", "(objectClass=crossRefContainer)", false, false, "name", Array.Empty<PropertyDefinition>());

    public static readonly ADType DomainController = Build("ADDomainController", new[] { "ADDomainController", "ADDirectoryServer" },
        "server", "(objectClass=server)", false, false, "name", Array.Empty<PropertyDefinition>());

    public static readonly ADType DefaultDomainPasswordPolicy = Build("ADDefaultDomainPasswordPolicy", new[] { "ADDefaultDomainPasswordPolicy" },
        "domainDNS", "(objectClass=domainDNS)", false, false, "name", new[]
        {
            Def("ComplexityEnabled", new[] { "pwdProperties" }, true, e => int.TryParse(e.FirstString("pwdProperties"), out int p) ? (p & 0x1) != 0 : null),
            Def("DistinguishedName", new[] { "distinguishedName" }, true, e => e.DistinguishedName),
            Def("LockoutDuration", new[] { "lockoutDuration" }, true, e => Interval(e, "lockoutDuration")),
            Def("LockoutObservationWindow", new[] { "lockOutObservationWindow" }, true, e => Interval(e, "lockOutObservationWindow")),
            Def("LockoutThreshold", new[] { "lockoutThreshold" }, true, e => Decoded(e, "lockoutThreshold")),
            Def("MaxPasswordAge", new[] { "maxPwdAge" }, true, e => Interval(e, "maxPwdAge")),
            Def("MinPasswordAge", new[] { "minPwdAge" }, true, e => Interval(e, "minPwdAge")),
            Def("MinPasswordLength", new[] { "minPwdLength" }, true, e => Decoded(e, "minPwdLength")),
            Def("objectClass", new[] { "objectClass" }, true, e => e.ValuesOf("objectClass").OfType<string>().ToArray()),
            Def("objectGuid", new[] { "objectGUID" }, true, e => Decoded(e, "objectGUID")),
            Def("PasswordHistoryCount", new[] { "pwdHistoryLength" }, true, e => Decoded(e, "pwdHistoryLength")),
            Def("ReversibleEncryptionEnabled", new[] { "pwdProperties" }, true, e => int.TryParse(e.FirstString("pwdProperties"), out int p) ? (p & 0x10) != 0 : null),
        });

    // The Booleans of a site that the options of its NTDS Site Settings
    // object hold, with their bit ([MS-ADTS] 6.1.1.2.2.1.1; 0x800 and 0x1000,
    // NTDSSETTINGS_OPT_W2K3_IGNORE_SCHEDULES and _W2K3_BRIDGES_REQUIRED, from
    // the public ntdsapi.h) and whether $true clears the bit rather than sets it.
    public static readonly (string Name, int Bit, bool Inverted)[] SiteOptions =
    {
        ("AutomaticInterSiteTopologyGenerationEnabled", 0x10, true),
        ("AutomaticTopologyGenerationEnabled", 0x1, true),
        ("RedundantServerTopologyEnabled", 0x400, false),
        ("ScheduleHashingEnabled", 0x200, false),
        ("TopologyCleanupEnabled", 0x2, true),
        ("TopologyDetectStaleEnabled", 0x8, true),
        ("TopologyMinimumHopsEnabled", 0x4, true),
        ("UniversalGroupCachingEnabled", 0x20, false),
        ("WindowsServer2000BridgeheadSelectionMethodEnabled", 0x100, false),
        ("WindowsServer2000KCCISTGSelectionBehaviorEnabled", 0x80, false),
        ("WindowsServer2003KCCBehaviorEnabled", 0x40, false),
        ("WindowsServer2003KCCIgnoreScheduleEnabled", 0x800, false),
        ("WindowsServer2003KCCSiteLinkBridgingEnabled", 0x1000, false),
    };

    // The topology objects of the configuration partition. A site keeps its
    // replication settings on its NTDS Site Settings child ([MS-ADTS]
    // 6.1.1.2.2.1.1): the options bits, the inter-site topology generator, the
    // schedule and the preferred site for universal group caching.
    public static readonly ADType ReplicationSite = Build("ADReplicationSite", new[] { "ADReplicationSite", "ADObject" },
        "site", "(objectClass=site)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Text("ManagedBy", "managedBy", true),
        }).Concat(SiteOptions.Select(o => SiteOption(o.Name, o.Bit, o.Inverted))).Concat(new[]
        {
            Settings("InterSiteTopologyGenerator", "interSiteTopologyGenerator", s => s.FirstString("interSiteTopologyGenerator")),
            Settings("ReplicationSchedule", "schedule", s => Schedule(s)),
            Settings("UniversalGroupCachingRefreshSite", "msDS-Preferred-GC-Site", s => s.FirstString("msDS-Preferred-GC-Site")),
        }), container: ADContainer.Configuration, baseRdn: "CN=Sites", companionRdn: "CN=NTDS Site Settings");

    public static readonly ADType ReplicationSubnet = Build("ADReplicationSubnet", new[] { "ADReplicationSubnet", "ADObject" },
        "subnet", "(objectClass=subnet)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Location", "location", true),
            Text("Site", "siteObject", true),
            Text("Description", "description"),
        }), container: ADContainer.Configuration, baseRdn: "CN=Subnets,CN=Sites");

    public static readonly ADType ReplicationSiteLink = Build("ADReplicationSiteLink", new[] { "ADReplicationSiteLink", "ADObject" },
        "siteLink", "(objectClass=siteLink)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Def("Cost", new[] { "cost" }, true, e => Number(e, "cost")),
            Def("ReplicationFrequencyInMinutes", new[] { "replInterval" }, true, e => Number(e, "replInterval")),
            Multi("SitesIncluded", "siteList", true, e => Strings(e, "siteList")),
            Text("Description", "description"),
            Transport(),
            Def("ReplicationSchedule", new[] { "schedule" }, false, e => Schedule(e)),
        }), container: ADContainer.Configuration, baseRdn: "CN=Inter-Site Transports,CN=Sites");

    public static readonly ADType ReplicationSiteLinkBridge = Build("ADReplicationSiteLinkBridge",
        new[] { "ADReplicationSiteLinkBridge", "ADObject" },
        "siteLinkBridge", "(objectClass=siteLinkBridge)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("Description", "description", true),
            Multi("SiteLinksIncluded", "siteLinkList", true, e => Strings(e, "siteLinkList")),
            Transport(),
        }), container: ADContainer.Configuration, baseRdn: "CN=Inter-Site Transports,CN=Sites");

    // A connection lies under the NTDS Settings object of the server that
    // replicates through it; NTDSCONN_OPT_IS_GENERATED, bit 0x1 of options,
    // marks one the KCC made ([MS-ADTS] 6.1.1.2.2.1.2.1.1).
    public static readonly ADType ReplicationConnection = Build("ADReplicationConnection",
        new[] { "ADReplicationConnection", "ADObject" },
        "nTDSConnection", "(objectClass=nTDSConnection)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Def("AutoGenerated", new[] { "options" }, true, e => Number(e, "options") is int o ? (o & 0x1) != 0 : null),
            Text("ReplicateFromDirectoryServer", "fromServer", true),
            new PropertyDefinition("ReplicateToDirectoryServer", Array.Empty<string>(), true, e => ParentOf(e.DistinguishedName))
            {
                FilterNote = "it is the NTDS Settings object the connection lies under, not an attribute",
            },
            Def("ReplicationSchedule", new[] { "schedule" }, false, e => Schedule(e)),
        }), container: ADContainer.Configuration, baseRdn: "CN=Sites");

    public static IEnumerable<ADType> All => new[]
    {
        Object, OrganizationalUnit, Group, Computer, User, ServiceAccount, FineGrainedPasswordPolicy, OptionalFeature, Trust,
        ReplicationSite, ReplicationSubnet, ReplicationSiteLink, ReplicationSiteLinkBridge, ReplicationConnection,
        ClaimType, ResourceProperty, ResourcePropertyList, ResourcePropertyValueType, ClaimTransformPolicy,
        CentralAccessRule, CentralAccessPolicy, AuthenticationPolicy, AuthenticationPolicySilo,
    };

    private static ADType Build(string name, string[] chain, string objectClass, string filter, bool accountName,
                                bool sid, string nameAttribute, IEnumerable<PropertyDefinition> properties,
                                string accountSuffix = "", ADContainer container = ADContainer.Domain,
                                string baseRdn = "", string? companionRdn = null, bool displayNameIdentity = false)
    {
        var typeNames = chain.Select(t => Ns + t).Concat(chain.Select(t => MsNs + t)).ToArray();
        return new ADType(name, typeNames, objectClass, filter, accountName, sid, nameAttribute, properties)
        {
            AccountSuffix = accountSuffix,
            Container = container,
            BaseRdn = baseRdn,
            CompanionRdn = companionRdn,
            DisplayNameIdentity = displayNameIdentity,
        };
    }

    // A property of a site read from its NTDS Site Settings object, in the
    // default set; $null when the site has none.
    private static PropertyDefinition Settings(string name, string attribute, Func<DirectoryEntry, object?> read) =>
        new(name, new[] { attribute }, true, e => e.Companion is DirectoryEntry settings ? read(settings) : null)
        {
            OnCompanion = true,
            FilterNote = "it is stored on the NTDS Site Settings object of the site, not on the site",
        };

    // A Boolean of a site that one bit of the options of its NTDS Site
    // Settings object holds, set or clear when the property is $true.
    private static PropertyDefinition SiteOption(string name, int bit, bool inverted) =>
        Settings(name, "options", s => ((Number(s, "options") ?? 0) & bit) != 0 != inverted);

    // The transport of a site link or a bridge: the container it lies in,
    // CN=IP or CN=SMTP of the inter-site transports.
    private static PropertyDefinition Transport() =>
        new("InterSiteTransportProtocol", Array.Empty<string>(), false, e =>
            RdnValue(ParentOf(e.DistinguishedName)).ToUpperInvariant() switch
            {
                "IP" => ADInterSiteTransportProtocolType.IP,
                "SMTP" => ADInterSiteTransportProtocolType.SMTP,
                _ => null,
            })
        {
            FilterNote = "it is the transport container the object lies in, not an attribute",
        };

    // The SCHEDULE structure an object's schedule attribute holds.
    private static object? Schedule(DirectoryEntry entry) =>
        ActiveDirectorySchedule.FromBytes(entry.ValuesOf("schedule").FirstOrDefault() as byte[]);

    private static int? Number(DirectoryEntry entry, string attribute) =>
        int.TryParse(entry.FirstString(attribute), out int value) ? value : null;

    // The distinguished name of an object's parent.
    public static string ParentOf(string dn)
    {
        for (int i = 0; i < dn.Length; i++)
        {
            if (dn[i] == '\\')
            {
                i++;
            }
            else if (dn[i] == ',')
            {
                return dn.Substring(i + 1).TrimStart();
            }
        }
        return "";
    }

    private static IEnumerable<PropertyDefinition> ObjectProperties(bool defaults)
    {
        yield return Def("DistinguishedName", new[] { "distinguishedName" }, defaults, e => e.DistinguishedName);
        yield return Def("Name", new[] { "name" }, defaults, e => e.FirstString("name") ?? RdnValue(e.DistinguishedName));
        yield return Def("ObjectClass", new[] { "objectClass" }, defaults, e => e.ValuesOf("objectClass").LastOrDefault() as string);
        yield return Def("ObjectGUID", new[] { "objectGUID" }, defaults, e => Decoded(e, "objectGUID"));
        yield return Text("CN", "cn");
        yield return Def("CanonicalName", new[] { "canonicalName" }, false, e => e.FirstString("canonicalName"));
        yield return Def("Created", new[] { "whenCreated" }, false, e => Decoded(e, "whenCreated"));
        yield return Def("Modified", new[] { "whenChanged" }, false, e => Decoded(e, "whenChanged"));
        yield return Def("Deleted", new[] { "isDeleted" }, false, e => Decoded(e, "isDeleted"));
        yield return Def("ProtectedFromAccidentalDeletion", new[] { "nTSecurityDescriptor" }, false,
            e => Descriptor(e)?.DeniesDeletion);
    }

    private static IEnumerable<PropertyDefinition> PrincipalProperties()
    {
        foreach (var property in ObjectProperties(defaults: true))
        {
            yield return property;
        }
        yield return Text("SamAccountName", "sAMAccountName", true);
        yield return Def("SID", new[] { "objectSid" }, true, e => Decoded(e, "objectSid"));
        yield return Multi("SIDHistory", "sIDHistory", false, e => e.ValuesOf("sIDHistory").Select(v => v is byte[] b ? ValueCodec.Sid(b) : v).ToList());
    }

    private static IEnumerable<PropertyDefinition> AccountProperties()
    {
        foreach (var property in PrincipalProperties())
        {
            yield return property;
        }
        yield return Def("Enabled", new[] { "userAccountControl" }, true, e => Uac(e) is int u ? (u & 0x2) == 0 : null);
        yield return Def("AccountExpirationDate", new[] { "accountExpires" }, false, e => ValueCodec.FileTime(e.FirstString("accountExpires")));
        yield return Def("AccountLockoutTime", new[] { "lockoutTime" }, false, e => ValueCodec.FileTime(e.FirstString("lockoutTime")));
        yield return Def("BadLogonCount", new[] { "badPwdCount" }, false, e => Decoded(e, "badPwdCount"));
        yield return Def("CannotChangePassword", new[] { "nTSecurityDescriptor" }, false,
            e => Descriptor(e)?.DeniesPasswordChange);
        yield return Def("KerberosEncryptionType", new[] { "msDS-SupportedEncryptionTypes" }, false,
            e => int.TryParse(e.FirstString("msDS-SupportedEncryptionTypes"), out int k) ? (ADKerberosEncryptionType)(k & 0x1F) : null);
        yield return Def("CompoundIdentitySupported", new[] { "msDS-SupportedEncryptionTypes" }, false,
            e => int.TryParse(e.FirstString("msDS-SupportedEncryptionTypes"), out int k) ? (k & 0x20000) != 0 : null);
        yield return Def("AllowReversiblePasswordEncryption", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x80) != 0 : null);
        yield return Def("UseDESKeyOnly", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x200000) != 0 : null);
        yield return Def("TrustedToAuthForDelegation", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x1000000) != 0 : null);
        yield return Def("MNSLogonAccount", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x20000) != 0 : null);
        yield return Def("HomedirRequired", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x8) != 0 : null);
        yield return Text("AuthenticationPolicy", "msDS-AssignedAuthNPolicy");
        yield return Text("AuthenticationPolicySilo", "msDS-AssignedAuthNPolicySilo");
        yield return Multi("Certificates", "userCertificate", false, e => e.ValuesOf("userCertificate").OfType<byte[]>().ToList());
        yield return Text("Description", "description");
        yield return Text("DisplayName", "displayName");
        yield return Def("LastBadPasswordAttempt", new[] { "badPasswordTime" }, false, e => ValueCodec.FileTime(e.FirstString("badPasswordTime")));
        yield return Def("LastLogonDate", new[] { "lastLogonTimestamp" }, false, e => ValueCodec.FileTime(e.FirstString("lastLogonTimestamp")));
        yield return Def("LockedOut", new[] { "msDS-User-Account-Control-Computed" }, false, e => Computed(e) is int c ? (c & 0x10) != 0 : null);
        yield return Multi("MemberOf", "memberOf", false, e => Strings(e, "memberOf"));
        yield return Def("PasswordExpired", new[] { "msDS-User-Account-Control-Computed" }, false, e => Computed(e) is int c ? (c & 0x800000) != 0 : null);
        yield return Def("PasswordLastSet", new[] { "pwdLastSet" }, false, e => ValueCodec.FileTime(e.FirstString("pwdLastSet")));
        yield return Def("PasswordNeverExpires", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x10000) != 0 : null);
        yield return Def("PasswordNotRequired", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x20) != 0 : null);
        yield return Def("SmartcardLogonRequired", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x40000) != 0 : null);
        yield return Def("TrustedForDelegation", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x80000) != 0 : null);
        yield return Def("AccountNotDelegated", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x100000) != 0 : null);
        yield return Def("DoesNotRequirePreAuth", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x400000) != 0 : null);
        yield return Def("PrimaryGroup", new[] { "primaryGroupID", "objectSid" }, false, e => null);
        yield return Multi("ServicePrincipalNames", "servicePrincipalName", false, e => Strings(e, "servicePrincipalName"));
        yield return Text("HomePage", "wWWHomePage");
    }

    // The properties with the names given made part of the default set.
    private static IEnumerable<PropertyDefinition> Promote(IEnumerable<PropertyDefinition> properties, params string[] names) =>
        properties.Select(p => names.Contains(p.Name, StringComparer.OrdinalIgnoreCase)
            ? new PropertyDefinition(p.Name, p.Attributes, true, p.Read) : p);

    private static PropertyDefinition Def(string name, string[] attributes, bool isDefault, Func<DirectoryEntry, object?> read) =>
        new(name, attributes, isDefault, read);

    private static PropertyDefinition Text(string name, string attribute, bool isDefault = false) =>
        new(name, new[] { attribute }, isDefault, e => e.FirstString(attribute));

    private static PropertyDefinition Multi(string name, string attribute, bool isDefault, Func<DirectoryEntry, object?> read) =>
        new(name, new[] { attribute }, isDefault, read);

    // The security descriptor of an entry, when it was read.
    private static SecurityDescriptor? Descriptor(DirectoryEntry entry)
    {
        if (entry.ValuesOf("nTSecurityDescriptor").FirstOrDefault() is not byte[] bytes)
        {
            return null;
        }
        try
        {
            return SecurityDescriptor.Parse(bytes);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            return null;
        }
    }

    // The principals a descriptor attribute allows, such as
    // msDS-GroupMSAMembership, as SIDs: the cmdlet that reads the object
    // turns them into the principals' distinguished names.
    private static TrusteeList Trustees(DirectoryEntry entry, string attribute)
    {
        var trustees = new TrusteeList();
        if (entry.ValuesOf(attribute).FirstOrDefault() is byte[] bytes)
        {
            try
            {
                trustees.AddRange(SecurityDescriptor.Parse(bytes).AllowedTrustees());
            }
            catch (Exception exception) when (exception is FormatException or ArgumentException)
            {
            }
        }
        return trustees;
    }

    private static object? Decoded(DirectoryEntry entry, string attribute)
    {
        var found = entry[attribute];
        if (found == null || found.Values.Count == 0)
        {
            return null;
        }
        return ValueCodec.Decode(found.Name, found.Syntax, found.Values[0]);
    }

    // A Boolean attribute as a bool: samba-adws does not mark every one of
    // them with the Boolean syntax, so the text is read here, TRUE or FALSE
    // in any case.
    private static object? Flag(DirectoryEntry entry, string attribute) =>
        entry.FirstString(attribute) is string text
            ? text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ? true
            : text.Equals("FALSE", StringComparison.OrdinalIgnoreCase) ? false : text
            : null;

    private static List<string> Strings(DirectoryEntry entry, string attribute) =>
        entry.ValuesOf(attribute).OfType<string>().ToList();

    private static int? Uac(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("userAccountControl"), out int value) ? value : null;

    private static int? Computed(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("msDS-User-Account-Control-Computed"), out int value) ? value : null;

    private static int? GroupType(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("groupType"), out int value) ? value : null;

    private static object? GroupCategory(DirectoryEntry entry) =>
        GroupType(entry) is int t ? ((t & unchecked((int)0x80000000)) != 0 ? ADGroupCategory.Security : ADGroupCategory.Distribution) : null;

    private static object? GroupScope(DirectoryEntry entry)
    {
        if (GroupType(entry) is not int t) return null;
        if ((t & 0x2) != 0) return ADGroupScope.Global;
        if ((t & 0x4) != 0) return ADGroupScope.DomainLocal;
        if ((t & 0x8) != 0) return ADGroupScope.Universal;
        return null;
    }

    public static List<string> GpLinks(string? gpLink)
    {
        var links = new List<string>();
        if (string.IsNullOrEmpty(gpLink)) return links;
        foreach (var part in gpLink.Split('[', StringSplitOptions.RemoveEmptyEntries))
        {
            string inner = part.TrimEnd(']');
            int semicolon = inner.LastIndexOf(';');
            string path = semicolon >= 0 ? inner.Substring(0, semicolon) : inner;
            if (path.StartsWith("LDAP://", StringComparison.OrdinalIgnoreCase)) path = path.Substring(7);
            links.Add(path);
        }
        return links;
    }

    // A negative 100-nanosecond count, as the password and lockout periods are
    // stored, as a TimeSpan; the "never" value is TimeSpan.Zero as on Windows.
    public static object? Interval(DirectoryEntry entry, string attribute)
    {
        if (!long.TryParse(entry.FirstString(attribute), out long value)) return null;
        if (value == long.MinValue) return TimeSpan.Zero;
        return TimeSpan.FromTicks(Math.Abs(value));
    }

    private static object? TrustFlag(DirectoryEntry entry, int bit) =>
        int.TryParse(entry.FirstString("trustAttributes"), out int value) ? (value & bit) != 0 : null;

    private static object? FeatureScope(DirectoryEntry entry)
    {
        if (!int.TryParse(entry.FirstString("msDS-OptionalFeatureFlags"), out int flags)) return null;
        var scopes = new List<ADOptionalFeatureScope>();
        if ((flags & 0x1) != 0) scopes.Add(ADOptionalFeatureScope.ForestOrConfigurationSet);
        if ((flags & 0x2) != 0) scopes.Add(ADOptionalFeatureScope.Domain);
        return scopes.ToArray();
    }

    // A functional level as the Windows module's mode enumerations name it.
    public static object? DomainMode(string? level) =>
        int.TryParse(level, out int value) && Enum.IsDefined(typeof(ADDomainMode), value) ? (ADDomainMode)value : null;

    public static object? ForestMode(string? level) =>
        int.TryParse(level, out int value) && Enum.IsDefined(typeof(ADForestMode), value) ? (ADForestMode)value : null;

    // The distinguished name of the domain an object lies in: its DC= tail.
    public static string ParentDomain(string dn)
    {
        int index = dn.IndexOf("DC=", StringComparison.OrdinalIgnoreCase);
        return index >= 0 ? dn.Substring(index) : dn;
    }

    // A domain's DNS name from its distinguished name.
    public static string DnsName(string domainDn) =>
        string.Join(".", domainDn.Split(',').Where(p => p.Trim().StartsWith("DC=", StringComparison.OrdinalIgnoreCase))
                                       .Select(p => p.Trim().Substring(3)));

    // The value of the first RDN of a distinguished name, unescaped enough for
    // a display name.
    public static string RdnValue(string dn)
    {
        int equals = dn.IndexOf('=');
        if (equals < 0) return dn;
        int end = equals + 1;
        while (end < dn.Length && dn[end] != ',')
        {
            end += dn[end] == '\\' ? 2 : 1;
        }
        return dn.Substring(equals + 1, Math.Min(end, dn.Length) - equals - 1).Replace("\\", "");
    }
}

// The SIDs a descriptor attribute allows, before the cmdlet that read them
// names each principal by its distinguished name.
public sealed class TrusteeList : List<SecurityIdentifier>
{
}
