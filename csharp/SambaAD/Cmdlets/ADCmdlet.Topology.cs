using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// How the cmdlets read the shape of the forest: the cross-references of the
// partitions container, the domain and forest objects, the domain
// controllers and the holders of the operations master roles, each
// assembled from several reads as the Windows module assembles them.
public abstract partial class ADCmdlet
{
    // One cross-reference of the partitions container.
    protected sealed record CrossReference(string DistinguishedName, string NamingContext, string? DnsRoot,
                                           string? NetBiosName, int Flags, string? TrustParent)
    {
        public bool IsDomain => (Flags & 0x2) != 0;
        public bool IsDirectoryPartition => (Flags & 0x1) != 0;
    }

    // The well-known object GUIDs of a domain root, by the property of
    // Get-ADDomain that names each container.
    private static readonly (string Property, string Guid)[] WellKnownContainers =
    {
        ("ComputersContainer", "AA312825768811D1ADED00C04FD8D5CD"),
        ("DeletedObjectsContainer", "18E2EA80684F11D2B9AA00C04F79F805"),
        ("DomainControllersContainer", "A361B2FFFFD211D1AA4B00C04FD7D83A"),
        ("ForeignSecurityPrincipalsContainer", "22B70C67D56E4EFB91E9300FCA3DC1AA"),
        ("LostAndFoundContainer", "AB8153B7768811D1ADED00C04FD8D5CD"),
        ("QuotasContainer", "6227F0AF1FC2410D8E3BB10615BB5B0F"),
        ("SystemsContainer", "AB1D30F3768811D1ADED00C04FD8D5CD"),
        ("UsersContainer", "A9D1CA15768811D1ADED00C04FD8D5CD"),
    };

    protected string ConfigurationNamingContext => NamingContext("configurationNamingContext");

    protected string PartitionsContainer => "CN=Partitions," + ConfigurationNamingContext;

    protected static bool SameName(string? left, string? right) =>
        left != null && right != null && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    protected List<CrossReference> CrossReferences() =>
        Find(PartitionsContainer, SearchScope.OneLevel, "(objectClass=crossRef)",
             new[] { "nCName", "dnsRoot", "nETBIOSName", "systemFlags", "trustParent" })
        .Select(e => new CrossReference(e.DistinguishedName, e.FirstString("nCName") ?? "", e.FirstString("dnsRoot"),
                                        e.FirstString("nETBIOSName"),
                                        int.TryParse(e.FirstString("systemFlags"), out int flags) ? flags : 0,
                                        e.FirstString("trustParent")))
        .ToList();

    // The distinguished name of an object's parent.
    protected static string ParentOf(string dn)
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

    // The holder of an operations master role: the NTDS Settings object named
    // by fSMORoleOwner on the object that carries the role.
    protected string? RoleOwner(string dn) => ReadEntry(dn, new[] { "fSMORoleOwner" })?.FirstString("fSMORoleOwner");

    // The DNS name of the server whose NTDS Settings object is given.
    protected string? HostOfDirectoryAgent(string? ntdsSettings)
    {
        if (string.IsNullOrEmpty(ntdsSettings))
        {
            return null;
        }
        return ReadEntry(ParentOf(ntdsSettings), new[] { "dNSHostName" })?.FirstString("dNSHostName");
    }

    private static object? GuidOf(DirectoryEntry entry, string attribute) =>
        entry.ValuesOf(attribute).FirstOrDefault() is byte[] raw && raw.Length == 16 ? new Guid(raw) : null;

    protected static SecurityIdentifier? SidOf(DirectoryEntry entry, string attribute) =>
        entry.ValuesOf(attribute).FirstOrDefault() is byte[] raw ? ValueCodec.Sid(raw) as SecurityIdentifier : null;

    protected static List<string> Strings(DirectoryEntry? entry, string attribute) =>
        entry == null ? new List<string>() : entry.ValuesOf(attribute).OfType<string>().ToList();

