using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// How every cmdlet reads the directory: resolving an identity to one object
// of a type, searching with paging and streaming the results, checking
// -Properties against the schema, and translating -Filter.
public abstract partial class ADCmdlet
{
    // The attribute names each server's schema defines, filled as names are
    // asked about, so a session pays once per name.
    private static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, bool>> KnownAttributes =
        new(StringComparer.OrdinalIgnoreCase);

    // A naming context of the controller, read once per session.
    protected string NamingContext(string name) => Directory(c => c.NamingContext(name));

    protected string DefaultNamingContext => NamingContext("defaultNamingContext");

    // The LDAP controls the reads of this cmdlet carry: none, or Show Deleted
    // and Show Deactivated Links for a cmdlet that reads deleted objects.
    protected virtual IReadOnlyCollection<string>? ReadControls => null;

    // The controls -IncludeDeletedObjects sends, as the Windows cmdlets name them.
    protected static readonly IReadOnlyCollection<string> DeletedObjectControls =
        new[] { Adws.ShowDeletedControl, Adws.ShowDeactivatedLinkControl };

    // Runs a directory search lazily, translating what the transport throws
    // while the results are read, so the first object is written before the
    // last page arrives.
    protected IEnumerable<T> DirectoryStream<T>(Func<DirectoryClient, IEnumerable<T>> search)
    {
        using var results = Directory(c => search(c).GetEnumerator());
        while (true)
        {
            T item;
            if (!Directory(_ => results.MoveNext()))
            {
                yield break;
            }
            item = results.Current;
            yield return item;
        }
    }

