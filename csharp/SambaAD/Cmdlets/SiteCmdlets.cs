using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The sites, subnets, site links, site link bridges and replication
// connections of the configuration partition. Sites and subnets are what
// "samba-tool sites" manages: their writes are checked first as it checks
// them (samba/sites.py, samba/subnets.py), then made through Web Services.
// No samba-tool command writes site links, bridges or connections.

// Get-ADReplicationSite: the site -Identity names, those -Filter selects, or
// with neither the site of the domain controller -Server names.
public sealed partial class GetADReplicationSiteCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
        GetTopologyObjects(ADTypes.ReplicationSite,
            ParameterSetName == "Filter" ? null : Identity ?? new ADReplicationSite(SiteOfController()), Filter, Properties));
}

public sealed partial class GetADReplicationSubnetCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
        GetTopologyObjects(ADTypes.ReplicationSubnet, Identity, Filter, Properties));
}

public sealed partial class GetADReplicationSiteLinkCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
        GetTopologyObjects(ADTypes.ReplicationSiteLink, Identity, Filter, Properties));
}

public sealed partial class GetADReplicationSiteLinkBridgeCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
        GetTopologyObjects(ADTypes.ReplicationSiteLinkBridge, Identity, Filter, Properties));
}

// Get-ADReplicationConnection: every connection with no parameter. In
// -Filter, ReplicateFromDirectoryServer takes a directory server by name, as
// Microsoft's example writes it, as well as its NTDS Settings object.
public sealed partial class GetADReplicationConnectionCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
    {
        var terms = FilterTerms.For(ADTypes.ReplicationConnection);
        GetTopologyObjects(ADTypes.ReplicationConnection, Identity, Filter, Properties, name =>
            name.Equals("ReplicateFromDirectoryServer", StringComparison.OrdinalIgnoreCase)
                ? new FilterTerm("fromServer", AgentInFilter)
                : terms(name));
    });

    // A directory server in a filter value as its NTDS Settings object; a
    // pattern, or a name that names no directory server, as it is written,
    // which matches no connection.
    private string AgentInFilter(object value)
    {
        string text = value is ADEntity entity ? entity.ToString() : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        if (text.Contains('*'))
        {
            return text;
        }
        try
        {
            return DirectoryAgentOf(value);
        }
        catch (ADIdentityNotFoundException)
        {
            return text;
        }
    }
}

// New-ADReplicationSite, as "samba-tool sites create" does it: refused when
// a site of the configuration partition already has the name; then the site
// under CN=Sites, its NTDS Site Settings object and its Servers container.
// samba-tool makes the three in one transaction; Web Services has none, so
// the site is deleted again when its settings or its container cannot be
// made. The replication settings given are written on the NTDS Site Settings
// object, the description and manager on the site.
public sealed partial class NewADReplicationSiteCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.ReplicationSite;
        var settings = new SiteSettingsPlan();
        var plan = new WritePlan();
        if (Instance != null)
        {
            ApplyProperties(plan, type, SplitSiteSettings(InstanceProperties(Instance, changedOnly: false), settings));
        }
        ApplyProperties(plan, type, SplitSiteSettings(BoundProperties(), settings));
        ApplyTables(plan, null, null, OtherAttributes, null);
        var later = Deferred(plan);
        string configuration = ConfigurationNamingContext;
        if (Find(configuration, SearchScope.Subtree, $"(&(objectClass=site)(cn={LdapEscape.Value(Name!)}))", new[] { "objectClass" }).Count > 0)
        {
            throw new ADIdentityAlreadyExistsException(
                $"A site with the name {Name} already exists in '{configuration}'; samba-tool sites create refuses it.", 8305, null, null);
        }
        string parent = SitesContainer;
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "site", plan);
        try
        {
            CreateSiteSettings(dn, settings);
            CreateObject("CN=Servers", dn, "serversContainer", new WritePlan());
        }
        catch (Exception failure) when (failure is ADException or ADAccessDeniedException)
        {
            try
            {
                Directory(c => { c.Delete(dn, true); return 0; });
            }
            catch (Exception cleanup) when (cleanup is ADException or ADAccessDeniedException)
            {
                WriteWarning($"The site '{dn}' was created but could not be completed nor deleted again: {cleanup.Message}");
            }
            throw;
        }
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

