using System;
using System.Collections.Generic;
using System.Linq;

namespace SambaAD.Data;

// One property a cmdlet's objects carry: its name as the Windows module shows
// it, the LDAP attributes it is read from, whether it is in the default set,
// and how its value is computed from the entry.
public sealed class PropertyDefinition
{
    public string Name { get; }
    public string[] Attributes { get; }
    public bool IsDefault { get; }
    public Func<DirectoryEntry, object?> Read { get; }

    public PropertyDefinition(string name, string[] attributes, bool isDefault, Func<DirectoryEntry, object?> read)
    {
        Name = name;
        Attributes = attributes;
        IsDefault = isDefault;
        Read = read;
    }
}

// The shape of one object type: its type name, the LDAP class it reads, the
// filter that selects it, the identity forms it accepts, and its properties.
public sealed class ADType
{
    public string Name { get; }
    public string[] TypeNames { get; }
    public string ObjectClass { get; }
    public string ClassFilter { get; }
    public bool AcceptsAccountName { get; }
    public bool AcceptsSid { get; }
    public string NameAttribute { get; }
    public IReadOnlyList<PropertyDefinition> Properties { get; }
    private readonly Dictionary<string, PropertyDefinition> byName;

    public ADType(string name, string[] typeNames, string objectClass, string classFilter, bool acceptsAccountName,
                  bool acceptsSid, string nameAttribute, IEnumerable<PropertyDefinition> properties)
    {
        Name = name;
        TypeNames = typeNames;
        ObjectClass = objectClass;
        ClassFilter = classFilter;
        AcceptsAccountName = acceptsAccountName;
        AcceptsSid = acceptsSid;
        NameAttribute = nameAttribute;
        Properties = properties.ToList();
        byName = new Dictionary<string, PropertyDefinition>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in Properties)
        {
            byName.TryAdd(property.Name, property);
        }
    }

    public PropertyDefinition? Property(string name) =>
        byName.TryGetValue(name, out var property) ? property : null;

    public IEnumerable<PropertyDefinition> Defaults => Properties.Where(p => p.IsDefault);
}

// The object types of the module and their properties, the default and the
// extended ones, after the property tables Microsoft publishes for its
// ActiveDirectory module (about_ActiveDirectory_ObjectModel).
public static class ADTypes
{
    private const string Ns = "SambaAD.Management.";
    private const string MsNs = "Microsoft.ActiveDirectory.Management.";

    public static readonly ADType Object = Build("ADObject", new[] { "ADObject" }, "", "(objectClass=*)", false, false, "name",
        ObjectProperties(defaults: true));

    public static readonly ADType OrganizationalUnit = Build("ADOrganizationalUnit", new[] { "ADOrganizationalUnit", "ADObject" },
        "organizationalUnit", "(objectClass=organizationalUnit)", false, false, "name",
        ObjectProperties(defaults: true).Concat(new[]
        {
            Text("City", "l", true), Text("Country", "c", true), Text("ManagedBy", "managedBy", true),
            Text("PostalCode", "postalCode", true), Text("State", "st", true), Text("StreetAddress", "street", true),
            Multi("LinkedGroupPolicyObjects", "gPLink", true, e => GpLinks(e.FirstString("gPLink"))),
            Text("Description", "description"), Text("DisplayName", "displayName"),
        }));

    public static readonly ADType Group = Build("ADGroup", new[] { "ADGroup", "ADPrincipal", "ADObject" },
        "group", "(objectClass=group)", true, true, "name",
        PrincipalProperties().Concat(new[]
        {
            Def("GroupCategory", new[] { "groupType" }, true, e => GroupCategory(e)),
            Def("GroupScope", new[] { "groupType" }, true, e => GroupScope(e)),
            Text("Description", "description"), Text("DisplayName", "displayName"), Text("ManagedBy", "managedBy"),
            Multi("Members", "member", false, e => Strings(e, "member")),
            Multi("MemberOf", "memberOf", false, e => Strings(e, "memberOf")),
            Text("HomePage", "wWWHomePage"),
        }));

    public static readonly ADType Computer = Build("ADComputer", new[] { "ADComputer", "ADAccount", "ADPrincipal", "ADObject" },
        "computer", "(objectClass=computer)", true, true, "name",
        AccountProperties().Concat(new[]
        {
            Text("DNSHostName", "dNSHostName", true),
            Text("UserPrincipalName", "userPrincipalName", true),
            Text("OperatingSystem", "operatingSystem"), Text("OperatingSystemVersion", "operatingSystemVersion"),
            Text("OperatingSystemServicePack", "operatingSystemServicePack"), Text("Location", "location"),
            Text("ManagedBy", "managedBy"), Multi("ServicePrincipalNames", "servicePrincipalName", false, e => Strings(e, "servicePrincipalName")),
            Multi("IPv4Address", "dNSHostName", false, e => null),
        }));

