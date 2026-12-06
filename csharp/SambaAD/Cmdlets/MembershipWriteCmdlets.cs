using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Group membership writes. The Windows cmdlets ask the controller for
// permissive modify, so adding a member already there or removing one that is
// not succeeds quietly; samba-adws applies no control on a Put, so the
// cmdlets compare with the group's members first and write only the
// difference.
public abstract partial class ADCmdlet
{
    // The errors a membership write gets for a member already there (68) or
    // already gone (16, or 53 for a link removed before).
    private static bool IsMembershipNoise(ADException error) => error.ErrorCode is 1316 or 8305 or 8202 or 8245;

    // The values of a link attribute of an object, such as the members of a
    // group, by distinguished name.
    protected HashSet<string> LinkedValues(string dn, string attribute) =>
        new(Strings(ReadEntry(dn, new[] { attribute }), attribute), StringComparer.OrdinalIgnoreCase);

    // Adds members to a group or removes them, writing only what changes. With
    // strict, a member already there (add) or not there (remove) is an error,
    // as -DisablePermissiveModify asks. Another link attribute of
    // distinguished names, such as msDS-PSOAppliesTo, is changed the same way.
    protected void ChangeMembers(string groupDn, IReadOnlyCollection<string> members, bool add, bool strict,
                                 TimeSpan? timeToLive = null, string attribute = "member")
    {
        var present = LinkedValues(groupDn, attribute);
        var change = new List<string>();
        foreach (string member in members.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (present.Contains(member) == add)
            {
                if (strict)
                {
                    throw add
                        ? new ADException("The specified account name is already a member of the group", 1378, member) { IsServerError = true }
                        : new ADException("The specified account name is not a member of the group", 1377, member) { IsServerError = true };
                }
                continue;
            }
            change.Add(member);
        }
        if (change.Count == 0)
        {
            return;
        }
        var operation = add ? ChangeOperation.Add : ChangeOperation.Delete;
        Func<string, DirectoryValue> value = timeToLive is TimeSpan ttl && add
            ? dn => DirectoryValue.Of($"<TTL={(long)ttl.TotalSeconds},{dn}>".ToString(CultureInfo.InvariantCulture))
            : dn => DirectoryValue.Of(dn);
        try
        {
            Directory(c => { c.Modify(groupDn, new[] { new AttributeChange(attribute, operation, change.Select(value).ToList()) }); return 0; });
        }
        catch (ADException error) when (!strict && IsMembershipNoise(error) && change.Count > 1)
        {
            // Another change came in between; write the members one by one.
            foreach (string member in change)
            {
                try
                {
                    Directory(c => { c.Modify(groupDn, new[] { new AttributeChange(attribute, operation, new[] { value(member) }) }); return 0; });
                }
                catch (ADException again) when (IsMembershipNoise(again))
                {
                }
            }
        }
        catch (ADException error) when (!strict && IsMembershipNoise(error))
        {
        }
    }

    // The distinguished names of principals.
    protected List<string> PrincipalNames(IEnumerable<ADEntity> principals, string? partition) =>
        principals.Select(p => DistinguishedNameOf(ADTypes.Principal, p, partition)).ToList();
}

public sealed partial class AddADGroupMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string group = DistinguishedNameOf(ADTypes.Group, Identity!, Partition);
        var members = PrincipalNames(Members ?? Array.Empty<ADPrincipal>(), Partition);
        if (!ShouldProcess(group, "Set"))
        {
            return;
        }
        ChangeMembers(group, members, add: true, DisablePermissiveModify, Bound("MemberTimeToLive") ? MemberTimeToLive : null);
        if (PassThru)
        {
            PassThruAs(ADTypes.Group, group);
        }
    });
}

public sealed partial class RemoveADGroupMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string group = DistinguishedNameOf(ADTypes.Group, Identity!, Partition);
        var members = PrincipalNames(Members ?? Array.Empty<ADPrincipal>(), Partition);
        if (!ShouldProcess(group, "Set"))
        {
            return;
        }
        ChangeMembers(group, members, add: false, DisablePermissiveModify);
        if (PassThru)
        {
            PassThruAs(ADTypes.Group, group);
        }
    });
}

// Add-ADPrincipalGroupMembership and Remove-ADPrincipalGroupMembership
// collect the principals of the pipeline, then change each group once.
public abstract partial class ADCmdlet
{
    protected void ChangeGroupsOf(List<string> principals, ADGroup[]? memberOf, string? partition, bool adding, bool passThru)
    {
        if (principals.Count == 0)
        {
            return;
        }
        var groups = new List<string>();
        foreach (var group in memberOf ?? Array.Empty<ADGroup>())
        {
            Guarded(group, () => groups.Add(DistinguishedNameOf(ADTypes.Group, group, partition)));
        }
        string description = string.Join(Environment.NewLine, groups);
        bool go = adding
            ? ShouldProcess(description, "Do you want to add all the specified member(s) to the specified group(s)?", "Add members to group")
            : ShouldProcess(description, "Do you want to remove all the specified member(s) from the specified group(s)?", "Remove members from group");
        if (!go)
        {
            return;
        }
        foreach (string group in groups)
        {
            try
            {
                ChangeMembers(group, principals, adding, strict: false);
            }
            catch (Exception error) when (error is ADException or ADAccessDeniedException or ArgumentException)
            {
                WriteError(RecordFor(error, group));
            }
        }
        if (passThru)
        {
            foreach (string principal in principals.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                PassThruAs(ADTypes.Principal, principal);
            }
        }
    }
}

public sealed partial class AddADPrincipalGroupMembershipCommand
{
    private readonly List<string> principals = new();

    protected override void ProcessRecord() => Guarded(Identity, () =>
        principals.Add(DistinguishedNameOf(ADTypes.Principal, Identity!, Partition)));

    protected override void EndProcessing() => ChangeGroupsOf(principals, MemberOf, Partition, adding: true, PassThru);
}

public sealed partial class RemoveADPrincipalGroupMembershipCommand
{
    private readonly List<string> principals = new();

    protected override void ProcessRecord() => Guarded(Identity, () =>
        principals.Add(DistinguishedNameOf(ADTypes.Principal, Identity!, Partition)));

    protected override void EndProcessing() => ChangeGroupsOf(principals, MemberOf, Partition, adding: false, PassThru);
}
