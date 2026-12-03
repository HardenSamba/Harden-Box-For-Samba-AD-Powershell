using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using SambaAD.Management;

namespace SambaAD.Data;

// The object a cmdlet returns, before PowerShell sees it: the identity fields
// the pipeline binds by, the type it was read as, and its properties in the
// order they are shown. It converts to its distinguished name, as the Windows
// ADObject does, so "$user" is the DN.
public sealed class ADEntity
{
    internal string DistinguishedName { get; }
    internal Guid? ObjectGuid { get; }
    internal SecurityIdentifier? Sid { get; }
    internal ADType Type { get; }
    internal string Server { get; }
    internal IReadOnlyList<KeyValuePair<string, object?>> Values { get; }

    internal ADEntity(string dn, Guid? guid, SecurityIdentifier? sid, ADType type, string server,
                    IReadOnlyList<KeyValuePair<string, object?>> values)
    {
        DistinguishedName = dn;
        ObjectGuid = guid;
        Sid = sid;
        Type = type;
        Server = server;
        Values = values;
    }

    public override string ToString() => DistinguishedName;

    // The PowerShell object for this entity: its properties as note properties,
    // sorted without regard to case as the Windows module lists them, and the
    // type names the format file and scripts look for.
    public PSObject ToPSObject()
    {
        var shown = PSObject.AsPSObject(this);
        shown.TypeNames.Clear();
        foreach (string name in Type.TypeNames)
        {
            shown.TypeNames.Add(name);
        }
        shown.TypeNames.Add(typeof(ADEntity).FullName!);
        foreach (var pair in Values.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase))
        {
            shown.Properties.Add(new PSNoteProperty(pair.Key, pair.Value));
        }
        string[] names = Values.Select(p => p.Key).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
        shown.Properties.Add(new PSNoteProperty("PropertyNames", names));
        shown.Properties.Add(new PSNoteProperty("AddedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("RemovedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("ModifiedProperties", Array.Empty<string>()));
        shown.Properties.Add(new PSNoteProperty("PropertyCount", Values.Count));
        var display = new PSPropertySet("DefaultDisplayPropertySet", names);
        shown.Members.Add(new PSMemberSet("PSStandardMembers", new PSMemberInfo[] { display }));
        return shown;
    }

    // Builds an entity from a directory entry: the default properties of its
    // type, then each requested one, a Windows property name or an LDAP
    // attribute, every one present, $null when the object holds no value.
    public static ADEntity From(DirectoryEntry entry, ADType type, IReadOnlyCollection<string> requested,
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
        Guid? guid = values.TryGetValue("ObjectGUID", out object? g) && g is Guid gg ? gg
                   : entry["objectGUID"]?.Values.FirstOrDefault() is byte[] raw && raw.Length == 16 ? new Guid(raw) : null;
        SecurityIdentifier? sid = values.TryGetValue("SID", out object? s) ? s as SecurityIdentifier
                   : entry["objectSid"]?.Values.FirstOrDefault() is byte[] rawSid ? ValueCodec.Sid(rawSid) as SecurityIdentifier : null;
        return new ADEntity(entry.DistinguishedName, guid, sid, type, server, values.ToList());
    }

    // One value stays a single value, several become a collection, as the
    // property value collection of the Windows module shows them.
    private static object? Shape(List<object?> decoded) =>
        decoded.Count switch
        {
            0 => null,
            1 => decoded[0],
            _ => decoded.ToArray(),
        };
}
