using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The domain and forest writes: attributes of the domain root and of the
// partitions container, and the functional levels, msDS-Behavior-Version of
// each. The settings that samba-tool can change are checked before anything is
// written as samba-tool checks them: the functional levels as "samba-tool
// domain level raise" does, the UPN and SPN suffixes as "samba-tool domain
// trust namespaces" does. They are still written through Web Services, so that
// the cmdlets work wherever the module does, Windows included.
public abstract partial class ADCmdlet
{
    // The functional levels "samba-tool domain level raise" sets, the choices
    // of its --domain-level and --forest-level: Windows Server 2003 to 2016.
    // Neither Windows 2000, nor the Windows Server 2003 interim level, nor
    // Windows Server 2025 is one of them.
    private static readonly int[] SambaLevels = { 2, 3, 4, 5, 6, 7 };

    // A domain functional level by its Windows name, or its number when it has none.
    protected static string DomainLevelName(int level) =>
        ADTypes.DomainMode(level.ToString(CultureInfo.InvariantCulture))?.ToString() ?? level.ToString(CultureInfo.InvariantCulture);

    // A forest functional level by its Windows name, or its number when it has none.
    protected static string ForestLevelName(int level) =>
        ADTypes.ForestMode(level.ToString(CultureInfo.InvariantCulture))?.ToString() ?? level.ToString(CultureInfo.InvariantCulture);

    // Stops on a level that samba-tool does not set.
    protected static void CheckSambaKnows(int level, string mode)
    {
        if (Array.IndexOf(SambaLevels, level) < 0)
        {
            throw new ArgumentException($"The functional level {mode} cannot be set: samba-tool domain level raise sets only " +
                                        "the levels of Windows Server 2003 to 2016.");
        }
    }

    // The levels "samba-tool domain level raise" reads before it changes one:
    // the forest's, the domain's, whether the domain still runs in mixed
    // mode, the domain's cross-reference, which must be the only one naming
    // it, and the NTDS Settings object of every domain controller of the
    // forest, one without a level counting as Windows 2000. Stops, as
    // samba-tool does, while they disagree: a forest above its domain, or a
    // domain above a controller.
    protected (int Forest, int Domain, bool Mixed, string CrossRef, List<DirectoryEntry> Agents) CurrentLevels(string domain)
    {
        var partitions = ReadEntry(PartitionsContainer, new[] { "msDS-Behavior-Version" })
                         ?? throw new ADException($"The partitions container '{PartitionsContainer}' was not found.");
        int forest = int.TryParse(partitions.FirstString("msDS-Behavior-Version"), out int held) ? held : 0;
        var root = ReadEntry(domain, new[] { "msDS-Behavior-Version", "nTMixedDomain" })
                   ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{domain}' under: '{domain}'.");
        var crossRefs = Find(PartitionsContainer, SearchScope.OneLevel, "(objectClass=crossRef)", new[] { "nCName" })
                        .Where(d => SameName(d.FirstString("nCName"), domain)).ToList();
        if (crossRefs.Count != 1)
        {
            throw new ADException($"The partitions container holds {crossRefs.Count} cross-references to '{domain}', where " +
                                  "samba-tool domain level raise needs exactly one.");
        }
        int level = int.TryParse(root.FirstString("msDS-Behavior-Version"), out int own) ? own : 0;
        bool mixed = int.TryParse(root.FirstString("nTMixedDomain"), out int flag) && flag != 0;
        var agents = DirectoryAgents();
        if (agents.Count == 0)
        {
            throw new ADException("No NTDS Settings object of a domain controller was found under the sites.");
        }
        int lowest = agents.Min(a => int.TryParse(a.FirstString("msDS-Behavior-Version"), out int dc) ? dc : 0);
        if (forest < 0 || level < 0 || lowest < 0)
        {
            throw new ADException("A functional level of the domain, the forest or a domain controller is invalid; correct it before changing a level.");
        }
        if (forest > level)
        {
            throw new ADException($"The forest functional level, {ForestLevelName(forest)}, is higher than the domain functional level, " +
                                  $"{DomainLevelName(level)}; correct this before changing a level.");
        }
        if (level > lowest)
        {
            throw new ADException($"The domain functional level, {DomainLevelName(level)}, is higher than the lowest level a domain " +
                                  $"controller runs at, {DomainLevelName(lowest)}; correct this before changing a level.");
        }
        return (forest, level, mixed, crossRefs[0].DistinguishedName, agents);
    }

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

    // Writes one attribute of an object, letting be a refusal as unwilling to
    // perform when asked to, as samba-tool does for a domain's cross-reference.
    protected void WriteOne(string dn, string attribute, string value, bool unwillingIsFine)
    {
        var change = new[] { new AttributeChange(attribute, ChangeOperation.Replace, new[] { DirectoryValue.Of(value) }) };
        try
        {
            Directory(c => { c.Modify(dn, change); return 0; });
        }
        catch (ADException unwilling) when (unwillingIsFine && unwilling.ErrorCode == 8245)
        {
        }
    }
}

