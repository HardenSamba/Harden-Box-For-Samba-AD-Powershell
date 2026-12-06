using System;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Get-ADGroupMember: the members of a group, those whose primary group it is
// included, as the Windows module lists them; with -Recursive, the members
// of its nested groups in their place, each once.
public sealed partial class GetADGroupMemberCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var group = ResolveEntry(ADTypes.Group, Identity!, Partition, MemberAttributes());
        var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { group.DistinguishedName };
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var member in Members(group, groups, written))
        {
            WriteObject(member.ToPSObject());
        }
    });

    private static List<string> MemberAttributes()
    {
        var attributes = AttributesFor(ADTypes.Principal, null);
        attributes.Add("member");
        return attributes;
    }

    private IEnumerable<ADEntity> Members(DirectoryEntry group, HashSet<string> groups, HashSet<string> written)
    {
        var attributes = MemberAttributes();
        var entries = Strings(group, "member").Select(dn => ReadEntry(dn, attributes)).OfType<DirectoryEntry>().ToList();
        if (SidOf(group, "objectSid")?.Value is string sid)
        {
            string rid = sid.Substring(sid.LastIndexOf('-') + 1);
            entries.AddRange(Find(DefaultNamingContext, SearchScope.Subtree, $"(primaryGroupID={rid})", attributes));
        }
        foreach (var entry in entries)
        {
            bool isGroup = entry.ValuesOf("objectClass").OfType<string>().Contains("group", StringComparer.OrdinalIgnoreCase);
            if (Recursive && isGroup)
            {
                if (groups.Add(entry.DistinguishedName))
                {
                    foreach (var nested in Members(entry, groups, written))
                    {
                        yield return nested;
                    }
                }
            }
            else if (written.Add(entry.DistinguishedName))
            {
                yield return Build(ADTypes.Principal, entry, null);
            }
        }
    }
}

// Get-ADPrincipalGroupMembership: the groups a principal is a direct member
// of, its primary group included.
public sealed partial class GetADPrincipalGroupMembershipCommand
{
    protected override void ProcessRecord()
    {
        if (ResourceContextServer != null)
        {
            NotYetImplemented("Get-ADPrincipalGroupMembership -ResourceContextServer is not implemented in SambaAD yet.");
            return;
        }
        Guarded(Identity, () =>
        {
            var principal = ResolveEntry(ADTypes.Principal, Identity!, Partition,
                                         new[] { "objectClass", "objectGUID", "objectSid", "memberOf", "primaryGroupID" });
            var groupAttributes = AttributesFor(ADTypes.Group, null);
            IEnumerable<DirectoryEntry> groups = ResourceContextPartition != null
                ? Find(ResourceContextPartition, SearchScope.Subtree,
                       $"(&(objectClass=group)(member={Query.LdapEscape.Value(principal.DistinguishedName)}))", groupAttributes)
                : Strings(principal, "memberOf").Select(dn => ReadEntry(dn, groupAttributes)).OfType<DirectoryEntry>().ToList();
            foreach (var group in groups)
            {
                WriteObject(Build(ADTypes.Group, group, null).ToPSObject());
            }
            if (ResourceContextPartition == null && principal.FirstString("primaryGroupID") is string primary &&
                SidOf(principal, "objectSid")?.Value is string sid)
            {
                string groupSid = sid.Substring(0, sid.LastIndexOf('-') + 1) + primary;
                foreach (var group in Find(DefaultNamingContext, SearchScope.Subtree, $"(objectSid={groupSid})", groupAttributes))
                {
                    WriteObject(Build(ADTypes.Group, group, null).ToPSObject());
                }
            }
        });
    }
}

// Get-ADAccountAuthorizationGroup: the security groups of an account's token,
// from its tokenGroups attribute, the domain's groups and the well-known
// security principals alike.
public sealed partial class GetADAccountAuthorizationGroupCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var account = ResolveEntry(ADTypes.Account, Identity!, Partition, new[] { "objectGUID" });
        var token = ReadEntry(account.DistinguishedName, new[] { "tokenGroups" });
        var attributes = AttributesFor(ADTypes.Group, null);
        string[] bases = { DefaultNamingContext, ConfigurationNamingContext };
        foreach (object raw in token?.ValuesOf("tokenGroups") ?? Array.Empty<object>())
        {
            string? sid = raw is byte[] bytes ? (ValueCodec.Sid(bytes) as SecurityIdentifier)?.Value : raw as string;
            if (sid == null)
            {
                continue;
            }
            var group = bases.Select(b => Find(b, SearchScope.Subtree, $"(objectSid={sid})", attributes).FirstOrDefault())
                             .FirstOrDefault(e => e != null);
            if (group != null)
            {
                WriteObject(Build(ADTypes.Group, group, null).ToPSObject());
            }
        }
    });
}