// Set-ADReplicationSite: the description, the manager, protection and the
// -Remove, -Add, -Replace and -Clear tables on the site; the replication
// settings on its NTDS Site Settings object, the options bits read and
// written back whole. No samba-tool command changes a site.
public sealed partial class SetADReplicationSiteCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
    {
        var type = ADTypes.ReplicationSite;
        var settings = new SiteSettingsPlan();
        var plan = new WritePlan();
        string dn;
        if (Instance != null)
        {
            dn = Instance.IdentityDistinguishedName ?? throw new ArgumentException(
                "The Instance parameter takes an object read by a Get- cmdlet of this module.");
            ApplyProperties(plan, type, SplitSiteSettings(InstanceProperties(Instance, changedOnly: true), settings));
        }
        else
        {
            dn = DistinguishedNameOf(type, Identity!, null);
        }
        ApplyProperties(plan, type, SplitSiteSettings(BoundProperties(), settings));
        ApplyTables(plan, Remove, Add, Replace, Clear);
        CheckSiteSettings(dn, settings);
        if (!ShouldProcess(dn, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(dn, plan);
        }
        ApplySiteSettings(dn, settings);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

// Remove-ADReplicationSite, as "samba-tool sites remove" does it: refused
// while a server object lies in the site's Servers container, then the site,
// its settings and its containers in one tree delete. As in samba-tool, the
// subnets of the site are not checked: they keep no site.
public sealed partial class RemoveADReplicationSiteCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string dn = DistinguishedNameOf(ADTypes.ReplicationSite, Identity!, null);
        var servers = Find("CN=Servers," + dn, SearchScope.OneLevel, "(objectClass=server)", new[] { "name" });
        if (servers.Count > 0)
        {
            string names = string.Join(", ", servers.Select(s => s.FirstString("name") ?? ADTypes.RdnValue(s.DistinguishedName)));
            throw new ADException($"The site '{ADTypes.RdnValue(dn)}' still has servers in it ({names}); move them before removal, " +
                                  "as samba-tool sites remove requires.");
        }
        if (ShouldProcess(dn, "Remove"))
        {
            Directory(c => { c.Delete(dn, true); return 0; });
        }
    });
}

// New-ADReplicationSubnet, as "samba-tool sites subnet create" does it: the
// site given must exist, one site of that name; the server checks the name
// is a subnet and refuses one that exists. Unlike samba-tool, which always
// takes a site, -Site may be left out, as on Windows: the subnet then has
// none.
public sealed partial class NewADReplicationSubnetCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.ReplicationSubnet;
        var plan = CreationPlan(type, Instance, OtherAttributes);
        var later = Deferred(plan);
        string parent = DefaultBase(type);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "subnet", plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

// Set-ADReplicationSubnet: -Site as "samba-tool sites subnet set-site"
// checks it, the subnet and the site both existing; the location and the
// description; the tables.
public sealed partial class SetADReplicationSubnetCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
        SetObject(ADTypes.ReplicationSubnet, Identity, Instance, null, Add, Remove, Replace, Clear, PassThru));
}

// Remove-ADReplicationSubnet, as "samba-tool sites subnet remove" does it:
// the subnet must exist.
public sealed partial class RemoveADReplicationSubnetCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveObject(ADTypes.ReplicationSubnet, Identity!, null, false));
}

// New-ADReplicationSiteLink: a link of the IP transport unless
// -InterSiteTransportProtocol says SMTP, between the sites given, of cost 100
// and replicating every 180 minutes unless told otherwise, the values of the
// DEFAULTIPSITELINK a new forest holds.
public sealed partial class NewADReplicationSiteLinkCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.ReplicationSiteLink;
        var plan = CreationPlan(type, Instance, OtherAttributes);
        if (!Names(plan, "cost"))
        {
            plan.Replace("cost", new[] { DirectoryValue.Of("100") });
        }
        if (!Names(plan, "replInterval"))
        {
            plan.Replace("replInterval", new[] { DirectoryValue.Of("180") });
        }
        var later = Deferred(plan);
        string parent = TransportContainer(Instance, Bound("InterSiteTransportProtocol") ? InterSiteTransportProtocol : null);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "siteLink", plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

public sealed partial class SetADReplicationSiteLinkCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
        SetObject(ADTypes.ReplicationSiteLink, Identity, Instance, null, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADReplicationSiteLinkCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveObject(ADTypes.ReplicationSiteLink, Identity!, null, false));
}

// New-ADReplicationSiteLinkBridge: a bridge of the IP transport unless
// -InterSiteTransportProtocol says SMTP, between the site links given.
public sealed partial class NewADReplicationSiteLinkBridgeCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.ReplicationSiteLinkBridge;
        var plan = CreationPlan(type, Instance, OtherAttributes);
        var later = Deferred(plan);
        string parent = TransportContainer(Instance, Bound("InterSiteTransportProtocol") ? InterSiteTransportProtocol : null);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "siteLinkBridge", plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(type, dn);
        }
    });
}

public sealed partial class SetADReplicationSiteLinkBridgeCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
        SetObject(ADTypes.ReplicationSiteLinkBridge, Identity, Instance, null, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADReplicationSiteLinkBridgeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveObject(ADTypes.ReplicationSiteLinkBridge, Identity!, null, false));
}

// Set-ADReplicationConnection: the server replicated from, as its NTDS
// Settings object, the schedule and the tables.
public sealed partial class SetADReplicationConnectionCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
        SetObject(ADTypes.ReplicationConnection, Identity, Instance, null, Add, Remove, Replace, Clear, PassThru));
}
