using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// How the topology cmdlets read and write the sites of the configuration
// partition: the directory servers their parameters name, the NTDS Site
// Settings object that holds a site's replication settings, and the reads
// of the Get- cmdlets of sites, subnets, site links, bridges and connections.
public abstract partial class ADCmdlet
{
    protected const string SiteSettingsRdn = "CN=NTDS Site Settings";

    protected string SitesContainer => "CN=Sites," + ConfigurationNamingContext;

    // The changes a site cmdlet makes to the NTDS Site Settings object of a
    // site: the options bits to set and clear, and the attributes to replace.
    protected sealed class SiteSettingsPlan
    {
        public int OptionsSet { get; set; }
        public int OptionsClear { get; set; }
        public List<AttributeChange> Changes { get; } = new();

        public bool IsEmpty => OptionsSet == 0 && OptionsClear == 0 && Changes.Count == 0;

        public void SetOption(int bit, bool on)
        {
            if (on)
            {
                OptionsSet |= bit;
                OptionsClear &= ~bit;
            }
            else
            {
                OptionsClear |= bit;
                OptionsSet &= ~bit;
            }
        }
    }

    // Takes from properties of a site those its NTDS Site Settings object
    // holds into the settings plan, and returns the others, which the site
    // object holds.
    protected List<KeyValuePair<string, object?>> SplitSiteSettings(IEnumerable<KeyValuePair<string, object?>> properties,
                                                                   SiteSettingsPlan settings)
    {
        var rest = new List<KeyValuePair<string, object?>>();
        foreach (var (name, raw) in properties)
        {
            object? value = Unwrap(raw);
            var option = ADTypes.SiteOptions.FirstOrDefault(o => o.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (option.Name != null)
            {
                if (value != null)
                {
                    settings.SetOption(option.Bit, AsBool(name, value) != option.Inverted);
                }
                continue;
            }
            switch (name.ToLowerInvariant())
            {
                case "intersitetopologygenerator":
                    settings.Changes.Add(new AttributeChange("interSiteTopologyGenerator", ChangeOperation.Replace,
                        value == null ? Array.Empty<DirectoryValue>() : new[] { DirectoryValue.Of(DirectoryAgentOf(value)) }));
                    break;
                case "replicationschedule":
                    settings.Changes.Add(new AttributeChange("schedule", ChangeOperation.Replace,
                        value == null ? Array.Empty<DirectoryValue>()
                                      : new[] { DirectoryValue.Of(Converted<ActiveDirectorySchedule>(name, value).ToBytes()) }));
                    break;
                case "universalgroupcachingrefreshsite":
                    settings.Changes.Add(new AttributeChange("msDS-Preferred-GC-Site", ChangeOperation.Replace,
                        DistinguishedNames(ADTypes.ReplicationSite, value)));
                    break;
                default:
                    rest.Add(new KeyValuePair<string, object?>(name, raw));
                    break;
            }
        }
        return rest;
    }

    // Creates the NTDS Site Settings object of a new site with the settings
    // given, as "samba-tool sites create" creates it, without them.
    protected void CreateSiteSettings(string siteDn, SiteSettingsPlan settings)
    {
        var attributes = new List<KeyValuePair<string, IReadOnlyList<DirectoryValue>>>
        {
            new("objectClass", new[] { DirectoryValue.Of("nTDSSiteSettings") }),
        };
        int options = settings.OptionsSet & ~settings.OptionsClear;
        if (options != 0)
        {
            attributes.Add(new("options", new[] { DirectoryValue.Of(options.ToString(CultureInfo.InvariantCulture)) }));
        }
        foreach (var change in settings.Changes.Where(c => c.Values.Count > 0))
        {
            attributes.Add(new(change.Attribute, change.Values));
        }
        Directory(c => c.Create(SiteSettingsRdn, siteDn, attributes));
    }

    // Stops before anything is written when a site has no NTDS Site Settings
    // object and settings that it holds are to change.
    protected void CheckSiteSettings(string siteDn, SiteSettingsPlan settings)
    {
        if (!settings.IsEmpty && ReadEntry(SiteSettingsRdn + "," + siteDn, new[] { "objectClass" }) == null)
        {
            throw new ADException($"The site '{siteDn}' has no NTDS Site Settings object, which holds the replication settings to change.");
        }
    }

    // Writes the settings of a site to its NTDS Site Settings object, the
    // options read and written back whole with only their bits changed.
    protected void ApplySiteSettings(string siteDn, SiteSettingsPlan settings)
    {
        if (settings.IsEmpty)
        {
            return;
        }
        string dn = SiteSettingsRdn + "," + siteDn;
        var current = ReadEntry(dn, new[] { "options" })
                      ?? throw new ADException($"The site '{siteDn}' has no NTDS Site Settings object, which holds the replication settings to change.");
        var changes = new List<AttributeChange>(settings.Changes);
        if (settings.OptionsSet != 0 || settings.OptionsClear != 0)
        {
            int options = int.TryParse(current.FirstString("options"), out int held) ? held : 0;
            int updated = (options | settings.OptionsSet) & ~settings.OptionsClear;
            if (updated != options)
            {
                changes.Add(new AttributeChange("options", ChangeOperation.Replace,
                    new[] { DirectoryValue.Of(updated.ToString(CultureInfo.InvariantCulture)) }));
            }
        }
        if (changes.Count > 0)
        {
            Directory(c => { c.Modify(dn, changes); return 0; });
        }
    }

    // The container of an inter-site transport, where its site links and
    // bridges lie: the transport given, else the template's, read from its
    // InterSiteTransportProtocol or from the container its distinguished name
    // lies in, else IP.
    protected string TransportContainer(ADEntity? template, ADInterSiteTransportProtocolType? given)
    {
        var transport = given ?? TransportOf(template) ?? ADInterSiteTransportProtocolType.IP;
        return $"CN={transport},CN=Inter-Site Transports,{SitesContainer}";
    }

    private static ADInterSiteTransportProtocolType? TransportOf(ADEntity? template)
    {
        if (template?.ValueOf("InterSiteTransportProtocol") is ADInterSiteTransportProtocolType held)
        {
            return held;
        }
        if (template?.ValueOf("DistinguishedName") is string dn && dn.Length > 0)
        {
            string parent = ADTypes.ParentOf(dn);
            int comma = parent.IndexOf(',');
            string rdn = comma < 0 ? parent : parent[..comma];
            if (rdn.StartsWith("CN=", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse(rdn[3..], true, out ADInterSiteTransportProtocolType parsed) && Enum.IsDefined(parsed))
            {
                return parsed;
            }
        }
        return null;
    }

    // The site of the domain controller -Server names: the site its NTDS
    // Settings object, dsServiceName, lies in.
    protected string SiteOfController() => ParentOf(ParentOf(ParentOf(NamingContext("dsServiceName"))));

    private static bool IsOfClass(DirectoryEntry entry, string objectClass) =>
        entry.ValuesOf("objectClass").OfType<string>().Any(c => c.Equals(objectClass, StringComparison.OrdinalIgnoreCase));

    // The server object of the sites that an ADDirectoryServer identity
    // names: the distinguished name of the server, of its NTDS Settings
    // object or of its computer account; the GUID of the server or of its
    // NTDS Settings object; or its name or DNS host name.
    protected DirectoryEntry ServerEntryOf(ADEntity identity, IEnumerable<string> attributes)
    {
        string sites = SitesContainer;
        var wanted = attributes.Append("objectClass").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        List<DirectoryEntry> found;
        if (identity.IdentityDistinguishedName is string dn)
        {
            var entry = ReadEntry(dn, wanted.Append("serverReference").ToList());
            if (entry != null && IsOfClass(entry, "nTDSDSA"))
            {
                entry = ReadEntry(ParentOf(entry.DistinguishedName), wanted);
            }
            else if (entry != null && IsOfClass(entry, "computer"))
            {
                entry = Find(sites, SearchScope.Subtree, $"(&(objectClass=server)(serverReference={LdapEscape.Value(entry.DistinguishedName)}))",
                             wanted).FirstOrDefault();
            }
            found = entry != null && IsOfClass(entry, "server") ? new List<DirectoryEntry> { entry } : new List<DirectoryEntry>();
        }
        else if (identity.IdentityGuid is Guid guid)
        {
            found = Find(sites, SearchScope.Subtree,
                         $"(&(|(objectClass=server)(objectClass=nTDSDSA))(objectGUID={LdapEscape.Bytes(guid.ToByteArray())}))", wanted)
                    .Select(e => IsOfClass(e, "nTDSDSA") ? ReadEntry(ParentOf(e.DistinguishedName), wanted) : e)
                    .OfType<DirectoryEntry>().ToList();
        }
        else
        {
            string name = LdapEscape.Value(identity.IdentityText);
            found = Find(sites, SearchScope.Subtree, $"(&(objectClass=server)(|(name={name})(dNSHostName={name})))", wanted);
        }
        if (found.Count == 0)
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{sites}'.");
        }
        if (found.Count > 1)
        {
            throw new ADMultipleMatchingIdentitiesException($"Multiple objects were found with identity: '{identity.IdentityText}' under: '{sites}'.");
        }
        return found[0];
    }

    // The NTDS Settings object of the directory server a value names.
    protected string DirectoryAgentOf(object value)
    {
        var identity = value as ADEntity ?? new ADEntity(value.ToString() ?? "");
        var server = ServerEntryOf(identity, Array.Empty<string>());
        var agent = ReadEntry(NtdsSettingsRdn + "," + server.DistinguishedName, new[] { "objectClass" });
        if (agent == null || !IsOfClass(agent, "nTDSDSA"))
        {
            throw new ADIdentityNotFoundException(
                $"Cannot find an object with identity: '{identity.IdentityText}' under: '{SitesContainer}': the server '{server.DistinguishedName}' " +
                "has no NTDS Settings object, so it is not a directory server.");
        }
        return agent.DistinguishedName;
    }

    protected const string NtdsSettingsRdn = "CN=NTDS Settings";

    // The Get- cmdlets of the topology objects: one object by -Identity, or
    // those -Filter selects under the type's container.
    protected void GetTopologyObjects(ADType type, ADEntity? identity, string? filter, string[]? properties,
                                      Func<string, FilterTerm>? terms = null)
    {
        CheckProperties(type, properties);
        if (identity != null)
        {
            WriteObject(Resolve(type, identity, null, properties).ToPSObject());
            return;
        }
        string ldapFilter = filter == null ? "(objectClass=*)"
            : new FilterTranslator(terms ?? FilterTerms.For(type), ResolveVariable).Translate(filter);
        WriteEntities(Search(type, DefaultBase(type), ADSearchScope.Subtree, ldapFilter, properties, 256, 0));
    }
}
