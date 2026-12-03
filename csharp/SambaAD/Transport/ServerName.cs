using System;
using System.Text.RegularExpressions;

namespace SambaAD.Transport;

// A -Server value: the host that runs Web Services, and the directory instance
// asked for, which a port selects as on Windows: none or 389 for the domain,
// 3268 for the global catalog, another port for an AD LDS instance.
public sealed class ServerName
{
    private static readonly Regex HostPattern = new(
        @"^(?=.{1,253}$)[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\.?$|^\d{1,3}(?:\.\d{1,3}){3}$",
        RegexOptions.CultureInvariant);

    public string Host { get; }
    public int LdapPort { get; }
    public int AdwsPort { get; }
    public string Given { get; }

    public string Instance => "ldap:" + LdapPort;

    private ServerName(string host, int ldapPort, int adwsPort, string given)
    {
        Host = host.TrimEnd('.');
        LdapPort = ldapPort;
        AdwsPort = adwsPort;
        Given = given;
    }

    // Parses a -Server value; a value that is not a host name, or host:port,
    // throws ArgumentException naming it.
    public static ServerName Parse(string value)
    {
        string text = value.Trim();
        string host = text;
        int port = 389;
        int colon = text.LastIndexOf(':');
        if (colon > 0 && int.TryParse(text.AsSpan(colon + 1), out int parsed))
        {
            if (parsed < 1 || parsed > 65535)
            {
                throw new ArgumentException($"The server '{value}' names port {parsed}, which does not exist.");
            }
            host = text.Substring(0, colon);
            port = parsed;
        }
        if (!HostPattern.IsMatch(host))
        {
            throw new ArgumentException($"The server '{value}' is not a host name or host:port.");
        }
        int adws = Adws.Port;
        string? overridePort = Environment.GetEnvironmentVariable("SAMBAAD_ADWS_PORT");
        if (int.TryParse(overridePort, out int fromEnvironment) && fromEnvironment > 0 && fromEnvironment < 65536)
        {
            adws = fromEnvironment;
        }
        return new ServerName(host, port, adws, text);
    }

    public override string ToString() => Given;
}