    public static readonly ADType User = Build("ADUser", new[] { "ADUser", "ADAccount", "ADPrincipal", "ADObject" },
        "user", "(&(objectClass=user)(!(objectClass=computer)))", true, true, "name",
        AccountProperties().Concat(new[]
        {
            Text("GivenName", "givenName", true), Text("Surname", "sn", true),
            Text("UserPrincipalName", "userPrincipalName", true),
            Text("City", "l"), Text("Company", "company"), Text("Country", "c"), Text("Department", "department"),
            Text("Division", "division"), Text("EmailAddress", "mail"), Text("EmployeeID", "employeeID"),
            Text("EmployeeNumber", "employeeNumber"), Text("Fax", "facsimileTelephoneNumber"),
            Text("HomeDirectory", "homeDirectory"), Text("HomeDrive", "homeDrive"), Text("HomePage", "wWWHomePage"),
            Text("HomePhone", "homePhone"), Text("Initials", "initials"), Text("Manager", "manager"),
            Text("MobilePhone", "mobile"), Text("Office", "physicalDeliveryOfficeName"),
            Text("OfficePhone", "telephoneNumber"), Text("Organization", "o"), Text("OtherName", "middleName"),
            Text("POBox", "postOfficeBox"), Text("PostalCode", "postalCode"), Text("ProfilePath", "profilePath"),
            Text("ScriptPath", "scriptPath"), Text("State", "st"), Text("StreetAddress", "streetAddress"),
            Text("Title", "title"), Text("LogonWorkstations", "userWorkstations"),
        }));

    public static IEnumerable<ADType> All => new[] { Object, OrganizationalUnit, Group, Computer, User };

    private static ADType Build(string name, string[] chain, string objectClass, string filter, bool accountName,
                                bool sid, string nameAttribute, IEnumerable<PropertyDefinition> properties)
    {
        var typeNames = chain.Select(t => Ns + t).Concat(chain.Select(t => MsNs + t)).ToArray();
        return new ADType(name, typeNames, objectClass, filter, accountName, sid, nameAttribute, properties);
    }

    private static IEnumerable<PropertyDefinition> ObjectProperties(bool defaults)
    {
        yield return Def("DistinguishedName", new[] { "distinguishedName" }, defaults, e => e.DistinguishedName);
        yield return Def("Name", new[] { "name" }, defaults, e => e.FirstString("name") ?? RdnValue(e.DistinguishedName));
        yield return Def("ObjectClass", new[] { "objectClass" }, defaults, e => e.ValuesOf("objectClass").LastOrDefault() as string);
        yield return Def("ObjectGUID", new[] { "objectGUID" }, defaults, e => Decoded(e, "objectGUID"));
        yield return Text("CN", "cn");
        yield return Def("CanonicalName", new[] { "canonicalName" }, false, e => e.FirstString("canonicalName"));
        yield return Def("Created", new[] { "whenCreated" }, false, e => Decoded(e, "whenCreated"));
        yield return Def("Modified", new[] { "whenChanged" }, false, e => Decoded(e, "whenChanged"));
        yield return Def("Deleted", new[] { "isDeleted" }, false, e => Decoded(e, "isDeleted"));
        yield return Def("ProtectedFromAccidentalDeletion", new[] { "nTSecurityDescriptor" }, false, e => null);
    }

    private static IEnumerable<PropertyDefinition> PrincipalProperties()
    {
        foreach (var property in ObjectProperties(defaults: true))
        {
            yield return property;
        }
        yield return Text("SamAccountName", "sAMAccountName", true);
        yield return Def("SID", new[] { "objectSid" }, true, e => Decoded(e, "objectSid"));
        yield return Multi("SIDHistory", "sIDHistory", false, e => e.ValuesOf("sIDHistory").Select(v => v is byte[] b ? ValueCodec.Sid(b) : v).ToList());
    }