// Set-ADDomain: msDS-AllowedDNSSuffixes, msDS-LogonTimeSyncInterval (whole
// days, at least one), managedBy and
// msDS-ExpirePasswordsOnSmartCardOnlyAccounts of the domain root, then the
// -Remove, -Add, -Replace and -Clear tables; or the properties of -Instance
// changed since Get-ADDomain read it. No samba-tool command changes any of
// these settings, so there are no samba-tool checks to follow here.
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
// container, each from a table of Add, Remove and Replace, or $null to clear. The suffixes are checked and written as
// "samba-tool domain trust namespaces" checks and writes them with
// --add-upn-suffix, --delete-upn-suffix, --add-spn-suffix and
// --delete-spn-suffix: no suffix begins with "*.", none is both added and
// removed, one added must not be there already and one removed must be, case
// aside; then the whole list the changes leave replaces the attribute in one
// write. As samba-tool, it changes them only through a controller of the
// forest root domain.
public sealed partial class SetADForestCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        CheckForestNamed(ReadForest(), Identity!);
        string own = DefaultNamingContext;
        string root = NamingContext("rootDomainNamingContext");
        if (!SameName(own, root))
        {
            throw new ADException($"The domain of the server, '{own}', is not the forest root, '{root}': samba-tool domain " +
                                  "trust namespaces changes the suffixes only through a controller of the forest root domain.");
        }
        string partitions = PartitionsContainer;
        var stored = ReadEntry(partitions, new[] { "uPNSuffixes", "msDS-SPNSuffixes" });
        var plan = new WritePlan();
        if (Bound("UPNSuffixes"))
        {
            plan.Replace("uPNSuffixes", Suffixes("UPNSuffixes", UPNSuffixes, stored, "uPNSuffixes"));
        }
        if (Bound("SPNSuffixes"))
        {
            plan.Replace("msDS-SPNSuffixes", Suffixes("SPNSuffixes", SPNSuffixes, stored, "msDS-SPNSuffixes"));
        }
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

    // The suffixes a parameter leaves, from those the partitions container
    // holds: the Remove entries taken out, the Add entries put in, then the
    // Replace entries in their place when there are some; $null leaves none.
    private static IReadOnlyList<DirectoryValue> Suffixes(string parameter, object? value, DirectoryEntry? stored, string attribute)
    {
        value = Unwrap(value);
        if (value == null)
        {
            return Array.Empty<DirectoryValue>();
        }
        if (value is not Hashtable table)
        {
            throw new ArgumentException($"{parameter} takes a table of Add, Remove and Replace, or $null.");
        }
        var list = stored?.ValuesOf(attribute).OfType<string>().ToList() ?? new List<string>();
        var removed = Texts(parameter, "Remove", Entry(table, "Remove"));
        var added = Texts(parameter, "Add", Entry(table, "Add"));
        var both = added.FirstOrDefault(a => removed.Contains(a, StringComparer.OrdinalIgnoreCase));
        if (both != null)
        {
            throw new ArgumentException($"The suffix '{both}' is both added to and removed from {parameter}.");
        }
        foreach (string suffix in removed)
        {
            int index = list.FindIndex(s => s.Equals(suffix, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                throw new ADException($"The suffix '{suffix}' cannot be removed from {parameter}: the forest does not have it.");
            }
            list.RemoveAt(index);
        }
        foreach (string suffix in added)
        {
            if (list.Contains(suffix, StringComparer.OrdinalIgnoreCase))
            {
                throw new ADException($"The suffix '{suffix}' cannot be added to {parameter}: the forest has it already.");
            }
            list.Add(suffix);
        }
        if (Entry(table, "Replace") is object replace)
        {
            list = Distinct(parameter, Texts(parameter, "Replace", replace));
        }
        return list.Select(DirectoryValue.Of).ToList();
    }

    // The value of a key of a table, the case of the key aside; null when
    // the table has no such key.
    private static object? Entry(Hashtable table, string key) =>
        table.Keys.Cast<object>().FirstOrDefault(k => key.Equals(k.ToString(), StringComparison.OrdinalIgnoreCase)) is object found
            ? table[found] ?? new object[0]
            : null;

    // The suffixes an entry of a table gives, at least one when the entry is
    // there, none of which may begin with "*.".
    private static List<string> Texts(string parameter, string key, object? value)
    {
        if (value == null)
        {
            return new List<string>();
        }
        var texts = Enumerate(value).Select(v => v.ToString() ?? "").Where(t => t.Length > 0).ToList();
        if (texts.Count == 0)
        {
            throw new ArgumentException($"The {key} value for {parameter} is null or empty; pass $null to the parameter to clear it.");
        }
        var wildcard = texts.FirstOrDefault(t => t.StartsWith("*.", StringComparison.Ordinal));
        if (wildcard != null)
        {
            throw new ArgumentException($"The suffix '{wildcard}' of {parameter} should not begin with '*.'.");
        }
        return texts;
    }

    // A list of suffixes that names none twice, the case aside.
    private static List<string> Distinct(string parameter, List<string> texts)
    {
        var twice = texts.GroupBy(t => t, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (twice != null)
        {
            throw new ArgumentException($"The suffix '{twice.Key}' is given twice for {parameter}.");
        }
        return texts;
    }
}

// Set-ADDomainMode, as "samba-tool domain level raise --domain-level" does
// it: the level must be one samba-tool sets, above the domain's current level,
// and at most the level every domain controller of the forest runs at; a
// level is never lowered, nor set again. A domain that still runs in mixed
// mode may also be set to its own level, which takes it out of mixed mode:
// nTMixedDomain 0 on the domain root and its cross-reference first. There
// samba-tool would accept a lower level too; the module does not, so that no
// level is ever lowered. Then msDS-Behavior-Version is written to the
// domain root and to the domain's cross-reference in the partitions
// container: a Samba controller does not carry the level over to the
// cross-reference by itself, which the forest level is checked against. A
// controller that keeps it itself and refuses the cross-reference write as
// unwilling to perform is let be, as samba-tool does. The Windows cmdlet is
// sent to the PDC emulator; here -Server names the controller.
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
        CheckSambaKnows(level, DomainMode.ToString());
        var current = CurrentLevels(domain);
        if (level < current.Domain || (level == current.Domain && !current.Mixed))
        {
            throw new ADException($"The domain functional level can only be raised: {DomainMode} is not above the current level, " +
                                  $"{DomainLevelName(current.Domain)}.");
        }
        CheckControllersReach(current.Agents, level, DomainMode.ToString());
        if (!ShouldProcess(domain, "Set"))
        {
            return;
        }
        if (current.Mixed)
        {
            WriteOne(domain, "nTMixedDomain", "0", unwillingIsFine: false);
            WriteOne(current.CrossRef, "nTMixedDomain", "0", unwillingIsFine: true);
        }
        string text = level.ToString(CultureInfo.InvariantCulture);
        WriteOne(domain, "msDS-Behavior-Version", text, unwillingIsFine: false);
        WriteOne(current.CrossRef, "msDS-Behavior-Version", text, unwillingIsFine: true);
        if (PassThru)
        {
            WriteObject(ReadDomain(domain).ToPSObject());
        }
    });
}

