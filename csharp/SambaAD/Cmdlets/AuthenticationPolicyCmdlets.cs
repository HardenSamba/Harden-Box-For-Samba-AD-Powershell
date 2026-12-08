using System;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Authentication policies and silos, with the checks of samba-tool domain
// auth policy and domain auth silo (samba/netcmd/domain/auth/policy/policy.py,
// silo/silo.py and silo/member.py) and of samba-tool user auth silo
// (samba/netcmd/user/auth/silo.py): a name used once, the TGT lifetimes
// between 45 and 2147483647 minutes, the SDDL conditions converted with the
// domain's SID, a silo member granted or revoked by one change of
// msDS-AuthNPolicySiloMembers.
public abstract partial class ADCmdlet
{
    // Stops when an object of the type already has the name, with
    // samba-tool's message (AuthenticationPolicy.get and
    // AuthenticationSilo.get by cn).
    protected void CheckNameFree(ADType type, string name, string kind)
    {
        string filter = $"(&(objectClass={type.ObjectClass})(cn={LdapEscape.Value(name)}))";
        if (Find(DefaultBase(type), SearchScope.OneLevel, filter, new[] { "cn" }).Count > 0)
        {
            throw new ADIdentityAlreadyExistsException($"{kind} {name} already exists.", 8305, null, null);
        }
    }

    // Grant- and Revoke-ADAuthenticationPolicySiloAccess: one add or delete
    // of the account in msDS-AuthNPolicySiloMembers, as samba-tool's
    // AuthenticationSilo.grant and revoke write it, with their messages.
    protected void ChangeSiloAccess(ADEntity silo, ADEntity account, bool grant, bool passThru)
    {
        string siloDn = DistinguishedNameOf(ADTypes.AuthenticationPolicySilo, silo, null);
        string accountDn = DistinguishedNameOf(ADTypes.Account, account, null);
        if (!ShouldProcess(siloDn, "Set"))
        {
            return;
        }
        var plan = new WritePlan();
        plan.Changes.Add(new AttributeChange("msDS-AuthNPolicySiloMembers", grant ? ChangeOperation.Add : ChangeOperation.Delete, One(accountDn)));
        try
        {
            Apply(siloDn, plan);
        }
        catch (ADException error) when (error is not ADIdentityNotFoundException)
        {
            throw new ADException((grant ? "Failed to grant access to silo member: " : "Failed to revoke silo member: ") + error.Message,
                                  error.ErrorCode, error.ServerErrorMessage, error) { IsServerError = error.IsServerError };
        }
        if (passThru)
        {
            PassThruAs(ADTypes.AuthenticationPolicySilo, siloDn);
        }
    }
}

public sealed partial class GetADAuthenticationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.AuthenticationPolicy, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

// New-ADAuthenticationPolicy: samba-tool domain auth policy create's checks,
// and the Windows defaults of the cmdlet: audited unless -Enforce, and
// RollingNTLMSecret Disabled as samba-tool writes it.
public sealed partial class NewADAuthenticationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.AuthenticationPolicy;
        CheckNameFree(type, Name!, "Authentication policy");
        NewServicesObject(type, Name!, Instance, OtherAttributes, PassThru, plan =>
        {
            if (!Names(plan, "msDS-AuthNPolicyEnforced"))
            {
                plan.Replace("msDS-AuthNPolicyEnforced", TrueFalse(false));
            }
            if (!Names(plan, "msDS-StrongNTLMPolicy"))
            {
                plan.Replace("msDS-StrongNTLMPolicy", One(((int)ADStrongNTLMPolicyType.Disabled).ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }
        });
    });
}

public sealed partial class SetADAuthenticationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.AuthenticationPolicy, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADAuthenticationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.AuthenticationPolicy, Identity!));
}

public sealed partial class GetADAuthenticationPolicySiloCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        GetServicesObjects(ADTypes.AuthenticationPolicySilo, Identity, Filter, LDAPFilter, Properties, ResultPageSize, ResultSetSize));
}

// New-ADAuthenticationPolicySilo: samba-tool domain auth silo create's
// checks, the policies found as it finds them, audited unless -Enforce.
public sealed partial class NewADAuthenticationPolicySiloCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var type = ADTypes.AuthenticationPolicySilo;
        CheckNameFree(type, Name!, "Authentication silo");
        NewServicesObject(type, Name!, Instance, OtherAttributes, PassThru, plan =>
        {
            if (!Names(plan, "msDS-AuthNPolicySiloEnforced"))
            {
                plan.Replace("msDS-AuthNPolicySiloEnforced", TrueFalse(false));
            }
        });
    });
}

public sealed partial class SetADAuthenticationPolicySiloCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetServicesObject(ADTypes.AuthenticationPolicySilo, Identity, Instance, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADAuthenticationPolicySiloCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        RemoveServicesObject(ADTypes.AuthenticationPolicySilo, Identity!));
}

public sealed partial class GrantADAuthenticationPolicySiloAccessCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeSiloAccess(Identity!, Account!, grant: true, PassThru));
}

public sealed partial class RevokeADAuthenticationPolicySiloAccessCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
        ChangeSiloAccess(Identity!, Account!, grant: false, PassThru));
}

// Set-ADAccountAuthenticationPolicySilo: the silo and the policy assigned to
// an account, $null clearing either. As samba-tool user auth silo assign
// reports it, an account assigned to a silo it is not a member of is named
// in a warning: the KDC applies the silo only to its members.
public sealed partial class SetADAccountAuthenticationPolicySiloCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string account = DistinguishedNameOf(ADTypes.Account, Identity!, null);
        var plan = new WritePlan();
        string? silo = null;
        if (Bound("AuthenticationPolicySilo"))
        {
            silo = AuthenticationPolicySilo == null ? null : DistinguishedNameOf(ADTypes.AuthenticationPolicySilo, AuthenticationPolicySilo, null);
            plan.Replace("msDS-AssignedAuthNPolicySilo", silo == null ? NoValue : One(silo));
        }
        if (Bound("AuthenticationPolicy"))
        {
            plan.Replace("msDS-AssignedAuthNPolicy", AuthenticationPolicy == null ? NoValue : One(AuthenticationPolicyOf(AuthenticationPolicy)));
        }
        if (!ShouldProcess(account, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(account, plan);
        }
        if (silo != null && ReadEntry(silo, new[] { "msDS-AuthNPolicySiloMembers" }) is DirectoryEntry entry &&
            !entry.ValuesOf("msDS-AuthNPolicySiloMembers").Any(m => string.Equals(m.ToString(), account, StringComparison.OrdinalIgnoreCase)))
        {
            WriteWarning($"'{account}' is assigned to the authentication silo '{silo}' but is not one of its members; " +
                         "Grant-ADAuthenticationPolicySiloAccess makes it one.");
        }
        if (PassThru)
        {
            PassThruAs(ADTypes.Account, account);
        }
    });
}
