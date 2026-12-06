using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Fine-grained password policies, the password settings objects of the
// domain's Password Settings Container, and the default password policy the
// domain root holds.
public abstract partial class ADCmdlet
{
    // Where every password settings object of the domain lives.
    protected string PasswordSettingsContainer => "CN=Password Settings Container,CN=System," + DefaultNamingContext;

    // Stops when the precedence a plan writes is already held by another
    // password settings object: "If the specified Precedence parameter is
    // already assigned to another password policy object, the cmdlet returns
    // a terminating error."
    protected void CheckPrecedenceFree(WritePlan plan, string? self)
    {
        var change = plan.Changes.LastOrDefault(c =>
            c.Attribute.Equals("msDS-PasswordSettingsPrecedence", StringComparison.OrdinalIgnoreCase) && c.Values.Count > 0);
        if (change?.Values[0].Text is not string precedence)
        {
            return;
        }
        var holder = Find(DefaultNamingContext, SearchScope.Subtree,
                          $"(&(objectClass=msDS-PasswordSettings)(msDS-PasswordSettingsPrecedence={LdapEscape.Value(precedence)}))",
                          new[] { "objectClass" })
                     .FirstOrDefault(e => self == null || !SameName(e.DistinguishedName, self));
        if (holder != null)
        {
            throw new ADException($"The precedence {precedence} is already assigned to the password policy '{holder.DistinguishedName}'.");
        }
    }

    // Gives a new password settings object, for each setting the plan leaves
    // out, the domain's own value, as samba-tool's "pso create" does: the
    // class requires every one of them, and the Windows page states no
    // default.
    protected void FillFromDomainPolicy(WritePlan plan)
    {
        var root = ReadEntry(DefaultNamingContext, PolicySettings.Values.Select(s => s.Domain).Distinct())
                   ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{DefaultNamingContext}' under: '{DefaultNamingContext}'.");
        int properties = int.TryParse(root.FirstString("pwdProperties"), out int read) ? read : 0;
        foreach (var setting in PolicySettings.Values)
        {
            if (Names(plan, setting.Pso))
            {
                continue;
            }
            string? value = setting.Kind == PolicyValue.Flag
                ? ((properties & setting.Bit) != 0 ? "TRUE" : "FALSE")
                : root.FirstString(setting.Domain);
            if (value != null)
            {
                plan.Replace(setting.Pso, new[] { DirectoryValue.Of(value) });
            }
        }
    }
}

// New-ADFineGrainedPasswordPolicy: a password settings object in the domain's
// Password Settings Container, the settings not given taken from the domain.
public sealed partial class NewADFineGrainedPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.FineGrainedPasswordPolicy, Instance, OtherAttributes);
        FillFromDomainPolicy(plan);
        var later = Deferred(plan);
        string parent = PasswordSettingsContainer;
        string rdn = "CN=" + EscapeRdn(Name!);
        CheckPrecedenceFree(plan, null);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "msDS-PasswordSettings", plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.FineGrainedPasswordPolicy, dn);
        }
    });
}

public sealed partial class SetADFineGrainedPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.FineGrainedPasswordPolicy, Identity, Instance, null, Add, Remove, Replace, Clear, PassThru,
                  (dn, plan) => CheckPrecedenceFree(plan, dn)));
}

public sealed partial class RemoveADFineGrainedPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveObject(ADTypes.FineGrainedPasswordPolicy, Identity!, null, false));
}

// Add-ADFineGrainedPasswordPolicySubject and its Remove- twin: the users and
// groups of msDS-PSOAppliesTo. Only the subjects that change are written, as
// for group members; -Partition is where the policy is looked up.
public sealed partial class AddADFineGrainedPasswordPolicySubjectCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string policy = DistinguishedNameOf(ADTypes.FineGrainedPasswordPolicy, Identity!, Partition);
        var subjects = PrincipalNames(Subjects ?? Array.Empty<ADPrincipal>(), null);
        if (!ShouldProcess(policy, "Set"))
        {
            return;
        }
        ChangeMembers(policy, subjects, add: true, strict: false, attribute: "msDS-PSOAppliesTo");
        if (PassThru)
        {
            PassThruAs(ADTypes.FineGrainedPasswordPolicy, policy);
        }
    });
}

public sealed partial class RemoveADFineGrainedPasswordPolicySubjectCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string policy = DistinguishedNameOf(ADTypes.FineGrainedPasswordPolicy, Identity!, Partition);
        var subjects = PrincipalNames(Subjects ?? Array.Empty<ADPrincipal>(), null);
        if (!ShouldProcess(policy, "Set"))
        {
            return;
        }
        ChangeMembers(policy, subjects, add: false, strict: false, attribute: "msDS-PSOAppliesTo");
        if (PassThru)
        {
            PassThruAs(ADTypes.FineGrainedPasswordPolicy, policy);
        }
    });
}

