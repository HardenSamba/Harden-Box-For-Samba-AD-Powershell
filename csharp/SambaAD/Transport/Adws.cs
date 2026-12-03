using System;
using System.Xml.Linq;

namespace SambaAD.Transport;

// The XML namespaces and action URIs of Active Directory Web Services, as the
// published specifications MS-ADDM, MS-WSDS, MS-WSTIM and MS-ADCAP name them.
public static class Adws
{
    public static readonly XNamespace Ad = "http://schemas.microsoft.com/2008/1/ActiveDirectory";
    public static readonly XNamespace AdData = "http://schemas.microsoft.com/2008/1/ActiveDirectory/Data";
    public static readonly XNamespace Adlq = "http://schemas.microsoft.com/2008/1/ActiveDirectory/Dialect/LdapQuery";
    public static readonly XNamespace Wsen = "http://schemas.xmlsoap.org/ws/2004/09/enumeration";
    public static readonly XNamespace Wxf = "http://schemas.xmlsoap.org/ws/2004/09/transfer";
    public static readonly XNamespace Da = "http://schemas.microsoft.com/2006/11/IdentityManagement/DirectoryAccess";
    public static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";
    public static readonly XNamespace Xsd = "http://www.w3.org/2001/XMLSchema";

    public const string LdapQueryDialect = "http://schemas.microsoft.com/2008/1/ActiveDirectory/Dialect/LdapQuery";
    public const string XPathLevel1Dialect = "http://schemas.microsoft.com/2008/1/ActiveDirectory/Dialect/XPath-Level-1";
    public const string Get = "http://schemas.xmlsoap.org/ws/2004/09/transfer/Get";
    public const string Put = "http://schemas.xmlsoap.org/ws/2004/09/transfer/Put";
    public const string Delete = "http://schemas.xmlsoap.org/ws/2004/09/transfer/Delete";
    public const string Create = "http://schemas.xmlsoap.org/ws/2004/09/transfer/Create";
    public const string Enumerate = "http://schemas.xmlsoap.org/ws/2004/09/enumeration/Enumerate";
    public const string Pull = "http://schemas.xmlsoap.org/ws/2004/09/enumeration/Pull";
    public const string Release = "http://schemas.xmlsoap.org/ws/2004/09/enumeration/Release";

    // The object reference ADWS reads as the RootDSE, MS-WSDS 2.1.
    public const string RootDseReference = "11111111-1111-1111-1111-111111111111";

    // The endpoint names under /ActiveDirectoryWebServices/Windows/.
    public const string ResourceEndpoint = "Resource";
    public const string ResourceFactoryEndpoint = "ResourceFactory";
    public const string EnumerationEndpoint = "Enumeration";
    public const string AccountManagementEndpoint = "AccountManagement";
    public const string TopologyManagementEndpoint = "TopologyManagement";

    public const int Port = 9389;
}
