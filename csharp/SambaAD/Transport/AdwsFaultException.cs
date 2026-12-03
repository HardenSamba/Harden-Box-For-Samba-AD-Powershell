using System;
using System.Linq;
using System.Xml.Linq;

namespace SambaAD.Transport;

// A SOAP fault answered by Web Services: the fault code and subcode, the
// reason text, and, when the server sends them, the directory error details
// of MS-WSDS 3.1.4 (the LDAP result code and the server's message).
public sealed class AdwsFaultException : Exception
{
    public string Code { get; }
    public string Subcode { get; }
    public string Action { get; }
    public int? LdapResultCode { get; }
    public string? ShortError { get; }
    public string? ExtendedError { get; }
    public string Detail { get; }

    private AdwsFaultException(string message, string code, string subcode, string action,
                               int? ldapCode, string? shortError, string? extendedError, string detail)
        : base(message)
    {
        Code = code;
        Subcode = subcode;
        Action = action;
        LdapResultCode = ldapCode;
        ShortError = shortError;
        ExtendedError = extendedError;
        Detail = detail;
    }

    // Reads a fault body; anything absent stays empty rather than guessed.
    public static AdwsFaultException FromFault(XElement fault, string action)
    {
        XNamespace soap = "http://www.w3.org/2003/05/soap-envelope";
        string reason = fault.Descendants(soap + "Text").Select(e => e.Value.Trim()).FirstOrDefault() ?? "";
        string code = fault.Element(soap + "Code")?.Element(soap + "Value")?.Value.Trim() ?? "";
        string subcode = fault.Descendants(soap + "Subcode").Select(e => e.Element(soap + "Value")?.Value.Trim() ?? "").FirstOrDefault() ?? "";
        XElement? detail = fault.Element(soap + "Detail");
        int? ldapCode = null;
        string? shortError = null;
        string? extendedError = null;
        if (detail != null)
        {
            string? errorCode = detail.Descendants().FirstOrDefault(e => e.Name.LocalName == "ErrorCode")?.Value;
            if (int.TryParse(errorCode, out int parsed))
            {
                ldapCode = parsed;
            }
            shortError = detail.Descendants().FirstOrDefault(e => e.Name.LocalName == "ShortError")?.Value.Trim();
            extendedError = detail.Descendants().FirstOrDefault(e => e.Name.LocalName == "ExtendedError")?.Value.Trim();
            if (string.IsNullOrEmpty(reason))
            {
                reason = detail.Descendants().FirstOrDefault(e => e.Name.LocalName == "Message")?.Value.Trim() ?? "";
            }
        }
        string message = !string.IsNullOrEmpty(extendedError) ? extendedError!
            : !string.IsNullOrEmpty(reason) ? reason : "The server answered with a fault.";
        return new AdwsFaultException(message, LocalPart(code), LocalPart(subcode), action, ldapCode,
                                      shortError, extendedError, detail?.ToString() ?? "");
    }

    private static string LocalPart(string qualified)
    {
        int colon = qualified.IndexOf(':');
        return colon >= 0 ? qualified.Substring(colon + 1) : qualified;
    }
}