// Set-ADDefaultDomainPasswordPolicy: the password and lockout attributes of
// the domain root, the two flags in its pwdProperties, read and written back
// with only their bits changed. Every value is checked first as "samba-tool
// domain passwordsettings set" checks it: a password history of 0 to 24, a
// minimum length of 0 to 14, a minimum age of 0 to 998 days, a maximum age of
// 0 to 999 days, a lockout duration and observation window of 0 to 99999
// minutes, and a maximum age, unless it is never, greater than the minimum,
// either taken from the domain when not given. A setting is never cleared,
// since samba-tool only gives one a value, and a lockout duration or
// observation window of zero means never, as samba-tool writes it, as a
// maximum age of zero does. The values are written through Web Services, so
// that the cmdlet works wherever the module does, Windows included.
public sealed partial class SetADDefaultDomainPasswordPolicyCommand
{
    // The largest value samba-tool accepts for each setting it bounds, and
    // its unit: none for a count, a day for an age, a minute for a lockout
    // period. The smallest is zero for all of them.
    private static readonly Dictionary<string, (int Most, TimeSpan Unit, string Units)> Ranges = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PasswordHistoryCount"] = (24, TimeSpan.Zero, ""),
        ["MinPasswordLength"] = (14, TimeSpan.Zero, ""),
        ["MinPasswordAge"] = (998, TimeSpan.FromDays(1), " days"),
        ["MaxPasswordAge"] = (999, TimeSpan.FromDays(1), " days"),
        ["LockoutDuration"] = (99999, TimeSpan.FromMinutes(1), " minutes"),
        ["LockoutObservationWindow"] = (99999, TimeSpan.FromMinutes(1), " minutes"),
    };

    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string domain = DomainNamed(Identity!);
        var changes = new List<AttributeChange>();
        var given = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        int set = 0;
        int clear = 0;
        foreach (var (name, raw) in BoundProperties())
        {
            if (!PolicySettings.TryGetValue(name, out var setting))
            {
                continue;
            }
            object value = Unwrap(raw) ?? throw new ArgumentException(
                $"{name} cannot be cleared: samba-tool domain passwordsettings set only gives a setting of the domain a value.");
            CheckRange(name, setting.Kind, value);
            given[name] = value;
            if (setting.Kind == PolicyValue.Flag)
            {
                if (AsBool(name, value))
                {
                    set |= setting.Bit;
                }
                else
                {
                    clear |= setting.Bit;
                }
                continue;
            }
            changes.Add(new AttributeChange(setting.Domain, ChangeOperation.Replace,
                new[] { DirectoryValue.Of(DomainText(name, setting.Kind, value)) }));
        }
        DirectoryEntry? root = null;
        if (set != 0 || clear != 0 || given.ContainsKey("MinPasswordAge") || given.ContainsKey("MaxPasswordAge"))
        {
            root = ReadEntry(domain, new[] { "pwdProperties", "minPwdAge", "maxPwdAge" })
                   ?? throw new ADIdentityNotFoundException("Directory object not found");
        }
        if (root != null && (given.ContainsKey("MinPasswordAge") || given.ContainsKey("MaxPasswordAge")))
        {
            CheckAges(root, given);
        }
        if (!ShouldProcess(domain, "Set"))
        {
            return;
        }
        if (root != null && (set != 0 || clear != 0))
        {
            int properties = int.TryParse(root.FirstString("pwdProperties"), out int read) ? read : 0;
            changes.Add(new AttributeChange("pwdProperties", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(((properties | set) & ~clear).ToString(CultureInfo.InvariantCulture)) }));
        }
        if (changes.Count > 0)
        {
            Directory(c => { c.Modify(domain, changes); return 0; });
        }
        if (PassThru)
        {
            PassThruAs(ADTypes.DefaultDomainPasswordPolicy, domain);
        }
    });

    // Stops on a value outside the range samba-tool accepts for its setting.
    private static void CheckRange(string name, PolicyValue kind, object value)
    {
        if (!Ranges.TryGetValue(name, out var range))
        {
            return;
        }
        bool inside = kind == PolicyValue.Count
            ? Converted<int>(name, value) is int count && count >= 0 && count <= range.Most
            : Converted<TimeSpan>(name, value) is TimeSpan span && span >= TimeSpan.Zero && span <= range.Unit * range.Most;
        if (!inside)
        {
            throw new ArgumentException(
                $"{name} must be in the range of 0 to {range.Most}{range.Units}, as samba-tool domain passwordsettings set requires.");
        }
    }

    // Stops when the maximum password age, unless it is never, would not be
    // greater than the minimum, each the value given or else the domain's.
    private static void CheckAges(DirectoryEntry root, Dictionary<string, object> given)
    {
        TimeSpan min = given.TryGetValue("MinPasswordAge", out var newMin)
            ? Converted<TimeSpan>("MinPasswordAge", newMin)
            : ADTypes.Interval(root, "minPwdAge") as TimeSpan? ?? TimeSpan.Zero;
        TimeSpan max = given.TryGetValue("MaxPasswordAge", out var newMax)
            ? Converted<TimeSpan>("MaxPasswordAge", newMax)
            : ADTypes.Interval(root, "maxPwdAge") as TimeSpan? ?? TimeSpan.Zero;
        if (max != TimeSpan.Zero && min >= max)
        {
            throw new ArgumentException($"MaxPasswordAge ({max}) must be greater than MinPasswordAge ({min}), " +
                                        "as samba-tool domain passwordsettings set requires.");
        }
    }

    // A setting's value as the domain root stores it: a lockout duration or
    // observation window of zero as the value for never, as samba-tool
    // writes it.
    private static string DomainText(string name, PolicyValue kind, object value) =>
        kind == PolicyValue.Period && (name.Equals("LockoutDuration", StringComparison.OrdinalIgnoreCase) ||
                                       name.Equals("LockoutObservationWindow", StringComparison.OrdinalIgnoreCase)) &&
        Converted<TimeSpan>(name, value) == TimeSpan.Zero
            ? long.MinValue.ToString(CultureInfo.InvariantCulture)
            : PolicyText(name, kind, value);
}
