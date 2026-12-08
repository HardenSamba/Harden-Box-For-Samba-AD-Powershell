using System;
using System.Linq;
using System.Security.Cryptography;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Central access rules and policies. samba-tool has no command for them; they
// are written as [MS-ADA2] and [MS-ADTS] describe them. The permissions and
// the resource condition of a rule are SDDL text, checked with the module's
// SDDL conversion before they are stored as given.
public sealed partial class GetADCentralAccessRuleCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.CentralAccessRule, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

public sealed partial class NewADCentralAccessRuleCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
        NewServicesObject(ADTypes.CentralAccessRule, Name!, Instance, null, PassThru));
}

public sealed partial class SetADCentralAccessRuleCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.CentralAccessRule, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADCentralAccessRuleCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.CentralAccessRule, Identity!));
}

public sealed partial class GetADCentralAccessPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.CentralAccessPolicy, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

// New-ADCentralAccessPolicy: the policy gets a new central access policy ID,
// the SID of authority 17 (S-1-17-...) that file servers find it by and that
// no other policy of the forest has. Samba does not make one, so the cmdlet
// does.
public sealed partial class NewADCentralAccessPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
        NewServicesObject(ADTypes.CentralAccessPolicy, Name!, Instance, null, PassThru, plan =>
        {
            TakeSpecial(plan, "PolicyID", out _);
            plan.Replace("msAuthz-CentralAccessPolicyID", new[] { DirectoryValue.Of(NewCentralAccessPolicyId()) });
        }));

    private byte[] NewCentralAccessPolicyId()
    {
        string container = DefaultBase(ADTypes.CentralAccessPolicy);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            var parts = Enumerable.Range(0, 4).Select(_ => BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4), 0));
            var sid = new SecurityIdentifier("S-1-17-" + string.Join("-", parts));
            byte[] bytes = sid.ToBytes();
            if (Find(container, SearchScope.OneLevel, $"(msAuthz-CentralAccessPolicyID={LdapEscape.Bytes(bytes)})", new[] { "cn" }).Count == 0)
            {
                return bytes;
            }
        }
        throw new ADException("No central access policy ID could be made that no other policy has.");
    }
}

public sealed partial class SetADCentralAccessPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.CentralAccessPolicy, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADCentralAccessPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.CentralAccessPolicy, Identity!));
}

// Add-ADCentralAccessPolicyMember and its Remove- twin: the rules of
// msAuthz-MemberRulesInCentralAccessPolicy, only those that change written.
public sealed partial class AddADCentralAccessPolicyMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeServicesMembers(ADTypes.CentralAccessPolicy, Identity!, ADTypes.CentralAccessRule, Members, add: true, PassThru));
}

public sealed partial class RemoveADCentralAccessPolicyMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeServicesMembers(ADTypes.CentralAccessPolicy, Identity!, ADTypes.CentralAccessRule, Members, add: false, PassThru));
}
