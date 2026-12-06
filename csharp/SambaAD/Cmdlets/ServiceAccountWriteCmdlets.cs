using System;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// New-ADServiceAccount: a group managed service account by default, under
// the domain's Managed Service Accounts container. Its password is the
// domain controller's to compute from the KDS root key, so it is created
// enabled unless -Enabled $false, with msDS-ManagedPasswordInterval 30 days
// unless -ManagedPasswordIntervalInDays gives another ("If set to 0 then the
// default is used"). -RestrictToSingleComputer makes a standalone managed
// service account instead, created as a computer is: disabled, given
// -AccountPassword or a random password, then enabled unless asked
// otherwise. -RestrictToOutboundAuthenticationOnly makes a group account
// without a DNS host name.
public sealed partial class NewADServiceAccountCommand
{
    private const int DefaultPasswordInterval = 30;

    protected override void ProcessRecord()
    {
        if (CreateDelegatedServiceAccount)
        {
            NotSupported("New-ADServiceAccount -CreateDelegatedServiceAccount cannot be carried out against a Samba domain " +
                         "controller: delegated managed service accounts are absent from the Samba schema.");
            return;
        }
        Guarded(Name, () =>
        {
            bool standalone = RestrictToSingleComputer;
            var plan = CreationPlan(ADTypes.ServiceAccount, Instance, OtherAttributes);
            bool enable = (plan.UacSet & 0x2) == 0;
            if (!Names(plan, "sAMAccountName"))
            {
                plan.Replace("sAMAccountName", new[] { DirectoryValue.Of(Name + "$") });
            }
            if (!standalone && (!Names(plan, "msDS-ManagedPasswordInterval") ||
                                Bound("ManagedPasswordIntervalInDays") && ManagedPasswordIntervalInDays == 0))
            {
                plan.Replace("msDS-ManagedPasswordInterval",
                             new[] { DirectoryValue.Of(DefaultPasswordInterval.ToString(System.Globalization.CultureInfo.InvariantCulture)) });
            }
            if (standalone)
            {
                plan.SetBit(0x2, true);
            }
            else if (enable)
            {
                // Without a userAccountControl of its own, Samba creates the
                // account disabled with no password required (0x1022); the
                // Windows cmdlet's account is a plain enabled one (0x1000).
                plan.SetBit(0x2, false);
            }
            var later = Deferred(plan);
            string parent = Path ?? WellKnownContainer(ManagedServiceAccountsContainerGuid);
            string rdn = "CN=" + EscapeRdn(Name!);
            if (!ShouldProcess(rdn + "," + parent, "New"))
            {
                return;
            }
            string objectClass = standalone ? "msDS-ManagedServiceAccount" : "msDS-GroupManagedServiceAccount";
            string dn = CreateObject(rdn, parent, objectClass, plan, 0x1000);
            if (standalone)
            {
                string password = AccountPassword != null ? Plain(AccountPassword) : RandomPassword();
                Directory(c => { c.SetPassword(dn, DefaultNamingContext, password); return 0; });
                if (enable)
                {
                    later.SetBit(0x2, false);
                }
            }
            Apply(dn, later);
            if (PassThru)
            {
                PassThruAs(ADTypes.ServiceAccount, dn);
            }
        });
    }
}

public sealed partial class SetADServiceAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.ServiceAccount, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADServiceAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveObject(ADTypes.ServiceAccount, Identity!, Partition, false));
}

// Add-ADComputerServiceAccount and its Remove- twin: the service accounts of
// the computer's msDS-HostServiceAccount, whose back link is the account's
// HostComputers. Only the accounts that change are written.
public sealed partial class AddADComputerServiceAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string computer = DistinguishedNameOf(ADTypes.Computer, Identity!, Partition);
        var accounts = (ServiceAccount ?? Array.Empty<ADServiceAccount>())
                       .Select(a => DistinguishedNameOf(ADTypes.ServiceAccount, a, Partition)).ToList();
        if (!ShouldProcess(computer, "Set"))
        {
            return;
        }
        ChangeMembers(computer, accounts, add: true, strict: false, attribute: "msDS-HostServiceAccount");
        if (PassThru)
        {
            PassThruAs(ADTypes.Computer, computer);
        }
    });
}

public sealed partial class RemoveADComputerServiceAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string computer = DistinguishedNameOf(ADTypes.Computer, Identity!, Partition);
        var accounts = (ServiceAccount ?? Array.Empty<ADServiceAccount>())
                       .Select(a => DistinguishedNameOf(ADTypes.ServiceAccount, a, Partition)).ToList();
        if (!ShouldProcess(computer, "Set"))
        {
            return;
        }
        ChangeMembers(computer, accounts, add: false, strict: false, attribute: "msDS-HostServiceAccount");
        if (PassThru)
        {
            PassThruAs(ADTypes.Computer, computer);
        }
    });
}
