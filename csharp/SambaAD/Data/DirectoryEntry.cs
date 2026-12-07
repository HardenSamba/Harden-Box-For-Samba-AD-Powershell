using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using SambaAD.Transport;

namespace SambaAD.Data;

// One attribute as Web Services sent it: its LDAP display name, the syntax the
// server named in the LdapSyntax attribute, and its values as raw text or
// bytes, before any conversion into what a cmdlet returns.
public sealed class DirectoryAttribute
{
    public string Name { get; }
    public string Syntax { get; }
    public IReadOnlyList<object> Values { get; }

    public DirectoryAttribute(string name, string syntax, IReadOnlyList<object> values)
    {
        Name = name;
        Syntax = syntax;
        Values = values;
    }
}

// One directory object as Web Services sent it: its distinguished name and
// its attributes keyed by LDAP display name, case-insensitively, as LDAP has
// it. Synthetic values the protocol adds (the object reference, the RDN, the
// parent) are kept apart from the stored attributes.
public sealed class DirectoryEntry
{
    public string DistinguishedName { get; }
    public string? ObjectReference { get; }
    public string? Parent { get; }
    public string? RelativeDistinguishedName { get; }
    public string ElementClass { get; }
    public IReadOnlyDictionary<string, DirectoryAttribute> Attributes { get; }

    // An object read with this one whose attributes some of its properties
    // come from, such as the NTDS Site Settings object of a site, or null.
    public DirectoryEntry? Companion { get; private init; }

    private DirectoryEntry(string dn, string? reference, string? parent, string? rdn, string elementClass,
                           Dictionary<string, DirectoryAttribute> attributes)
    {
        DistinguishedName = dn;
        ObjectReference = reference;
        Parent = parent;
        RelativeDistinguishedName = rdn;
        ElementClass = elementClass;
        Attributes = attributes;
    }

    public DirectoryAttribute? this[string name] =>
        Attributes.TryGetValue(name, out var attribute) ? attribute : null;

    // The values of an attribute, or an empty list when the object holds none.
    public IReadOnlyList<object> ValuesOf(string name) =>
        Attributes.TryGetValue(name, out var attribute) ? attribute.Values : Array.Empty<object>();

    public string? FirstString(string name) => ValuesOf(name).FirstOrDefault() as string;

    // This entry with the companion object given.
    public DirectoryEntry WithCompanion(DirectoryEntry? companion) =>
        new(DistinguishedName, ObjectReference, Parent, RelativeDistinguishedName, ElementClass,
            new Dictionary<string, DirectoryAttribute>(Attributes, StringComparer.OrdinalIgnoreCase))
        {
            Companion = companion,
        };

    // Reads one object element: an item of a Pull answer, or the body of a Get
    // answer, whose children are attributes in the addata namespace and the
    // synthetic ones in the ad namespace.
    public static DirectoryEntry FromElement(XElement element, string? knownName = null)
    {
        var attributes = new Dictionary<string, DirectoryAttribute>(StringComparer.OrdinalIgnoreCase);
        string? dn = null, reference = null, parent = null, rdn = null;
        foreach (var child in element.Elements())
        {
            var values = child.Elements(Adws.Ad + "value").Select(ReadValue).ToList();
            if (child.Name.Namespace == Adws.Ad)
            {
                string? first = values.FirstOrDefault() as string;
                switch (child.Name.LocalName)
                {
                    case "distinguishedName": dn = first; break;
                    case "objectReferenceProperty": reference = first; break;
                    case "container-hierarchy-parent": parent = first; break;
                    case "relativeDistinguishedName": rdn = first; break;
                }
                continue;
            }
            string syntax = child.Attribute("LdapSyntax")?.Value ?? "";
            attributes[child.Name.LocalName] = new DirectoryAttribute(child.Name.LocalName, syntax, values);
        }
        if (dn == null && attributes.TryGetValue("distinguishedName", out var stored))
        {
            dn = stored.Values.FirstOrDefault() as string;
        }
        return new DirectoryEntry(dn ?? knownName ?? "", reference, parent, rdn, element.Name.LocalName, attributes);
    }

    private static object ReadValue(XElement value)
    {
        string? type = value.Attribute(Adws.Xsi + "type")?.Value;
        string text = value.Value;
        if (type != null && type.EndsWith("base64Binary", StringComparison.Ordinal))
        {
            return Convert.FromBase64String(text.Trim());
        }
        return text;
    }
}
