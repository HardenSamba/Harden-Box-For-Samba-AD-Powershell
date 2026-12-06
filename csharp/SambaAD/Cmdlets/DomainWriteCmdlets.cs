using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The domain and forest writes: attributes of the domain root and of the
// partitions container, and the functional levels, msDS-Behavior-Version of
// each. A level is checked before anything is written against the rule the
// Windows page states, "The domain functional level cannot be lower than the
// forest functional level", and against the level each domain controller's
// NTDS Settings object says it runs at, so that a level no controller of the
// domain or forest could run at is never sent.
public abstract partial class ADCmdlet
{
    // The functional level an object holds in msDS-Behavior-Version; 0, the
    // Windows 2000 level, when it holds none.
    protected int LevelOf(string dn) =>
        int.TryParse(ReadEntry(dn, new[] { "msDS-Behavior-Version" })?.FirstString("msDS-Behavior-Version"), out int level) ? level : 0;

    // Stops when a domain controller among the NTDS Settings objects given
    // runs below a level.
    protected void CheckControllersReach(IEnumerable<DirectoryEntry> agents, int level, string mode)
    {
        var below = agents.Where(a => (int.TryParse(a.FirstString("msDS-Behavior-Version"), out int own) ? own : 0) < level)
                          .Select(a => ADTypes.RdnValue(ParentOf(a.DistinguishedName))).ToList();
        if (below.Count > 0)
        {
            throw new ADException($"The functional level {mode} cannot be set: the domain controller(s) {string.Join(", ", below)} " +
                                  "run at a lower level.");
        }
    }

    // The NTDS Settings objects of every domain controller of the forest.
    protected List<DirectoryEntry> DirectoryAgents() =>
        Find("CN=Sites," + ConfigurationNamingContext, SearchScope.Subtree, "(objectClass=nTDSDSA)", new[] { "msDS-Behavior-Version" });
}

// Set-ADDomain: msDS-AllowedDNSSuffixes, msDS-LogonTimeSyncInterval (whole
// days, at least one), managedBy and
// msDS-ExpirePasswordsOnSmartCardOnlyAccounts of the domain root, then the
// -Remove, -Add, -Replace and -Clear tables; or the properties of -Instance
// changed since Get-ADDomain read it.
public sealed partial class SetADDomainCommand
{
    private static readonly HashSet<string> Writable = new(StringComparer.OrdinalIgnoreCase)
    {
        "AllowedDNSSuffixes", "LastLogonReplicationInterval", "ManagedBy", "PublicKeyRequiredPasswordRolling",
    };

    protected override void ProcessRecord() => Guarded((object?)Identity ?? Instance, () =>
    {
        var plan = new WritePlan();
        string domain;
        if (Instance != null)
        {
            domain = Instance.IdentityDistinguishedName ?? throw new ArgumentException(
                "The Instance parameter takes an object read by Get-ADDomain.");
            foreach (var (name, value) in InstanceProperties(Instance, changedOnly: true))
            {
                Change(plan, name, value);
            }
        }
        else
        {
            domain = DomainNamed(Identity!);
        }
        foreach (var (name, value) in BoundProperties().Where(p => Writable.Contains(p.Key)))
        {
            Change(plan, name, Unwrap(value));
        }
        ApplyTables(plan, Remove, Add, Replace, Clear);
        if (!ShouldProcess(domain, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(domain, plan);
        }
        if (PassThru)
        {
            WriteObject(ReadDomain(domain).ToPSObject());
        }
    });

    private void Change(WritePlan plan, string name, object? value)
    {
        switch (name.ToLowerInvariant())
        {
            case "alloweddnssuffixes":
                ApplyListParameter(plan, "msDS-AllowedDNSSuffixes", value);
                break;
            case "lastlogonreplicationinterval":
                if (value == null)
                {
                    plan.Replace("msDS-LogonTimeSyncInterval", Array.Empty<DirectoryValue>());
                    break;
                }
                var interval = Converted<TimeSpan>(name, value);
                if (interval < TimeSpan.FromDays(1))
                {
                    throw new ArgumentException("LastLogonReplicationInterval must be at least one day.");
                }
                plan.Replace("msDS-LogonTimeSyncInterval",
                             new[] { DirectoryValue.Of(((int)interval.TotalDays).ToString(CultureInfo.InvariantCulture)) });
                break;
            case "managedby":
                plan.Replace("managedBy", DistinguishedNames(ADTypes.Principal, value));
                break;
            case "publickeyrequiredpasswordrolling":
                plan.Replace("msDS-ExpirePasswordsOnSmartCardOnlyAccounts", value == null
                    ? Array.Empty<DirectoryValue>()
                    : new[] { DirectoryValue.Of(AsBool(name, value) ? "TRUE" : "FALSE") });
                break;
            default:
                throw new ArgumentException($"The {name} property cannot be changed by Set-ADDomain.");
        }
    }
}

// Set-ADForest: uPNSuffixes and msDS-SPNSuffixes of the partitions
// container, each from a table of Add, Remove and Replace or $null to clear.
public sealed partial class SetADForestCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        CheckForestNamed(ReadForest(), Identity!);
        var plan = new WritePlan();
        if (Bound("UPNSuffixes"))
        {
            ApplyListParameter(plan, "uPNSuffixes", UPNSuffixes);
        }
        if (Bound("SPNSuffixes"))
        {
            ApplyListParameter(plan, "msDS-SPNSuffixes", SPNSuffixes);
        }
        string partitions = PartitionsContainer;
        if (!ShouldProcess(partitions, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(partitions, plan);
        }
        if (PassThru)
        {
            WriteObject(ReadForest().ToPSObject());
        }
    });
}

