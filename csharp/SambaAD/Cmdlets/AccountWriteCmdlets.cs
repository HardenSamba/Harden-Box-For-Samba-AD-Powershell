using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Management.Automation;
using System.Management.Automation.Host;
using System.Security;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// What the account cmdlets share: the account's distinguished name and one
// write of its account bits or of one attribute.
public abstract partial class ADCmdlet
{
    protected void WriteAccount(ADEntity identity, string? partition, bool passThru, Action<string, WritePlan> fill)
    {
        string dn = DistinguishedNameOf(ADTypes.Account, identity, partition);
        if (!ShouldProcess(dn, "Set"))
        {
            return;
        }
        var plan = new WritePlan();
        fill(dn, plan);
        if (!plan.IsEmpty)
        {
            Apply(dn, plan);
        }
        if (passThru)
        {
            PassThruAs(ADTypes.Account, dn);
        }
    }
}

public sealed partial class EnableADAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        WriteAccount(Identity!, Partition, PassThru, (_, plan) => plan.SetBit(0x2, false)));
}

public sealed partial class DisableADAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        WriteAccount(Identity!, Partition, PassThru, (_, plan) => plan.SetBit(0x2, true)));
}

// Unlock-ADAccount: lockoutTime set to 0, the one value it may be given,
// which also resets the bad password count.
public sealed partial class UnlockADAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        WriteAccount(Identity!, Partition, PassThru, (_, plan) => plan.Replace("lockoutTime", new[] { DirectoryValue.Of("0") })));
}

// Set-ADAccountControl: the account bits and the descriptor edit of each
// Boolean given, in one write.
public sealed partial class SetADAccountControlCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        WriteAccount(Identity!, Partition, PassThru, (_, plan) => ApplyProperties(plan, ADTypes.Account, BoundProperties())));
}

// Set-ADAccountExpiration: an absolute date, local time unless it says
// otherwise, or an interval from now.
public sealed partial class SetADAccountExpirationCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        bool byDate = Bound("DateTime") && DateTime != null;
        bool byInterval = Bound("TimeSpan");
        if (byDate == byInterval)
        {
            throw new ArgumentException("Specify either the DateTime or the TimeSpan parameter.");
        }
        long expires = byDate ? FileTime(DateTime!.Value) : System.DateTime.Now.Add(TimeSpan).ToFileTime();
        WriteAccount(Identity!, Partition, PassThru, (_, plan) =>
            plan.Replace("accountExpires", new[] { DirectoryValue.Of(expires.ToString(CultureInfo.InvariantCulture)) }));
    });
}

// Clear-ADAccountExpiration: accountExpires set to 0, never.
public sealed partial class ClearADAccountExpirationCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        WriteAccount(Identity!, Partition, PassThru, (_, plan) => plan.Replace("accountExpires", new[] { DirectoryValue.Of("0") })));
}

// Set-ADAccountPassword: -Reset sets the password as an administrator does;
// otherwise the password is changed with the current one. A password not
// given is asked for, as the Windows cmdlet asks.
public sealed partial class SetADAccountPasswordCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string dn = DistinguishedNameOf(ADTypes.Account, Identity!, Partition);
        if (!ShouldProcess(dn, "Set"))
        {
            return;
        }
        string partition = Partition ?? DefaultNamingContext;
        bool reset = Reset || (NewPassword != null && OldPassword == null);
        if (reset)
        {
            string password = Plain(NewPassword ?? Ask($"Please enter the desired password for '{dn}'", true));
            Directory(c => { c.SetPassword(dn, partition, password); return 0; });
        }
        else
        {
            string current = Plain(OldPassword ?? Ask($"Please enter the current password for '{dn}'", false));
            string desired = Plain(NewPassword ?? Ask($"Please enter the desired password for '{dn}'", true));
            Directory(c => { c.ChangePassword(dn, partition, current, desired); return 0; });
        }
        if (PassThru)
        {
            PassThruAs(ADTypes.Account, dn);
        }
    });

    // A password typed at the host, twice for a new one.
    private SecureString Ask(string message, bool repeat)
    {
        var fields = new Collection<FieldDescription> { Field("Password") };
        if (repeat)
        {
            fields.Add(Field("Repeat Password"));
        }
        Dictionary<string, PSObject> answers = Host.UI.Prompt("", message, fields);
        var first = answers["Password"].BaseObject as SecureString ?? new SecureString();
        if (repeat && Plain(first) != Plain(answers["Repeat Password"].BaseObject as SecureString ?? new SecureString()))
        {
            throw new ArgumentException("The passwords entered do not match.");
        }
        return first;
    }

    private static FieldDescription Field(string name)
    {
        var field = new FieldDescription(name);
        field.SetParameterType(typeof(SecureString));
        return field;
    }
}
