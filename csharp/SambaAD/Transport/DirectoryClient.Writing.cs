using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace SambaAD.Transport;

// One value written to the directory: text, sent as xsd:string, or bytes,
// sent as xsd:base64Binary, the two value types of MS-ADDM 2.3.4 a server
// reads.
public sealed class DirectoryValue
{
    public string? Text { get; }
    public byte[]? Bytes { get; }

    private DirectoryValue(string? text, byte[]? bytes)
    {
        Text = text;
        Bytes = bytes;
    }

    public static DirectoryValue Of(string text) => new(text, null);

    public static DirectoryValue Of(byte[] bytes) => new(null, bytes);

    public override string ToString() => Text ?? Convert.ToBase64String(Bytes ?? Array.Empty<byte>());

    internal XElement ToElement() => Bytes != null
        ? new XElement(Adws.Ad + "value", new XAttribute(Adws.Xsi + "type", "xsd:base64Binary"), Convert.ToBase64String(Bytes))
        : new XElement(Adws.Ad + "value", new XAttribute(Adws.Xsi + "type", "xsd:string"), Text);
}

// How a change acts on an attribute, as an IMDA Change Operation names it.
public enum ChangeOperation
{
    Add,
    Delete,
    Replace,
}

// One change of one attribute in a Put. Replace or Delete with no value
// clears the attribute.
public sealed record AttributeChange(string Attribute, ChangeOperation Operation, IReadOnlyList<DirectoryValue> Values);

// The writes of WS-Transfer and the custom actions: create, modify, rename or
// move, delete, restore, password set and change, and optional features.
public sealed partial class DirectoryClient
{
    // The identity management header MS-WSTIM 3.1.4.1 asks of a Create and a Put.
    private static XElement ImdaHeader() =>
        new(Adws.Da + "IdentityManagementOperation",
            new XAttribute(XName.Get("mustUnderstand", "http://www.w3.org/2003/05/soap-envelope"), "true"));

    private static XElement RequestRoot(string name) =>
        new(Adws.Da + name,
            new XAttribute("Dialect", Adws.XPathLevel1Dialect),
            new XAttribute(XNamespace.Xmlns + "da", Adws.Da.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "ad", Adws.Ad.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "addata", Adws.AdData.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "xsi", Adws.Xsi.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "xsd", Adws.Xsd.NamespaceName));

    // The AttributeType text: the literal addata: or ad: prefix, which the
    // server matches as text rather than as a namespace.
    private static XElement AttributeType(string attribute) =>
        new(Adws.Da + "AttributeType", attribute.StartsWith("ad:", StringComparison.Ordinal) ? attribute : "addata:" + attribute);

    private static XElement AttributeValue(IEnumerable<DirectoryValue> values) =>
        new(Adws.Da + "AttributeValue", values.Select(v => v.ToElement()));

    // Creates an object under a parent with its relative name, given with its
    // type and already escaped ("CN=Smith\, John"), and its attributes. The
    // server answers with the new object's GUID; its name is the RDN under the
    // parent.
    public string Create(string relativeName, string parent, IEnumerable<KeyValuePair<string, IReadOnlyList<DirectoryValue>>> attributes)
    {
        var request = RequestRoot("AddRequest");
        foreach (var pair in attributes)
        {
            if (pair.Value.Count == 0)
            {
                continue;
            }
            request.Add(new XElement(Adws.Da + "AttributeTypeAndValue", AttributeType(pair.Key), AttributeValue(pair.Value)));
        }
        request.Add(new XElement(Adws.Da + "AttributeTypeAndValue", AttributeType("ad:container-hierarchy-parent"),
                                 AttributeValue(new[] { DirectoryValue.Of(parent) })));
        request.Add(new XElement(Adws.Da + "AttributeTypeAndValue", AttributeType("ad:relativeDistinguishedName"),
                                 AttributeValue(new[] { DirectoryValue.Of(relativeName) })));
        session.Call(Adws.ResourceFactoryEndpoint, Adws.Create, request, parent, new[] { ImdaHeader() });
        return relativeName + "," + parent;
    }