// Set-ADDomainMode: msDS-Behavior-Version of the domain root, then of the
// domain's cross-reference in the partitions container, as samba-tool's
// "domain level raise" writes both: a Samba controller does not carry the
// level over to the cross-reference by itself, which the forest level is
// checked against. A controller that keeps it itself and refuses the second
// write as unwilling to perform is let be, as samba-tool does. The Windows
// cmdlet is sent to the PDC emulator; here -Server names the controller.
public sealed partial class SetADDomainModeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string domain = DomainNamed(Identity!);
        if (DomainMode == ADDomainMode.UnknownDomain)
        {
            throw new ArgumentException("UnknownDomain is not a domain functional level.");
        }
        int level = (int)DomainMode;
        int forest = LevelOf(PartitionsContainer);
        if (level < forest)
        {
            throw new ADException($"The domain functional level cannot be lower than the forest functional level, " +
                                  $"{ADTypes.ForestMode(forest.ToString(CultureInfo.InvariantCulture)) ?? forest}.");
        }
        var agents = ReadDomainControllers().Select(c => c.ValueOf("NTDSSettingsObjectDN") as string).OfType<string>()
                                            .Select(dn => ReadEntry(dn, new[] { "msDS-Behavior-Version" })).OfType<DirectoryEntry>();
        CheckControllersReach(agents, level, DomainMode.ToString());
        if (!ShouldProcess(domain, "Set"))
        {
            return;
        }
        var change = new[] { new AttributeChange("msDS-Behavior-Version", ChangeOperation.Replace,
            new[] { DirectoryValue.Of(level.ToString(CultureInfo.InvariantCulture)) }) };
        if (LevelOf(domain) != level)
        {
            Directory(c => { c.Modify(domain, change); return 0; });
        }
        var crossRef = Find(PartitionsContainer, SearchScope.OneLevel, "(objectClass=crossRef)", new[] { "nCName", "msDS-Behavior-Version" })
                       .FirstOrDefault(d => SameName(d.FirstString("nCName"), domain));
        if (crossRef != null && crossRef.FirstString("msDS-Behavior-Version") != level.ToString(CultureInfo.InvariantCulture))
        {
            try
            {
                Directory(c => { c.Modify(crossRef.DistinguishedName, change); return 0; });
            }
            catch (ADException unwilling) when (unwilling.ErrorCode == 8245)
            {
            }
        }
        if (PassThru)
        {
            WriteObject(ReadDomain(domain).ToPSObject());
        }
    });
}

// Set-ADForestMode: msDS-Behavior-Version of the partitions container, at
// most the level of every domain of the forest, as their cross-references
// and this controller's own domain root give it. The Windows cmdlet is sent
// to the schema master; here -Server names the controller.
public sealed partial class SetADForestModeCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        CheckForestNamed(ReadForest(), Identity!);
        if (ForestMode == ADForestMode.UnknownForest)
        {
            throw new ArgumentException("UnknownForest is not a forest functional level.");
        }
        int level = (int)ForestMode;
        string partitions = PartitionsContainer;
        var domains = Find(partitions, SearchScope.OneLevel, "(&(objectClass=crossRef)(systemFlags:1.2.840.113556.1.4.803:=2))",
                           new[] { "msDS-Behavior-Version", "dnsRoot", "nCName" });
        var lower = domains.Where(d => int.TryParse(d.FirstString("msDS-Behavior-Version"), out int own) && own < level)
                           .Select(d => d.FirstString("dnsRoot") ?? d.DistinguishedName).ToList();
        string home = DefaultNamingContext;
        if (LevelOf(home) < level)
        {
            lower.Add(domains.FirstOrDefault(d => SameName(d.FirstString("nCName"), home))?.FirstString("dnsRoot") ?? home);
        }
        if (lower.Count > 0)
        {
            throw new ADException($"The forest functional level cannot be higher than the functional level of the domain(s) " +
                                  $"{string.Join(", ", lower.Distinct(StringComparer.OrdinalIgnoreCase))}.");
        }
        CheckControllersReach(DirectoryAgents(), level, ForestMode.ToString());
        if (!ShouldProcess(partitions, "Set"))
        {
            return;
        }
        if (LevelOf(partitions) != level)
        {
            Directory(c =>
            {
                c.Modify(partitions, new[] { new AttributeChange("msDS-Behavior-Version", ChangeOperation.Replace,
                    new[] { DirectoryValue.Of(level.ToString(CultureInfo.InvariantCulture)) }) });
                return 0;
            });
        }
        if (PassThru)
        {
            WriteObject(ReadForest().ToPSObject());
        }
    });
}
