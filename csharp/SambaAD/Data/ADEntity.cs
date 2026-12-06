using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using System.Text.RegularExpressions;
using SambaAD.Data;

namespace SambaAD.Management;

// The root of the module's object types, as ADEntity is in the Windows
// module. An instance is either an object a cmdlet read, carrying its
// properties, or an identity a caller gave: a distinguished name, a GUID, a
// SID or a name, as text, Guid, SecurityIdentifier or another object.
// PowerShell converts a parameter value through the constructors. It converts
// to its distinguished name, as the Windows objects do, so "$user" is the DN.
public class ADEntity
{
    private static readonly Regex DistinguishedNameShape = new(@"^[A-Za-z][A-Za-z0-9-]*\s*=", RegexOptions.CultureInvariant);
    private static readonly Regex SidShape = new(@"^S-1-[0-9]+(-[0-9]+)+$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    internal string IdentityText { get; private set; } = "";
    internal string? IdentityDistinguishedName { get; private set; }
    internal Guid? IdentityGuid { get; private set; }
    internal SecurityIdentifier? IdentitySid { get; private set; }
    internal ADType? ReadAs { get; private set; }
    internal string? ReadFrom { get; private set; }
    internal IReadOnlyList<KeyValuePair<string, object?>> Values { get; private set; } = Array.Empty<KeyValuePair<string, object?>>();

    public ADEntity()
    {
    }

    public ADEntity(string identity)
    {
        IdentityText = identity.Trim();
        if (System.Guid.TryParse(IdentityText, out var guid))
        {
            IdentityGuid = guid;
        }
        else if (SidShape.IsMatch(IdentityText))
        {
            try { IdentitySid = new SecurityIdentifier(IdentityText); } catch (ArgumentException) { }
        }
        else if (DistinguishedNameShape.IsMatch(IdentityText))
        {
            IdentityDistinguishedName = IdentityText;
        }
    }

    public ADEntity(Guid guid)
    {
        IdentityGuid = guid;
        IdentityText = guid.ToString();
    }

    public ADEntity(SecurityIdentifier sid)
    {
        IdentitySid = sid;
        IdentityText = sid.Value;
    }

    public ADEntity(ADEntity identity)
    {
        IdentityText = identity.IdentityText;
        IdentityDistinguishedName = identity.IdentityDistinguishedName;
        IdentityGuid = identity.IdentityGuid;
        IdentitySid = identity.IdentitySid;
    }

    // Whether the identity can only be an account or object name.
    internal bool IsName => IdentityDistinguishedName == null && IdentityGuid == null && IdentitySid == null;

    public override string ToString() => IdentityDistinguishedName ?? IdentityText;

    // The object of the .NET type of an AD type for what a cmdlet read: the
    // default properties of the type, then each requested one, a Windows
    // property name or an LDAP attribute, every one present, $null when the
    // object holds no value.
    internal static ADEntity Read(DirectoryEntry entry, ADType type, IReadOnlyCollection<string> requested,
                                  bool all, string server)
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in type.Defaults)
        {
            values[property.Name] = property.Read(entry);
        }
        if (all)
        {
            foreach (var property in type.Properties)
            {
                values.TryAdd(property.Name, property.Read(entry));
            }
            foreach (var attribute in entry.Attributes.Values)
            {
                if (!values.ContainsKey(attribute.Name))
                {
                    values[attribute.Name] = Shape(ValueCodec.DecodeAll(attribute));
                }
            }
        }
        foreach (string name in requested)
        {
            if (name == "*" || values.ContainsKey(name))
            {
                continue;
            }
            var property = type.Property(name);
            if (property != null)
            {
                values[property.Name] = property.Read(entry);
                continue;
            }
            var attribute = entry[name];
            values[attribute?.Name ?? name] = attribute == null ? null : Shape(ValueCodec.DecodeAll(attribute));
        }
        var made = (ADEntity)Activator.CreateInstance(type.ClrType)!;
        made.IdentityDistinguishedName = entry.DistinguishedName;
        made.IdentityText = entry.DistinguishedName;
        made.IdentityGuid = entry["objectGUID"]?.Values.FirstOrDefault() is byte[] raw && raw.Length == 16 ? new Guid(raw) : null;
        made.IdentitySid = entry["objectSid"]?.Values.FirstOrDefault() is byte[] rawSid
            ? ValueCodec.Sid(rawSid) as SecurityIdentifier : null;
        made.ReadAs = type;
        made.ReadFrom = server;
        made.Values = values.ToList();
        return made;
    }

    // The object of an AD type whose properties a cmdlet computed from several
    // reads, such as a domain or a domain controller.
    internal static ADEntity Make(ADType type, string distinguishedName, IEnumerable<KeyValuePair<string, object?>> values,
                                  string server, Guid? guid = null, SecurityIdentifier? sid = null)
    {
        var made = (ADEntity)Activator.CreateInstance(type.ClrType)!;
        made.IdentityDistinguishedName = distinguishedName;
        made.IdentityText = distinguishedName;
        made.IdentityGuid = guid;
        made.IdentitySid = sid;
        made.ReadAs = type;
        made.ReadFrom = server;
        made.Values = values.ToList();
        return made;
    }

    // Replaces the value of one property of an object a cmdlet read.
    internal void SetValue(string name, object? value) =>
        Values = Values.Select(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase)
            ? new KeyValuePair<string, object?>(p.Key, value) : p).ToList();

    // The value of one property of an object a cmdlet read, or null.
    internal object? ValueOf(string name) =>
        Values.FirstOrDefault(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;

    // The PowerShell object for an entity read from the directory: its
    // properties as note properties, sorted without regard to case as the
    // Windows module lists them, the default display limited to them, and the
    // type names the format data and scripts look for.
    internal PSObject ToPSObject()
    {
        var shown = PSObject.AsPSObject(this);
        if (ReadAs != null)
        {
            shown.TypeNames.Clear();
            foreach (string name in ReadAs.TypeNames)
            {
                shown.TypeNames.Add(name);
            }
        }
        string[] names = Values.Select(p => p.Key).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (var pair in Values.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
        {
            shown.Properties.Add(new PSNoteProperty(pair.Key, CopyOf(pair.Value)));
        }
        shown.Properties.Add(new PSNoteProperty("PropertyNames", names));
        shown.Properties.Add(new PSNoteProperty("AddedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("RemovedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("ModifiedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("PropertyCount", Values.Count));
        var display = new PSPropertySet("DefaultDisplayPropertySet", names);
        shown.Members.Add(new PSMemberSet("PSStandardMembers", new PSMemberInfo[] { display }));
        return shown;
    }

    // A list value as a copy, so that the values read stay as they were read
    // whatever the caller does to the object shown.
    private static object? CopyOf(object? value) => value switch
    {
        Array array => array.Clone(),
        System.Collections.IList list when value.GetType().IsGenericType &&
                                           value.GetType().GetGenericTypeDefinition() == typeof(List<>) =>
            Activator.CreateInstance(value.GetType(), list),
        _ => value,
    };

    // One value stays a single value, several become a collection.
    private static object? Shape(List<object?> decoded) =>
        decoded.Count switch
        {
            0 => null,
            1 => decoded[0],
            _ => decoded.ToArray(),
        };
}

// A replication schedule of a site or a connection, as the Windows module's
// ActiveDirectorySchedule carries it: seven days of 24 hours of four quarters.
public sealed class ActiveDirectorySchedule
{
    public bool[,,] RawSchedule { get; set; } = new bool[7, 24, 4];
}

// A suggested value of a claim type or a resource property.
public sealed class ADSuggestedValueEntry
{
    public object? Value { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }

    public ADSuggestedValueEntry()
    {
    }

    public ADSuggestedValueEntry(object value, string displayName, string description)
    {
        Value = value;
        DisplayName = displayName;
        Description = description;
    }
}