// Get-ADFineGrainedPasswordPolicySubject: the users and groups a password
// settings object applies to.
public sealed partial class GetADFineGrainedPasswordPolicySubjectCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var policy = ResolveEntry(ADTypes.FineGrainedPasswordPolicy, Identity!, null, new[] { "msDS-PSOAppliesTo" });
        foreach (string dn in Strings(policy, "msDS-PSOAppliesTo"))
        {
            if (ReadAs(ADTypes.Principal, dn) is ADEntity subject)
            {
                WriteObject(subject.ToPSObject());
            }
        }
    });
}

// Get-ADUserResultantPasswordPolicy: the password settings object that
// applies to a user, from msDS-ResultantPSO; nothing when the domain policy
// applies.
public sealed partial class GetADUserResultantPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var user = ResolveEntry(ADTypes.User, Identity!, Partition, new[] { "objectGUID" });
        string? resultant = ReadEntry(user.DistinguishedName, new[] { "msDS-ResultantPSO" })?.FirstString("msDS-ResultantPSO");
        if (resultant != null && ReadAs(ADTypes.FineGrainedPasswordPolicy, resultant) is ADEntity policy)
        {
            WriteObject(policy.ToPSObject());
        }
    });
}

// Get-ADComputerServiceAccount: the managed service accounts a computer hosts.
public sealed partial class GetADComputerServiceAccountCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var computer = ResolveEntry(ADTypes.Computer, Identity!, Partition, new[] { "msDS-HostServiceAccount" });
        foreach (string dn in Strings(computer, "msDS-HostServiceAccount"))
        {
            if (ReadAs(ADTypes.ServiceAccount, dn) is ADEntity account)
            {
                WriteObject(account.ToPSObject());
            }
        }
    });
}

// Search-ADAccount: the user, computer and service accounts in one of the
// states its switches name, with the properties the Windows cmdlet shows.
public sealed partial class SearchADAccountCommand
{
    private static readonly TimeSpan ExpiringWindow = TimeSpan.FromDays(5);
    private static readonly TimeSpan InactiveWindow = TimeSpan.FromDays(15);

    protected override void ProcessRecord() => Guarded(null, () =>
    {
        if (UsersOnly && ComputersOnly)
        {
            throw new ArgumentException("-UsersOnly and -ComputersOnly cannot be used together.");
        }
        bool bound(string name) => MyInvocation.BoundParameters.ContainsKey(name);
        long now = System.DateTime.UtcNow.ToFileTimeUtc();
        string kind = UsersOnly ? "(!(objectClass=computer))" : ComputersOnly ? "(objectClass=computer)" : "";
        Func<ADEntity, bool> keep = _ => true;
        string state;
        switch (ParameterSetName)
        {
            case "AccountExpired":
                state = $"(&(accountExpires>=1)(accountExpires<={now}))";
                break;
            case "AccountExpiring":
                long until = DateTime is System.DateTime expiring ? expiring.ToUniversalTime().ToFileTimeUtc()
                    : System.DateTime.UtcNow.Add(bound("TimeSpan") ? TimeSpan : ExpiringWindow).ToFileTimeUtc();
                state = $"(&(accountExpires>={now})(accountExpires<={until}))";
                break;
            case "AccountInactive":
                long since = DateTime is System.DateTime inactive ? inactive.ToUniversalTime().ToFileTimeUtc()
                    : System.DateTime.UtcNow.Subtract(bound("TimeSpan") ? TimeSpan : InactiveWindow).ToFileTimeUtc();
                state = $"(|(lastLogonTimestamp<={since})(!(lastLogonTimestamp=*)))";
                break;
            case "LockedOut":
                state = "(lockoutTime>=1)";
                keep = a => Equals(a.ValueOf("LockedOut"), true);
                break;
            case "PasswordExpired":
                state = "(!(userAccountControl:1.2.840.113556.1.4.803:=65536))";
                keep = a => Equals(a.ValueOf("PasswordExpired"), true);
                break;
            case "PasswordNeverExpires":
                state = "(userAccountControl:1.2.840.113556.1.4.803:=65536)";
                break;
            default:
                state = "(userAccountControl:1.2.840.113556.1.4.803:=2)";
                break;
        }
        int pageSize = ResultPageSize > 0 ? ResultPageSize : 256;
        var scope = bound("SearchScope") ? SearchScope : ADSearchScope.Subtree;
        int written = 0;
        foreach (var account in Search(ADTypes.Account, SearchBase ?? DefaultNamingContext, scope, $"(&{state}{kind})", null,
                                       pageSize, 0))
        {
            if (!keep(account))
            {
                continue;
            }
            if (ResultSetSize is int limit && written >= limit)
            {
                break;
            }
            WriteObject(account.ToPSObject());
            written++;
        }
    });
}
