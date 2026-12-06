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
// with only their bits changed.
public sealed partial class SetADDefaultDomainPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string domain = DomainNamed(Identity!);
        var changes = new List<AttributeChange>();
        int set = 0;
        int clear = 0;
        foreach (var (name, raw) in BoundProperties())
        {
            if (!PolicySettings.TryGetValue(name, out var setting))
            {
                continue;
            }
            object? value = Unwrap(raw);
            if (setting.Kind == PolicyValue.Flag)
            {
                if (value != null)
                {
                    if (AsBool(name, value))
                    {
                        set |= setting.Bit;
                    }
                    else
                    {
                        clear |= setting.Bit;
                    }
                }
                continue;
            }
            changes.Add(new AttributeChange(setting.Domain, ChangeOperation.Replace, value == null
                ? Array.Empty<DirectoryValue>()
                : new[] { DirectoryValue.Of(PolicyText(name, setting.Kind, value)) }));
        }
        if (!ShouldProcess(domain, "Set"))
        {
            return;
        }
        if (set != 0 || clear != 0)
        {
            var root = ReadEntry(domain, new[] { "pwdProperties" })
                       ?? throw new ADIdentityNotFoundException("Directory object not found");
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
}
