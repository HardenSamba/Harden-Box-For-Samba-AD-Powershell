using System;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The password replication policy of a read-only domain controller, kept on
// its computer account: msDS-RevealOnDemandGroup, the allowed list, and
// msDS-NeverRevealGroup, the denied list; msDS-RevealedUsers lists the
// accounts whose secrets it holds, msDS-AuthenticatedToAccountlist those it
// has authenticated. A writable domain controller has no such policy: as the
// Windows cmdlets do, "If you specify a writeable domain controller ... the
// cmdlet returns a non-terminating error", and moves on to the next one.
public abstract partial class ADCmdlet
{
    protected const string AllowedListAttribute = "msDS-RevealOnDemandGroup";
    protected const string DeniedListAttribute = "msDS-NeverRevealGroup";

    // The read-only domain controller an identity names, or null after a
    // non-terminating error when it names a writable one. Without an
    // identity, the controller -Server names.
    protected ADEntity? ReadOnlyController(ADEntity? identity)
    {
        var controllers = ReadDomainControllers();
        var controller = identity == null ? CurrentController(controllers) : ControllerNamed(controllers, identity);
        if (Equals(controller.ValueOf("IsReadOnly"), true) && controller.ValueOf("ComputerObjectDN") is string)
        {
            return controller;
        }
        WriteError(RecordFor(new ADException(
            $"The domain controller '{controller.ValueOf("HostName") ?? controller.ValueOf("Name")}' is not a read-only domain " +
            "controller: only a read-only domain controller has a password replication policy."), identity));
        return null;
    }

    // The distinguished names a link attribute of a read-only domain
    // controller's computer account holds; for msDS-RevealedUsers, whose
    // values are DN-Binary ("B:<length>:<hex>:<dn>"), the names alone, once
    // each.
    protected List<string> ControllerLinks(ADEntity controller, string attribute)
    {
        var values = Strings(ReadEntry((string)controller.ValueOf("ComputerObjectDN")!, new[] { attribute }), attribute);
        return values.Select(v => v.StartsWith("B:", StringComparison.OrdinalIgnoreCase) && v.Split(':', 4) is { Length: 4 } parts
                                      ? parts[3] : v)
                     .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}

// Add-ADDomainControllerPasswordReplicationPolicy: principals added to the
// allowed or the denied list, only those not already there.
public sealed partial class AddADDomainControllerPasswordReplicationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var controller = ReadOnlyController(Identity);
        if (controller == null)
        {
            return;
        }
        string computer = (string)controller.ValueOf("ComputerObjectDN")!;
        bool allowed = ParameterSetName == "AllowedPRP";
        var principals = PrincipalNames((allowed ? AllowedList : DeniedList) ?? Array.Empty<ADPrincipal>(), null);
        if (!ShouldProcess(computer, "Set"))
        {
            return;
        }
        ChangeMembers(computer, principals, add: true, strict: false,
                      attribute: allowed ? AllowedListAttribute : DeniedListAttribute);
    });
}

// Remove-ADDomainControllerPasswordReplicationPolicy: principals taken out
// of the allowed or the denied list.
public sealed partial class RemoveADDomainControllerPasswordReplicationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var controller = ReadOnlyController(Identity);
        if (controller == null)
        {
            return;
        }
        string computer = (string)controller.ValueOf("ComputerObjectDN")!;
        bool allowed = ParameterSetName == "AllowedPRP";
        var principals = PrincipalNames((allowed ? AllowedList : DeniedList) ?? Array.Empty<ADPrincipal>(), null);
        if (!ShouldProcess(computer, "Set"))
        {
            return;
        }
        ChangeMembers(computer, principals, add: false, strict: false,
                      attribute: allowed ? AllowedListAttribute : DeniedListAttribute);
        if (PassThru)
        {
            WriteObject(ReadOnlyController(Identity)?.ToPSObject());
        }
    });
}

// Get-ADDomainControllerPasswordReplicationPolicy: the principals of the
// allowed list, or with -Denied of the denied list.
public sealed partial class GetADDomainControllerPasswordReplicationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var controller = ReadOnlyController(Identity);
        if (controller == null)
        {
            return;
        }
        string attribute = ParameterSetName == "DeniedPRP" ? DeniedListAttribute : AllowedListAttribute;
        foreach (string dn in ControllerLinks(controller, attribute))
        {
            if (ReadAs(ADTypes.Principal, dn) is ADEntity principal)
            {
                WriteObject(principal.ToPSObject());
            }
        }
    });
}

// Get-ADDomainControllerPasswordReplicationPolicyUsage: the accounts whose
// secrets the controller holds (msDS-RevealedUsers), or with
// -AuthenticatedAccounts those it has authenticated
// (msDS-AuthenticatedToAccountlist).
public sealed partial class GetADDomainControllerPasswordReplicationPolicyUsageCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var controller = ReadOnlyController(Identity);
        if (controller == null)
        {
            return;
        }
        string attribute = ParameterSetName == "AuthenticatedAccounts" ? "msDS-AuthenticatedToAccountlist" : "msDS-RevealedUsers";
        foreach (string dn in ControllerLinks(controller, attribute))
        {
            if (ReadAs(ADTypes.Account, dn) is ADEntity account)
            {
                WriteObject(account.ToPSObject());
            }
        }
    });
}

// Get-ADAccountResultantPasswordReplicationPolicy: whether a read-only
// domain controller may hold the account's secrets. The account, or a group
// of its token (tokenGroups), on the denied list gives DenyExplicit; else on
// the allowed list, Allow; else DenyImplicit.
public sealed partial class GetADAccountResultantPasswordReplicationPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var controller = ReadOnlyController(DomainController);
        if (controller == null)
        {
            return;
        }
        var account = ResolveEntry(ADTypes.Account, Identity!, Partition, new[] { "objectSid" });
        var token = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (SidOf(account, "objectSid")?.Value is string own)
        {
            token.Add(own);
        }
        foreach (object raw in ReadEntry(account.DistinguishedName, new[] { "tokenGroups" })?.ValuesOf("tokenGroups") ?? Array.Empty<object>())
        {
            if ((raw is byte[] bytes ? (ValueCodec.Sid(bytes) as SecurityIdentifier)?.Value : raw as string) is string sid)
            {
                token.Add(sid);
            }
        }
        bool Listed(string attribute) => ControllerLinks(controller, attribute)
            .Select(dn => ReadEntry(dn, new[] { "objectSid" }))
            .Any(e => e != null && SidOf(e, "objectSid")?.Value is string sid && token.Contains(sid));
        var result = Listed(DeniedListAttribute) ? ADResultantPasswordReplicationPolicy.DenyExplicit
                   : Listed(AllowedListAttribute) ? ADResultantPasswordReplicationPolicy.Allow
                   : ADResultantPasswordReplicationPolicy.DenyImplicit;
        WriteObject(result);
    });
}