    private static IEnumerable<PropertyDefinition> AccountProperties()
    {
        foreach (var property in PrincipalProperties())
        {
            yield return property;
        }
        yield return Def("Enabled", new[] { "userAccountControl" }, true, e => Uac(e) is int u ? (u & 0x2) == 0 : null);
        yield return Def("AccountExpirationDate", new[] { "accountExpires" }, false, e => ValueCodec.FileTime(e.FirstString("accountExpires")));
        yield return Def("AccountLockoutTime", new[] { "lockoutTime" }, false, e => ValueCodec.FileTime(e.FirstString("lockoutTime")));
        yield return Def("BadLogonCount", new[] { "badPwdCount" }, false, e => Decoded(e, "badPwdCount"));
        yield return Def("CannotChangePassword", new[] { "nTSecurityDescriptor" }, false, e => null);
        yield return Text("Description", "description");
        yield return Text("DisplayName", "displayName");
        yield return Def("LastBadPasswordAttempt", new[] { "badPasswordTime" }, false, e => ValueCodec.FileTime(e.FirstString("badPasswordTime")));
        yield return Def("LastLogonDate", new[] { "lastLogonTimestamp" }, false, e => ValueCodec.FileTime(e.FirstString("lastLogonTimestamp")));
        yield return Def("LockedOut", new[] { "msDS-User-Account-Control-Computed" }, false, e => Computed(e) is int c ? (c & 0x10) != 0 : null);
        yield return Multi("MemberOf", "memberOf", false, e => Strings(e, "memberOf"));
        yield return Def("PasswordExpired", new[] { "msDS-User-Account-Control-Computed" }, false, e => Computed(e) is int c ? (c & 0x800000) != 0 : null);
        yield return Def("PasswordLastSet", new[] { "pwdLastSet" }, false, e => ValueCodec.FileTime(e.FirstString("pwdLastSet")));
        yield return Def("PasswordNeverExpires", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x10000) != 0 : null);
        yield return Def("PasswordNotRequired", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x20) != 0 : null);
        yield return Def("SmartcardLogonRequired", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x40000) != 0 : null);
        yield return Def("TrustedForDelegation", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x80000) != 0 : null);
        yield return Def("AccountNotDelegated", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x100000) != 0 : null);
        yield return Def("DoesNotRequirePreAuth", new[] { "userAccountControl" }, false, e => Uac(e) is int u ? (u & 0x400000) != 0 : null);
        yield return Def("PrimaryGroup", new[] { "primaryGroupID", "objectSid" }, false, e => null);
        yield return Multi("ServicePrincipalNames", "servicePrincipalName", false, e => Strings(e, "servicePrincipalName"));
        yield return Text("HomePage", "wWWHomePage");
    }

    private static PropertyDefinition Def(string name, string[] attributes, bool isDefault, Func<DirectoryEntry, object?> read) =>
        new(name, attributes, isDefault, read);

    private static PropertyDefinition Text(string name, string attribute, bool isDefault = false) =>
        new(name, new[] { attribute }, isDefault, e => e.FirstString(attribute));

    private static PropertyDefinition Multi(string name, string attribute, bool isDefault, Func<DirectoryEntry, object?> read) =>
        new(name, new[] { attribute }, isDefault, read);

    private static object? Decoded(DirectoryEntry entry, string attribute)
    {
        var found = entry[attribute];
        if (found == null || found.Values.Count == 0)
        {
            return null;
        }
        return ValueCodec.Decode(found.Name, found.Syntax, found.Values[0]);
    }

    private static List<string> Strings(DirectoryEntry entry, string attribute) =>
        entry.ValuesOf(attribute).OfType<string>().ToList();

    private static int? Uac(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("userAccountControl"), out int value) ? value : null;

    private static int? Computed(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("msDS-User-Account-Control-Computed"), out int value) ? value : null;

    private static int? GroupType(DirectoryEntry entry) =>
        int.TryParse(entry.FirstString("groupType"), out int value) ? value : null;

    private static object? GroupCategory(DirectoryEntry entry) =>
        GroupType(entry) is int t ? ((t & unchecked((int)0x80000000)) != 0 ? ADGroupCategory.Security : ADGroupCategory.Distribution) : null;

    private static object? GroupScope(DirectoryEntry entry)
    {
        if (GroupType(entry) is not int t) return null;
        if ((t & 0x2) != 0) return ADGroupScope.Global;
        if ((t & 0x4) != 0) return ADGroupScope.DomainLocal;
        if ((t & 0x8) != 0) return ADGroupScope.Universal;
        return null;
    }

    private static List<string> GpLinks(string? gpLink)
    {
        var links = new List<string>();
        if (string.IsNullOrEmpty(gpLink)) return links;
        foreach (var part in gpLink.Split('[', StringSplitOptions.RemoveEmptyEntries))
        {
            string inner = part.TrimEnd(']');
            int semicolon = inner.LastIndexOf(';');
            string path = semicolon >= 0 ? inner.Substring(0, semicolon) : inner;
            if (path.StartsWith("LDAP://", StringComparison.OrdinalIgnoreCase)) path = path.Substring(7);
            links.Add(path);
        }
        return links;
    }

    // The value of the first RDN of a distinguished name, unescaped enough for
    // a display name.
    public static string RdnValue(string dn)
    {
        int equals = dn.IndexOf('=');
        if (equals < 0) return dn;
        int end = equals + 1;
        while (end < dn.Length && dn[end] != ',')
        {
            end += dn[end] == '\\' ? 2 : 1;
        }
        return dn.Substring(equals + 1, Math.Min(end, dn.Length) - equals - 1).Replace("\\", "");
    }
}

// The values of GroupCategory, as on Windows.
public enum ADGroupCategory
{
    Distribution = 0,
    Security = 1,
}

// The values of GroupScope, as on Windows.
public enum ADGroupScope
{
    DomainLocal = 0,
    Global = 1,
    Universal = 2,
}