// Set-ADForestMode, as "samba-tool domain level raise --forest-level" does
// it: the level must be one samba-tool sets and above the forest's current
// level, so it is never lowered nor set again, and at most the level of this
// controller's domain, as its domain root gives it. As before, it must also be
// at most the level of every other domain of the forest, as their
// cross-references give it, and of every domain controller of the forest,
// which samba-tool leaves to its check that no domain runs above a controller. Then
// msDS-Behavior-Version is written to the partitions container. The Windows
// cmdlet is sent to the schema master; here -Server names the controller.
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
        CheckSambaKnows(level, ForestMode.ToString());
        string home = DefaultNamingContext;
        var current = CurrentLevels(home);
        if (level <= current.Forest)
        {
            throw new ADException($"The forest functional level can only be raised: {ForestMode} is not above the current level, " +
                                  $"{ForestLevelName(current.Forest)}.");
        }
        string partitions = PartitionsContainer;
        var domains = Find(partitions, SearchScope.OneLevel, "(&(objectClass=crossRef)(systemFlags:1.2.840.113556.1.4.803:=2))",
                           new[] { "msDS-Behavior-Version", "dnsRoot", "nCName" });
        var lower = domains.Where(d => !SameName(d.FirstString("nCName"), home) &&
                                       (int.TryParse(d.FirstString("msDS-Behavior-Version"), out int own) ? own : 0) < level)
                           .Select(d => d.FirstString("dnsRoot") ?? d.DistinguishedName).ToList();
        if (current.Domain < level)
        {
            lower.Add(domains.FirstOrDefault(d => SameName(d.FirstString("nCName"), home))?.FirstString("dnsRoot") ?? home);
        }
        if (lower.Count > 0)
        {
            throw new ADException($"The forest functional level cannot be higher than the functional level of the domain(s) " +
                                  $"{string.Join(", ", lower.Distinct(StringComparer.OrdinalIgnoreCase))}.");
        }
        CheckControllersReach(current.Agents, level, ForestMode.ToString());
        if (!ShouldProcess(partitions, "Set"))
        {
            return;
        }
        WriteOne(partitions, "msDS-Behavior-Version", level.ToString(CultureInfo.InvariantCulture), unwillingIsFine: false);
        if (PassThru)
        {
            WriteObject(ReadForest().ToPSObject());
        }
    });
}
