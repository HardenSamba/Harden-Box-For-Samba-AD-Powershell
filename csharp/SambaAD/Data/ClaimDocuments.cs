using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SambaAD.Management;

namespace SambaAD.Data;

// The XML documents that claim types, resource properties and claims
// transformation policies keep in a string attribute: the suggested values of
// msDS-ClaimPossibleValues, and the rules of msDS-TransformationRules.
public static class ClaimDocuments
{
    private static readonly XNamespace PossibleValues = "http://schemas.microsoft.com/2010/08/ActiveDirectory/PossibleValues";
    private const string XmlSchema = "http://www.w3.org/2001/XMLSchema";
    private const string XmlSchemaInstance = "http://www.w3.org/2001/XMLSchema-instance";

    // The suggested values of a msDS-ClaimPossibleValues document, each item
    // of its list with its value, display name and description; an empty
    // list for none, and for text that is not such a document.
    public static List<ADSuggestedValueEntry> SuggestedValues(string? document)
    {
        var values = new List<ADSuggestedValueEntry>();
        if (string.IsNullOrWhiteSpace(document))
        {
            return values;
        }
        XElement root;
        try
        {
            root = XElement.Parse(document);
        }
        catch (XmlException)
        {
            return values;
        }
        var list = root.Elements().FirstOrDefault(e => e.Name.LocalName.EndsWith("List", StringComparison.Ordinal));
        foreach (var item in list?.Elements().Where(e => e.Name.LocalName == "Item") ?? Enumerable.Empty<XElement>())
        {
            values.Add(new ADSuggestedValueEntry
            {
                Value = Child(item, "Value"),
                DisplayName = Child(item, "ValueDisplayName"),
                Description = Child(item, "ValueDescription"),
            });
        }
        return values;
    }

    private static string? Child(XElement item, string name) =>
        item.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value;

    // The msDS-ClaimPossibleValues document of suggested values, as
    // samba-tool's PossibleClaimValuesField writes it: a StringList of
    // items, each with a new ValueGUID; null for no value, which clears the
    // attribute.
    public static string? SuggestedValuesDocument(IReadOnlyCollection<ADSuggestedValueEntry> entries)
    {
        if (entries.Count == 0)
        {
            return null;
        }
        var list = new XElement(PossibleValues + "StringList");
        foreach (var entry in entries)
        {
            if (entry.Value == null)
            {
                throw new ArgumentException("A suggested value has no Value.");
            }
            list.Add(new XElement(PossibleValues + "Item",
                new XElement(PossibleValues + "ValueGUID", Guid.NewGuid().ToString()),
                new XElement(PossibleValues + "ValueDisplayName", entry.DisplayName ?? ""),
                new XElement(PossibleValues + "ValueDescription", entry.Description ?? ""),
                new XElement(PossibleValues + "Value", Convert.ToString(entry.Value, System.Globalization.CultureInfo.InvariantCulture))));
        }
        var root = new XElement(PossibleValues + "PossibleClaimValues",
            new XAttribute(XNamespace.Xmlns + "xsd", XmlSchema),
            new XAttribute(XNamespace.Xmlns + "xsi", XmlSchemaInstance),
            list);
        var settings = new XmlWriterSettings { OmitXmlDeclaration = false, Encoding = Encoding.Unicode, Indent = false };
        using var text = new Utf16Writer();
        using (var writer = XmlWriter.Create(text, settings))
        {
            new XDocument(root).Save(writer);
        }
        return text.ToString();
    }

    // A StringWriter whose declaration names UTF-16, the encoding samba-tool
    // and Windows declare for this document.
    private sealed class Utf16Writer : StringWriter
    {
        public override Encoding Encoding => Encoding.Unicode;
    }

    // The rules of a msDS-TransformationRules document: the text of its
    // Rules element; the value itself when it is not such a document.
    public static string? TransformationRules(string? document)
    {
        if (document == null)
        {
            return null;
        }
        try
        {
            var root = XElement.Parse(document);
            var rules = root.Name.LocalName == "Rules" ? root : root.Descendants().FirstOrDefault(e => e.Name.LocalName == "Rules");
            return rules?.Value.Trim() ?? document;
        }
        catch (XmlException)
        {
            return document;
        }
    }

    // The msDS-TransformationRules document of a set of rules, the form a
    // claims transformation policy holds: the rules in the CDATA section of a
    // Rules element of version 1 in a ClaimsTransformationPolicy element.
    public static string TransformationDocument(string rules)
    {
        if (rules.Contains("]]>", StringComparison.Ordinal))
        {
            throw new ArgumentException("The rules cannot contain ']]>', which would end the CDATA section that holds them.");
        }
        return "<ClaimsTransformationPolicy><Rules version=\"1\"><![CDATA[" + rules + "]]></Rules></ClaimsTransformationPolicy>";
    }

    // The rules of the four forms New-ADClaimTransformPolicy and
    // Set-ADClaimTransformPolicy build ([MS-CTA] 2.2): every claim issued,
    // none, every claim but those of the claim types given, or only those.
    public static string AllowAllRules() => "C1:[] => Issue(claim = C1);";

    public static string DenyAllRules() => "";

    public static string AllowAllExceptRules(IReadOnlyList<string> claimTypeIds) =>
        "C1:[" + string.Join(", ", claimTypeIds.Select(id => $"Type != {RuleString(id)}")) + "] => Issue(claim = C1);";

    public static string DenyAllExceptRules(IReadOnlyList<string> claimTypeIds) =>
        string.Join(" ", claimTypeIds.Select(id => $"C1:[Type == {RuleString(id)}] => Issue(claim = C1);"));

    // A claim type ID as a string of the rules language, between double
    // quotes, which a string of that language cannot hold ([MS-CTA] 2.1).
    private static string RuleString(string id) =>
        id.Contains('"')
            ? throw new ArgumentException($"The claim type ID '{id}' holds a double quote, which a string of a transformation rule cannot hold.")
            : "\"" + id + "\"";
}
