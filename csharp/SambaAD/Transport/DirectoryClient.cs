using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using SambaAD.Data;

namespace SambaAD.Transport;

// The directory questions the cmdlets ask, over one Web Services session:
// read the RootDSE, read one object whole, and search with paging.
public sealed partial class DirectoryClient
{
    private readonly AdwsSession session;
    private Dictionary<string, string>? rootDse;

    public DirectoryClient(AdwsSession session) => this.session = session;

    public AdwsSession Session => session;

    // The RootDSE, read once per client.
    public DirectoryEntry RootDse()
    {
        var body = session.Call(Adws.ResourceEndpoint, Adws.Get, null, Adws.RootDseReference);
        return DirectoryEntry.FromElement(ObjectElement(body));
    }

    // One RootDSE value, such as defaultNamingContext or schemaNamingContext.
    public string NamingContext(string name)
    {
        if (rootDse == null)
        {
            var entry = RootDse();
            rootDse = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var attribute in entry.Attributes.Values)
            {
                if (attribute.Values.FirstOrDefault() is string text)
                {
                    rootDse[attribute.Name] = text;
                }
            }
        }
        if (rootDse.TryGetValue(name, out string? value))
        {
            return value;
        }
        throw new InvalidOperationException($"The RootDSE of '{session.Host}' publishes no {name}.");
    }

    // Reads one object by distinguished name with every attribute it holds,
    // with the LDAP controls given, such as show-deleted, as the body of the
    // Get (MS-WSPELD).
    public DirectoryEntry GetWhole(string distinguishedName, IReadOnlyCollection<string>? controls = null)
    {
        var body = session.Call(Adws.ResourceEndpoint, Adws.Get, Controls(controls), distinguishedName);
        return DirectoryEntry.FromElement(ObjectElement(body), distinguishedName);
    }

    // Searches with an LDAP filter and pages through the answer, yielding each
    // object as it arrives; sizeLimit 0 means no limit. Attributes are LDAP
    // display names; the distinguished name is always asked for. LDAP controls
    // travel on every Pull, where MS-WSPELD places the controls of an
    // enumeration, not on the Enumerate.
    public IEnumerable<DirectoryEntry> Search(string searchBase, SearchScope scope, string ldapFilter,
                                              IReadOnlyCollection<string> attributes, int pageSize, int sizeLimit,
                                              IReadOnlyCollection<string>? controls = null)
    {
        var enumerate = new XElement(Adws.Wsen + "Enumerate",
            new XAttribute(XNamespace.Xmlns + "wsen", Adws.Wsen.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "adlq", Adws.Adlq.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "ad", Adws.Ad.NamespaceName),
            new XAttribute(XNamespace.Xmlns + "addata", Adws.AdData.NamespaceName),
            new XElement(Adws.Wsen + "Filter", new XAttribute("Dialect", Adws.LdapQueryDialect),
                new XElement(Adws.Adlq + "LdapQuery",
                    new XElement(Adws.Adlq + "Filter", ldapFilter),
                    new XElement(Adws.Adlq + "BaseObject", searchBase),
                    new XElement(Adws.Adlq + "Scope", scope.ToString()))),
            Selection(attributes));
        var started = session.Call(Adws.EnumerationEndpoint, Adws.Enumerate, enumerate);
        string? context = started.Element(Adws.Wsen + "EnumerationContext")?.Value;
        int returned = 0;
        int page = pageSize <= 0 ? 256 : pageSize;
        while (context != null)
        {
            int ask = sizeLimit > 0 ? Math.Min(page, sizeLimit - returned) : page;
            var pull = PullRequest(context, ask, controls);
            var answer = session.Call(Adws.EnumerationEndpoint, Adws.Pull, pull);
            var items = answer.Element(Adws.Wsen + "Items");
            foreach (var item in items?.Elements() ?? Enumerable.Empty<XElement>())
            {
                yield return DirectoryEntry.FromElement(item);
                returned++;
                if (sizeLimit > 0 && returned >= sizeLimit)
                {
                    Release(answer.Element(Adws.Wsen + "EnumerationContext")?.Value ?? context);
                    yield break;
                }
            }
            if (answer.Element(Adws.Wsen + "EndOfSequence") != null)
            {
                yield break;
            }
            context = answer.Element(Adws.Wsen + "EnumerationContext")?.Value ?? context;
        }
    }

    // The body of a Pull: the context, the number of objects asked for, and
    // the LDAP controls of the search after them.
    public static XElement PullRequest(string context, int maxElements, IReadOnlyCollection<string>? controls)
    {
        var pull = new XElement(Adws.Wsen + "Pull",
            new XAttribute(XNamespace.Xmlns + "wsen", Adws.Wsen.NamespaceName),
            new XElement(Adws.Wsen + "EnumerationContext", context),
            new XElement(Adws.Wsen + "MaxElements", maxElements));
        pull.Add(Controls(controls));
        return pull;
    }

    // The ad:controls element of MS-WSPELD that carries LDAP controls; null
    // when there are none. Each is critical, so a server that cannot apply one
    // refuses the request rather than answering without it, except Show
    // Deactivated Links: a stock Samba controller, without the HardenSamba
    // "harden:recycle bin" option, refuses that control when it is critical,
    // and only shows nothing more without it.
    public static XElement? Controls(IReadOnlyCollection<string>? controls)
    {
        if (controls == null || controls.Count == 0)
        {
            return null;
        }
        return new XElement(Adws.Ad + "controls",
            new XAttribute(XNamespace.Xmlns + "ad", Adws.Ad.NamespaceName),
            controls.Select(oid => new XElement(Adws.Ad + "control",
                new XAttribute("type", oid),
                new XAttribute("criticality", oid == Adws.ShowDeactivatedLinkControl ? "false" : "true"))));
    }

    private void Release(string context)
    {
        try
        {
            var release = new XElement(Adws.Wsen + "Release",
                new XElement(Adws.Wsen + "EnumerationContext", context));
            session.Call(Adws.EnumerationEndpoint, Adws.Release, release);
        }
        catch (AdwsFaultException)
        {
        }
    }

    // The SelectionProperty list: stored attributes in the addata namespace,
    // the distinguished name in the ad namespace, as MS-WSDS 3.1.4.1 spells them.
    private static IEnumerable<XElement> Selection(IReadOnlyCollection<string> attributes)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "distinguishedName" };
        yield return new XElement(Adws.Ad + "Selection",
            new XAttribute("Dialect", Adws.XPathLevel1Dialect),
            new XElement(Adws.Ad + "SelectionProperty", "ad:distinguishedName"),
            attributes.Where(name => seen.Add(name))
                      .Select(name => new XElement(Adws.Ad + "SelectionProperty", "addata:" + name)));
    }

    // The object element of a Get answer: the body itself when its children
    // are attributes, else the first child that holds them.
    private static XElement ObjectElement(XElement body)
    {
        if (IsObject(body))
        {
            return body;
        }
        return body.Elements().FirstOrDefault(IsObject) ?? body;
    }

    private static bool IsObject(XElement element) =>
        element.Elements().Any(child => child.Element(Adws.Ad + "value") != null);
}

// The scope of a search, as -SearchScope names it.
public enum SearchScope
{
    Base = 0,
    OneLevel = 1,
    Subtree = 2,
}
