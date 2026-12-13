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

    // The account management custom actions of MS-ADCAP 3.3.
    public static readonly XNamespace Ca = "http://schemas.microsoft.com/2008/1/ActiveDirectory/CustomActions";
    public const string SetPassword = "http://schemas.microsoft.com/2008/1/ActiveDirectory/CustomActions/AccountManagement/SetPassword";
    public const string ChangePassword = "http://schemas.microsoft.com/2008/1/ActiveDirectory/CustomActions/AccountManagement/ChangePassword";

    // The topology management custom action of MS-ADCAP 3.4.4.1 that enables
    // or disables an optional feature.
    public const string ChangeOptionalFeature = "http://schemas.microsoft.com/2008/1/ActiveDirectory/CustomActions/TopologyManagement/ChangeOptionalFeature";

    // The LDAP control that deletes an object with everything under it.
    public const string TreeDeleteControl = "1.2.840.113556.1.4.805";

    // The LDAP controls of MS-ADTS 3.1.1.3.4.1 that show deleted objects and
    // deactivated links, the two -IncludeDeletedObjects sends.
    public const string ShowDeletedControl = "1.2.840.113556.1.4.417";
    public const string ShowDeactivatedLinkControl = "1.2.840.113556.1.4.2065";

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