    // The domain partition a -Identity of Get-ADDomain names: its
    // distinguished name, DNS name, NetBIOS name, GUID or SID. A domain of the
    // forest that this controller does not hold is read from one of its own
    // controllers, which -Server names.
    protected string DomainNamed(ADEntity identity)
    {
        string own = DefaultNamingContext;
        if (identity.IdentityGuid != null || identity.IdentitySid != null)
        {
            var root = ReadEntry(own, new[] { "objectGUID", "objectSid" });
            bool same = root != null &&
                        ((identity.IdentityGuid is Guid g && Equals(GuidOf(root, "objectGUID"), g)) ||
                         (identity.IdentitySid != null && SidOf(root, "objectSid")?.Value == identity.IdentitySid.Value));
            if (same)
            {
                return own;
            }
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{own}'.");
        }
        string text = identity.IdentityDistinguishedName ?? identity.IdentityText;
        var match = CrossReferences().FirstOrDefault(r => r.IsDomain &&
            (SameName(r.NamingContext, text) || SameName(r.DnsRoot, text) || SameName(r.NetBiosName, text)));
        if (match == null)
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{own}'.");
        }
        if (!SameName(match.NamingContext, own))
        {
            throw new ADIdentityNotFoundException(
                $"The domain '{match.DnsRoot}' is not held by the domain controller '{ControllerName.Host}'; name one of its domain controllers with -Server.");
        }
        return own;
    }

    // The domain object of Get-ADDomain for a domain partition this
    // controller holds.
    protected ADEntity ReadDomain(string domainDn)
    {
        var root = ReadEntry(domainDn, new[]
        {
            "name", "objectClass", "objectGUID", "objectSid", "msDS-Behavior-Version", "msDS-AllowedDNSSuffixes",
            "wellKnownObjects", "gPLink", "managedBy", "msDS-LogonTimeSyncInterval", "subRefs", "fSMORoleOwner",
            "msDS-ExpirePasswordsOnSmartCardOnlyAccounts",
        }) ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{domainDn}' under: '{domainDn}'.");
        var references = CrossReferences();
        var own = references.FirstOrDefault(r => SameName(r.NamingContext, domainDn));
        string? DnsOf(string? referenceDn) => references.FirstOrDefault(r => SameName(r.DistinguishedName, referenceDn))?.DnsRoot;
        string forestRoot = NamingContext("rootDomainNamingContext");

        var wellKnown = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string value in Strings(root, "wellKnownObjects"))
        {
            string[] parts = value.Split(':', 4);
            if (parts.Length == 4)
            {
                wellKnown[parts[2]] = parts[3];
            }
        }
        var controllers = Find(domainDn, SearchScope.Subtree,
            "(&(objectClass=computer)(userAccountControl:1.2.840.113556.1.4.803:=8192))", new[] { "dNSHostName" });
        var readOnly = Find(domainDn, SearchScope.Subtree,
            "(&(objectClass=computer)(userAccountControl:1.2.840.113556.1.4.803:=67108864))", new[] { "dNSHostName" });
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["AllowedDNSSuffixes"] = Strings(root, "msDS-AllowedDNSSuffixes"),
            ["ChildDomains"] = references.Where(r => r.IsDomain && own != null && SameName(r.TrustParent, own.DistinguishedName))
                                         .Select(r => r.DnsRoot).OfType<string>().ToList(),
            ["DistinguishedName"] = root.DistinguishedName,
            ["DNSRoot"] = own?.DnsRoot ?? ADTypes.DnsName(domainDn),
            ["DomainMode"] = ADTypes.DomainMode(root.FirstString("msDS-Behavior-Version")),
            ["DomainSID"] = SidOf(root, "objectSid"),
            ["Forest"] = references.FirstOrDefault(r => SameName(r.NamingContext, forestRoot))?.DnsRoot ?? ADTypes.DnsName(forestRoot),
            ["InfrastructureMaster"] = HostOfDirectoryAgent(RoleOwner("CN=Infrastructure," + domainDn)),
            ["LastLogonReplicationInterval"] = int.TryParse(root.FirstString("msDS-LogonTimeSyncInterval"), out int days)
                ? TimeSpan.FromDays(days) : null,
            ["LinkedGroupPolicyObjects"] = ADTypes.GpLinks(root.FirstString("gPLink")),
            ["ManagedBy"] = root.FirstString("managedBy"),
            ["Name"] = root.FirstString("name") ?? ADTypes.RdnValue(domainDn),
            ["NetBIOSName"] = own?.NetBiosName,
            ["ObjectClass"] = root.ValuesOf("objectClass").LastOrDefault() as string,
            ["ObjectGUID"] = GuidOf(root, "objectGUID"),
            ["ParentDomain"] = DnsOf(own?.TrustParent),
            ["PDCEmulator"] = HostOfDirectoryAgent(root.FirstString("fSMORoleOwner")),
            ["PublicKeyRequiredPasswordRolling"] = root.FirstString("msDS-ExpirePasswordsOnSmartCardOnlyAccounts") is string rolling
                ? rolling.Equals("TRUE", StringComparison.OrdinalIgnoreCase) : null,
            ["ReadOnlyReplicaDirectoryServers"] = readOnly.Select(e => e.FirstString("dNSHostName")).OfType<string>().ToList(),
            ["ReplicaDirectoryServers"] = controllers.Select(e => e.FirstString("dNSHostName")).OfType<string>().ToList(),
            ["RIDMaster"] = HostOfDirectoryAgent(RoleOwner("CN=RID Manager$,CN=System," + domainDn)),
            ["SubordinateReferences"] = Strings(root, "subRefs"),
        };
        foreach (var (property, guid) in WellKnownContainers)
        {
            values[property] = wellKnown.TryGetValue(guid, out string? container) ? container : null;
        }
        return ADEntity.Make(ADTypes.Domain, root.DistinguishedName, values, ControllerName.Host,
                             GuidOf(root, "objectGUID") as Guid?, SidOf(root, "objectSid"));
    }

    // The forest object of Get-ADForest, read through this controller.
    protected ADEntity ReadForest()
    {
        string configuration = ConfigurationNamingContext;
        string schema = NamingContext("schemaNamingContext");
        string forestRoot = NamingContext("rootDomainNamingContext");
        var references = CrossReferences();
        var partitions = ReadEntry(PartitionsContainer, new[] { "msDS-Behavior-Version", "fSMORoleOwner", "uPNSuffixes", "msDS-SPNSuffixes" });
        string rootDns = references.FirstOrDefault(r => SameName(r.NamingContext, forestRoot))?.DnsRoot ?? ADTypes.DnsName(forestRoot);
        var sites = Find("CN=Sites," + configuration, SearchScope.OneLevel, "(objectClass=site)", new[] { "name" });
        var catalogs = Find("CN=Sites," + configuration, SearchScope.Subtree,
            "(&(objectClass=nTDSDSA)(options:1.2.840.113556.1.4.803:=1))", new[] { "objectGUID" });
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ApplicationPartitions"] = references
                .Where(r => r.IsDirectoryPartition && !r.IsDomain && !SameName(r.NamingContext, configuration) && !SameName(r.NamingContext, schema))
                .Select(r => r.NamingContext).ToList(),
            ["CrossForestReferences"] = references.Where(r => !r.IsDirectoryPartition).Select(r => r.DistinguishedName).ToList(),
            ["DomainNamingMaster"] = HostOfDirectoryAgent(partitions?.FirstString("fSMORoleOwner")),
            ["Domains"] = references.Where(r => r.IsDomain).Select(r => r.DnsRoot).OfType<string>().ToList(),
            ["ForestMode"] = ADTypes.ForestMode(partitions?.FirstString("msDS-Behavior-Version")),
            ["GlobalCatalogs"] = catalogs.Select(c => HostOfDirectoryAgent(c.DistinguishedName)).OfType<string>().ToList(),
            ["Name"] = rootDns,
            ["PartitionsContainer"] = PartitionsContainer,
            ["RootDomain"] = rootDns,
            ["SchemaMaster"] = HostOfDirectoryAgent(RoleOwner(schema)),
            ["Sites"] = sites.Select(s => s.FirstString("name") ?? ADTypes.RdnValue(s.DistinguishedName)).ToList(),
            ["SPNSuffixes"] = Strings(partitions, "msDS-SPNSuffixes"),
            ["UPNSuffixes"] = Strings(partitions, "uPNSuffixes"),
        };
        return ADEntity.Make(ADTypes.Forest, forestRoot, values, ControllerName.Host);
    }

    // The domain controllers of the domain this controller holds, as
    // Get-ADDomainController shows them: from the server and NTDS Settings
    // objects of the sites, and the computer account each server references.
    protected List<ADEntity> ReadDomainControllers()
    {
        string configuration = ConfigurationNamingContext;
        string domain = DefaultNamingContext;
        string schema = NamingContext("schemaNamingContext");
        string forestRoot = NamingContext("rootDomainNamingContext");
        var references = CrossReferences();
        string? DnsOf(string nc) => references.FirstOrDefault(r => SameName(r.NamingContext, nc))?.DnsRoot;
        var roles = new (ADOperationMasterRole Role, string? Owner)[]
        {
            (ADOperationMasterRole.PDCEmulator, RoleOwner(domain)),
            (ADOperationMasterRole.RIDMaster, RoleOwner("CN=RID Manager$,CN=System," + domain)),
            (ADOperationMasterRole.InfrastructureMaster, RoleOwner("CN=Infrastructure," + domain)),
            (ADOperationMasterRole.SchemaMaster, RoleOwner(schema)),
            (ADOperationMasterRole.DomainNamingMaster, RoleOwner(PartitionsContainer)),
        };
        var agents = Find("CN=Sites," + configuration, SearchScope.Subtree, "(objectClass=nTDSDSA)", new[]
        {
            "invocationId", "options", "msDS-hasMasterNCs", "hasMasterNCs", "msDS-HasDomainNCs", "objectCategory",
            "msDS-isRODC",
        });
        var found = new List<ADEntity>();
        foreach (var agent in agents)
        {
            var domains = Strings(agent, "msDS-HasDomainNCs");
            var masters = Strings(agent, "msDS-hasMasterNCs").Concat(Strings(agent, "hasMasterNCs"))
                                                            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            bool readOnly = (agent.FirstString("objectCategory") ?? "").StartsWith("CN=NTDS-DSA-RO", StringComparison.OrdinalIgnoreCase) ||
                            SameName(agent.FirstString("msDS-isRODC"), "TRUE");
            bool ofDomain = domains.Count > 0 ? domains.Any(d => SameName(d, domain)) : masters.Any(m => SameName(m, domain));
            if (!ofDomain && !readOnly)
            {
                continue;
            }
            string serverDn = ParentOf(agent.DistinguishedName);
            var server = ReadEntry(serverDn, new[] { "dNSHostName", "serverReference", "name", "objectGUID" });
            if (server == null)
            {
                continue;
            }
            string? computerDn = server.FirstString("serverReference");
            var computer = computerDn == null ? null : ReadEntry(computerDn, new[]
            {
                "operatingSystem", "operatingSystemVersion", "operatingSystemServicePack", "operatingSystemHotfix",
                "userAccountControl",
            });
            if (readOnly && computerDn != null && !SameName(ADTypes.ParentDomain(computerDn), domain))
            {
                continue;
            }
            string? host = server.FirstString("dNSHostName");
            var (ipv4, ipv6) = Addresses(host);
            int options = int.TryParse(agent.FirstString("options"), out int o) ? o : 0;
            var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["ComputerObjectDN"] = computerDn,
                ["DefaultPartition"] = domain,
                ["Domain"] = DnsOf(domain) ?? ADTypes.DnsName(domain),
                ["Enabled"] = int.TryParse(computer?.FirstString("userAccountControl"), out int uac) ? (uac & 0x2) == 0 : null,
                ["Forest"] = DnsOf(forestRoot) ?? ADTypes.DnsName(forestRoot),
                ["HostName"] = host,
                ["InvocationId"] = GuidOf(agent, "invocationId"),
                ["IPv4Address"] = ipv4,
                ["IPv6Address"] = ipv6,
                ["IsGlobalCatalog"] = (options & 0x1) != 0,
                ["IsReadOnly"] = readOnly,
                ["LdapPort"] = 389,
                ["Name"] = server.FirstString("name") ?? ADTypes.RdnValue(serverDn),
                ["NTDSSettingsObjectDN"] = agent.DistinguishedName,
                ["OperatingSystem"] = computer?.FirstString("operatingSystem"),
                ["OperatingSystemHotfix"] = computer?.FirstString("operatingSystemHotfix"),
                ["OperatingSystemServicePack"] = computer?.FirstString("operatingSystemServicePack"),
                ["OperatingSystemVersion"] = computer?.FirstString("operatingSystemVersion"),
                ["OperationMasterRoles"] = roles.Where(r => SameName(r.Owner, agent.DistinguishedName)).Select(r => r.Role).ToArray(),
                ["Partitions"] = masters,
                ["ServerObjectDN"] = serverDn,
                ["ServerObjectGuid"] = GuidOf(server, "objectGUID"),
                ["Site"] = ADTypes.RdnValue(ParentOf(ParentOf(serverDn))),
                ["SslPort"] = 636,
            };
            found.Add(ADEntity.Make(ADTypes.DomainController, serverDn, values, ControllerName.Host, GuidOf(server, "objectGUID") as Guid?));
        }
        return found;
    }

    // The domain controller -Server names, among those read.
    protected ADEntity CurrentController(List<ADEntity> controllers)
    {
        string service = NamingContext("dsServiceName");
        return controllers.FirstOrDefault(c => SameName(c.ValueOf("NTDSSettingsObjectDN") as string, service))
               ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{ControllerName.Host}' under: '{DefaultNamingContext}'.");
    }

    // The domain controller an identity names, among those read: by name,
    // host name, the distinguished name of its server, computer or NTDS
    // Settings object, an address, or the GUID of its server object or its
    // invocation.
    protected ADEntity ControllerNamed(List<ADEntity> controllers, ADEntity identity)
    {
        string text = identity.IdentityDistinguishedName ?? identity.IdentityText;
        var match = controllers.FirstOrDefault(c =>
            new[] { "Name", "HostName", "ServerObjectDN", "ComputerObjectDN", "NTDSSettingsObjectDN", "IPv4Address", "IPv6Address" }
                .Any(p => SameName(c.ValueOf(p) as string, text)) ||
            (identity.IdentityGuid is Guid guid && (Equals(c.ValueOf("ServerObjectGuid"), guid) || Equals(c.ValueOf("InvocationId"), guid))));
        return match ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: 'CN=Sites,{ConfigurationNamingContext}'.");
    }

    // Stops unless an identity names the forest read: its name, the DNS name
    // of its root domain, or that domain's distinguished name.
    protected void CheckForestNamed(ADEntity forest, ADEntity identity)
    {
        string text = identity.IdentityDistinguishedName ?? identity.IdentityText;
        string root = NamingContext("rootDomainNamingContext");
        if (!SameName(text, forest.ValueOf("Name") as string) && !SameName(text, root))
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{PartitionsContainer}'.");
        }
    }

    // The addresses a host name resolves to on this machine, as the Windows
    // module fills IPv4Address and IPv6Address.
    private static (string? IPv4, string? IPv6) Addresses(string? host)
    {
        if (string.IsNullOrEmpty(host))
        {
            return (null, null);
        }
        try
        {
            var addresses = Dns.GetHostAddresses(host);
            return (addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)?.ToString(),
                    addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetworkV6 && !a.IsIPv6LinkLocal)?.ToString());
        }
        catch (SocketException)
        {
            return (null, null);
        }
    }
}