    // Applies changes to an object in as few Puts as the server allows: one
    // Put carries one change per attribute, since a second change of the same
    // attribute in a Put would replace the first. Changes keep their order.
    public void Modify(string distinguishedName, IReadOnlyList<AttributeChange> changes)
    {
        var batch = new List<AttributeChange>();
        var named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var change in changes)
        {
            if (change.Operation == ChangeOperation.Add && change.Values.Count == 0)
            {
                continue;
            }
            if (!named.Add(change.Attribute))
            {
                Put(distinguishedName, batch);
                batch = new List<AttributeChange>();
                named = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { change.Attribute };
            }
            batch.Add(change);
        }
        Put(distinguishedName, batch);
    }

    private void Put(string distinguishedName, IReadOnlyList<AttributeChange> changes)
    {
        if (changes.Count == 0)
        {
            return;
        }
        var request = RequestRoot("ModifyRequest");
        foreach (var change in changes)
        {
            var element = new XElement(Adws.Da + "Change",
                new XAttribute("Operation", change.Operation.ToString().ToLowerInvariant()),
                AttributeType(change.Attribute));
            if (change.Values.Count > 0)
            {
                element.Add(AttributeValue(change.Values));
            }
            request.Add(element);
        }
        session.Call(Adws.ResourceEndpoint, Adws.Put, request, distinguishedName, new[] { ImdaHeader() });
    }

    // Renames an object, moves it, or both, in a Put of its own: the new
    // relative name with its type, escaped, and the new parent. Both are
    // always sent, since the server rebuilds a missing relative name from its
    // unescaped value. Returns the new distinguished name.
    public string Rename(string distinguishedName, string? relativeName, string? parent)
    {
        string rdn = relativeName ?? FirstRdn(distinguishedName);
        string under = parent ?? ParentOf(distinguishedName);
        var request = RequestRoot("ModifyRequest");
        request.Add(new XElement(Adws.Da + "Change", new XAttribute("Operation", "replace"),
            AttributeType("ad:relativeDistinguishedName"), AttributeValue(new[] { DirectoryValue.Of(rdn) })));
        request.Add(new XElement(Adws.Da + "Change", new XAttribute("Operation", "replace"),
            AttributeType("ad:container-hierarchy-parent"), AttributeValue(new[] { DirectoryValue.Of(under) })));
        session.Call(Adws.ResourceEndpoint, Adws.Put, request, distinguishedName, new[] { ImdaHeader() });
        return rdn + "," + under;
    }

    // Deletes an object, and with tree everything under it, through the tree
    // delete control in the body as MS-WSPELD 4.2 places it, after the other
    // controls given, such as show-deleted to delete a deleted object.
    public void Delete(string distinguishedName, bool tree, IReadOnlyCollection<string>? controls = null)
    {
        session.Call(Adws.ResourceEndpoint, Adws.Delete, DeleteRequest(tree, controls), distinguishedName);
    }

    // The body of a Delete: the controls given and the tree delete control
    // with tree, or nothing.
    public static XElement? DeleteRequest(bool tree, IReadOnlyCollection<string>? controls)
    {
        var all = new List<string>(controls ?? Array.Empty<string>());
        if (tree)
        {
            all.Add(Adws.TreeDeleteControl);
        }
        return Controls(all);
    }

    // Restores a deleted object, in a Put of its own on the deleted object:
    // isDeleted removed, and the relative name, with its type and escaped,
    // and the parent it is restored under, with the show-deleted control
    // without which the directory does not find it. The server turns this
    // into the one modify of an undelete, MS-ADTS 3.1.1.5.3.7.2. Returns the
    // distinguished name of the restored object.
    public string Restore(string deletedDn, string relativeName, string parent)
    {
        session.Call(Adws.ResourceEndpoint, Adws.Put, RestoreRequest(relativeName, parent), deletedDn, new[] { ImdaHeader() });
        return relativeName + "," + parent;
    }

    // The ModifyRequest of a restore.
    public static XElement RestoreRequest(string relativeName, string parent)
    {
        var request = RequestRoot("ModifyRequest");
        request.Add(new XElement(Adws.Da + "Change", new XAttribute("Operation", "delete"), AttributeType("isDeleted")));
        request.Add(new XElement(Adws.Da + "Change", new XAttribute("Operation", "replace"),
            AttributeType("ad:relativeDistinguishedName"), AttributeValue(new[] { DirectoryValue.Of(relativeName) })));
        request.Add(new XElement(Adws.Da + "Change", new XAttribute("Operation", "replace"),
            AttributeType("ad:container-hierarchy-parent"), AttributeValue(new[] { DirectoryValue.Of(parent) })));
        request.Add(Controls(new[] { Adws.ShowDeletedControl }));
        return request;
    }

    // Enables an optional feature on a scope, or disables it, through the
    // ChangeOptionalFeature custom action of MS-ADCAP 3.4.4.1. The scope is
    // the partitions container for the forest, or a domain's naming context.
    public void ChangeOptionalFeature(string scopeDn, bool enable, Guid featureId)
    {
        session.Call(Adws.TopologyManagementEndpoint, Adws.ChangeOptionalFeature,
                     ChangeOptionalFeatureRequest(scopeDn, enable, featureId), null, new[] { ServerHeader() });
    }

    // The ChangeOptionalFeatureRequest of MS-ADCAP 3.4.4.1.1: its three
    // elements in the order of the schema, the GUID without braces.
    public static XElement ChangeOptionalFeatureRequest(string scopeDn, bool enable, Guid featureId) =>
        new(Adws.Ca + "ChangeOptionalFeatureRequest",
            new XElement(Adws.Ca + "DistinguishedName", scopeDn),
            new XElement(Adws.Ca + "Enable", enable ? "true" : "false"),
            new XElement(Adws.Ca + "FeatureId", featureId.ToString("D")));

    // Sets an account's password as an administrator does (MS-ADCAP 3.3.4.5).
    public void SetPassword(string accountDn, string partitionDn, string password)
    {
        var request = new XElement(Adws.Ca + "SetPasswordRequest",
            new XElement(Adws.Ca + "AccountDN", accountDn),
            new XElement(Adws.Ca + "NewPassword", password),
            new XElement(Adws.Ca + "PartitionDN", partitionDn));
        session.Call(Adws.AccountManagementEndpoint, Adws.SetPassword, request, null, new[] { ServerHeader() });
    }

    // Changes an account's password with its current one (MS-ADCAP 3.3.4.1).
    public void ChangePassword(string accountDn, string partitionDn, string oldPassword, string newPassword)
    {
        var request = new XElement(Adws.Ca + "ChangePasswordRequest",
            new XElement(Adws.Ca + "AccountDN", accountDn),
            new XElement(Adws.Ca + "NewPassword", newPassword),
            new XElement(Adws.Ca + "OldPassword", oldPassword),
            new XElement(Adws.Ca + "PartitionDN", partitionDn));
        session.Call(Adws.AccountManagementEndpoint, Adws.ChangePassword, request, null, new[] { ServerHeader() });
    }

    // The ca:Server header of the custom actions, MS-ADCAP 2.2.3.5.
    private XElement ServerHeader() => new(Adws.Ca + "Server", session.Instance);

    // The first RDN of a distinguished name, as written.
    public static string FirstRdn(string dn)
    {
        for (int i = 0; i < dn.Length; i++)
        {
            if (dn[i] == '\\')
            {
                i++;
            }
            else if (dn[i] == ',')
            {
                return dn.Substring(0, i);
            }
        }
        return dn;
    }

    // The distinguished name of an object's parent.
    public static string ParentOf(string dn)
    {
        string first = FirstRdn(dn);
        return first.Length >= dn.Length ? "" : dn.Substring(first.Length + 1).TrimStart();
    }
}