    // The LDAP attributes to fetch for a type: those behind its default set,
    // behind each property asked for, objectClass and objectGUID. Those of a
    // companion object are read with it.
    protected static List<string> AttributesFor(ADType type, IEnumerable<string>? properties)
    {
        var names = new List<string> { "objectClass", "objectGUID" };
        foreach (var property in type.Defaults.Where(p => !p.OnCompanion))
        {
            names.AddRange(property.Attributes);
        }
        foreach (string requested in properties ?? Array.Empty<string>())
        {
            var property = type.Property(requested.Trim());
            if (property != null)
            {
                if (!property.OnCompanion)
                {
                    names.AddRange(property.Attributes);
                }
            }
            else if (requested.Trim() != "*")
            {
                names.Add(requested.Trim());
            }
        }
        return names.Where(n => !n.Equals("distinguishedName", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    // Refuses a -Properties name that is neither a property of the type nor
    // an attribute the schema defines, as the Windows module refuses it.
    protected void CheckProperties(ADType type, IEnumerable<string>? properties)
    {
        string? invalid = FirstUnknownAttribute((properties ?? Array.Empty<string>())
            .Select(p => p.Trim())
            .Where(p => p != "*" && type.Property(p) == null));
        if (invalid != null)
        {
            throw new ArgumentException($"One or more properties are invalid.{Environment.NewLine}Parameter name: {invalid}");
        }
    }

    // The first of the names that the controller's schema does not define as
    // an attribute, or null.
    protected string? FirstUnknownAttribute(IEnumerable<string> names)
    {
        var unknown = names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count == 0)
        {
            return null;
        }
        var known = KnownAttributes.GetOrAdd(ControllerName.Host + "|" + ControllerName.Instance,
            _ => new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase));
        var ask = unknown.Where(n => !known.ContainsKey(n)).ToList();
        if (ask.Count > 0)
        {
            string schema = NamingContext("schemaNamingContext");
            string filter = "(|" + string.Concat(ask.Select(n => $"(lDAPDisplayName={LdapEscape.Value(n)})")) + ")";
            var found = DirectoryStream(c => c.Search(schema, Transport.SearchScope.OneLevel, filter,
                new[] { "lDAPDisplayName" }, 256, 0))
                .Select(e => e.FirstString("lDAPDisplayName") ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (string name in ask)
            {
                known[name] = found.Contains(name);
            }
        }
        return unknown.FirstOrDefault(n => !known[n]);
    }

    // Builds the object of a type for one entry, reading the whole object when
    // -Properties holds the wildcard.
    protected ADEntity Build(ADType type, DirectoryEntry entry, IReadOnlyCollection<string>? properties)
    {
        var requested = properties?.Select(p => p.Trim()).ToList() ?? new List<string>();
        bool all = requested.Contains("*");
        var source = all ? Directory(c => c.GetWhole(entry.DistinguishedName, ReadControls)) : entry;
        if (type.CompanionRdn != null)
        {
            source = source.WithCompanion(ReadCompanion(type, source.DistinguishedName, requested, all));
        }
        var made = ADEntity.Read(source, type, requested, all, ControllerName.Host);
        foreach (var (name, value) in made.Values.ToList())
        {
            if (value is TrusteeList trustees)
            {
                made.SetValue(name, trustees.Select(PrincipalNameOf).ToList());
            }
            else if (value is StoredDescriptor descriptor)
            {
                made.SetValue(name, DescriptorText(descriptor.Bytes));
            }
        }
        return made;
    }

    // The companion object of an object, with the attributes of the
    // properties shown that it holds; null when none is shown or it is absent.
    private DirectoryEntry? ReadCompanion(ADType type, string distinguishedName, IReadOnlyCollection<string> requested, bool all)
    {
        var attributes = type.Properties
            .Where(p => p.OnCompanion && (all || p.IsDefault || requested.Contains(p.Name, StringComparer.OrdinalIgnoreCase)))
            .SelectMany(p => p.Attributes).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return attributes.Count == 0 ? null : ReadEntry(type.CompanionRdn + "," + distinguishedName, attributes);
    }

    // The SID of the domain of the controller, which the SID aliases of SDDL
    // such as DA are relative to, read once per controller.
    protected SecurityIdentifier DomainSid => DomainSids.GetOrAdd(ControllerName.Host + "|" + ControllerName.Instance, _ =>
        SidOf(ReadEntry(DefaultNamingContext, new[] { "objectSid" }) ??
              throw new ADIdentityNotFoundException($"Cannot read the domain '{DefaultNamingContext}'."), "objectSid")
        ?? throw new ADException($"The domain '{DefaultNamingContext}' has no SID."));

    private static readonly ConcurrentDictionary<string, SecurityIdentifier> DomainSids = new(StringComparer.OrdinalIgnoreCase);

    // A security descriptor as its SDDL text, written as Samba writes it; one
    // the module cannot write as text is left as its bytes.
    private object DescriptorText(byte[] bytes)
    {
        try
        {
            return Sddl.ToText(bytes, DomainSid);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or IndexOutOfRangeException or
                                                  InvalidOperationException)
        {
            return bytes;
        }
    }

    // The distinguished name of the object of the domain that holds a SID,
    // or the SID itself when none does, such as a well-known principal.
    private string PrincipalNameOf(SecurityIdentifier sid) =>
        Find(DefaultNamingContext, Transport.SearchScope.Subtree, $"(objectSid={sid.Value})", new[] { "objectClass" })
            .FirstOrDefault()?.DistinguishedName ?? sid.Value;

    // Searches for objects of a type and yields them as they arrive.
    protected IEnumerable<ADEntity> Search(ADType type, string searchBase, ADSearchScope scope, string ldapFilter,
                                           IReadOnlyCollection<string>? properties, int pageSize, int sizeLimit)
    {
        string filter = type.ClassFilter == "(objectClass=*)" ? ldapFilter : $"(&{type.ClassFilter}{ldapFilter})";
        var attributes = AttributesFor(type, properties);
        foreach (var entry in DirectoryStream(c => c.Search(searchBase, (Transport.SearchScope)(int)scope, filter,
                     attributes, pageSize, sizeLimit, ReadControls)))
        {
            yield return Build(type, entry, properties);
        }
    }

    // Finds the one object of a type an identity names, in the partition given
    // or the type's own, as on Windows: a distinguished name by a base read; a
    // GUID, a SID or a name by a search.
    protected ADEntity Resolve(ADType type, ADEntity identity, string? partition, IReadOnlyCollection<string>? properties) =>
        Build(type, ResolveEntry(type, identity, partition, AttributesFor(type, properties)), properties);

    // Finds the entry of the one object of a type an identity names, with the
    // attributes given.
    protected DirectoryEntry ResolveEntry(ADType type, ADEntity identity, string? partition, IReadOnlyCollection<string> attributes)
    {
        string where = partition ?? DefaultBase(type);
        string filter;
        string searchBase = where;
        var scope = Transport.SearchScope.Subtree;
        if (identity.IdentityDistinguishedName != null)
        {
            filter = type.ClassFilter;
            searchBase = identity.IdentityDistinguishedName;
            scope = Transport.SearchScope.Base;
        }
        else if (identity.IdentityGuid is Guid guid)
        {
            filter = $"(&{type.ClassFilter}(objectGUID={LdapEscape.Bytes(guid.ToByteArray())}))";
        }
        else if (identity.IdentitySid != null && type.AcceptsSid)
        {
            filter = $"(&{type.ClassFilter}(objectSid={identity.IdentitySid.Value}))";
        }
        else if (type.AcceptsAccountName)
        {
            string name = LdapEscape.Value(identity.IdentityText);
            string names = type.AccountSuffix.Length > 0 && !identity.IdentityText.EndsWith(type.AccountSuffix, StringComparison.Ordinal)
                ? $"(|(sAMAccountName={name})(sAMAccountName={name}{type.AccountSuffix}))"
                : $"(sAMAccountName={name})";
            filter = $"(&{type.ClassFilter}{names})";
        }
        else if (type.DisplayNameIdentity)
        {
            string name = LdapEscape.Value(identity.IdentityText);
            filter = $"(&{type.ClassFilter}(|({type.NameAttribute}={name})(displayName={name})))";
        }
        else
        {
            filter = $"(&{type.ClassFilter}({type.NameAttribute}={LdapEscape.Value(identity.IdentityText)}))";
        }
        List<DirectoryEntry> found;
        try
        {
            found = DirectoryStream(c => c.Search(searchBase, scope, filter, attributes, 2, 2, ReadControls)).ToList();
        }
        catch (ADIdentityNotFoundException)
        {
            found = new List<DirectoryEntry>();
        }
        if (found.Count == 0)
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{where}'.");
        }
        if (found.Count > 1)
        {
            throw new ADMultipleMatchingIdentitiesException($"Multiple objects were found with identity: '{identity.IdentityText}' under: '{where}'.");
        }
        return found[0];
    }

    // The entry of one object read by its distinguished name with the
    // attributes given, or null when there is none.
    protected DirectoryEntry? ReadEntry(string distinguishedName, IEnumerable<string> attributes)
    {
        try
        {
            return DirectoryStream(c => c.Search(distinguishedName, Transport.SearchScope.Base, "(objectClass=*)",
                attributes.ToList(), 1, 1, ReadControls)).FirstOrDefault();
        }
        catch (ADIdentityNotFoundException)
        {
            return null;
        }
    }

    // Every entry under a base that a filter selects, with the attributes given.
    protected List<DirectoryEntry> Find(string searchBase, Transport.SearchScope scope, string filter, IEnumerable<string> attributes)
    {
        try
        {
            return DirectoryStream(c => c.Search(searchBase, scope, filter, attributes.ToList(), 256, 0, ReadControls)).ToList();
        }
        catch (ADIdentityNotFoundException)
        {
            return new List<DirectoryEntry>();
        }
    }

    // The object of a type for an entry read by its distinguished name, with
    // the type's default properties, or null when there is none.
    protected ADEntity? ReadAs(ADType type, string distinguishedName, IReadOnlyCollection<string>? properties = null)
    {
        var entry = ReadEntry(distinguishedName, AttributesFor(type, properties));
        return entry == null ? null : Build(type, entry, properties);
    }

    // Where a type's objects are searched when the caller names no base: the
    // domain, or the configuration partition for the types kept there.
    protected string DefaultBase(ADType type)
    {
        string partition = type.Container switch
        {
            ADContainer.Configuration => NamingContext("configurationNamingContext"),
            _ => DefaultNamingContext,
        };
        return type.BaseRdn.Length == 0 ? partition : type.BaseRdn + "," + partition;
    }

    // Translates -Filter for a type, reading $variables from the caller.
    protected string TranslateFilter(ADType type, string expression) =>
        new FilterTranslator(FilterTerms.For(type), ResolveVariable).Translate(expression);

    protected object? ResolveVariable(string reference)
    {
        string path = reference.TrimStart('$');
        string[] parts = path.Split('.');
        object? value = SessionState.PSVariable.GetValue(parts[0]);
        foreach (string member in parts.Skip(1))
        {
            if (value == null) break;
            value = PSObject.AsPSObject(value).Properties[member]?.Value;
        }
        return value is PSObject wrapped ? wrapped.BaseObject : value;
    }

    // Writes entities as the PowerShell objects the cmdlet returns.
    protected void WriteEntities(IEnumerable<ADEntity> entities)
    {
        foreach (var entity in entities)
        {
            WriteObject(entity.ToPSObject());
        }
    }
}
