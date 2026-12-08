using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management.Automation;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// How the cmdlets write: the changes a New-, Set- or account cmdlet makes,
// built from its named parameters, from -Instance and from the -Add,
// -Remove, -Replace and -Clear tables, the userAccountControl bits and the
// security descriptor edits read and written back whole, and the values
// encoded as the attribute's syntax wants them.
public abstract partial class ADCmdlet
{
    // The attribute behind each text parameter of the New- and Set- cmdlets.
    private static readonly Dictionary<string, string> TextAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["City"] = "l", ["Company"] = "company", ["Country"] = "c", ["Department"] = "department",
        ["Description"] = "description", ["DisplayName"] = "displayName", ["Division"] = "division",
        ["EmailAddress"] = "mail", ["EmployeeID"] = "employeeID", ["EmployeeNumber"] = "employeeNumber",
        ["Fax"] = "facsimileTelephoneNumber", ["GivenName"] = "givenName", ["HomeDirectory"] = "homeDirectory",
        ["HomeDrive"] = "homeDrive", ["HomePage"] = "wWWHomePage", ["HomePhone"] = "homePhone",
        ["Initials"] = "initials", ["LogonWorkstations"] = "userWorkstations", ["MobilePhone"] = "mobile",
        ["Office"] = "physicalDeliveryOfficeName", ["OfficePhone"] = "telephoneNumber", ["Organization"] = "o",
        ["OtherName"] = "middleName", ["POBox"] = "postOfficeBox", ["PostalCode"] = "postalCode",
        ["ProfilePath"] = "profilePath", ["ScriptPath"] = "scriptPath", ["State"] = "st",
        ["StreetAddress"] = "streetAddress", ["Surname"] = "sn", ["Title"] = "title",
        ["UserPrincipalName"] = "userPrincipalName", ["DNSHostName"] = "dNSHostName", ["Location"] = "location",
        ["OperatingSystem"] = "operatingSystem", ["OperatingSystemHotfix"] = "operatingSystemHotfix",
        ["OperatingSystemServicePack"] = "operatingSystemServicePack",
        ["OperatingSystemVersion"] = "operatingSystemVersion",
    };

    // The userAccountControl bit behind each Boolean account setting, and
    // whether $true clears it rather than sets it (Enabled).
    private static readonly Dictionary<string, (int Bit, bool Inverted)> AccountBits = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Enabled"] = (0x2, true),
        ["HomedirRequired"] = (0x8, false),
        ["PasswordNotRequired"] = (0x20, false),
        ["AllowReversiblePasswordEncryption"] = (0x80, false),
        ["PasswordNeverExpires"] = (0x10000, false),
        ["MNSLogonAccount"] = (0x20000, false),
        ["SmartcardLogonRequired"] = (0x40000, false),
        ["TrustedForDelegation"] = (0x80000, false),
        ["AccountNotDelegated"] = (0x100000, false),
        ["UseDESKeyOnly"] = (0x200000, false),
        ["DoesNotRequirePreAuth"] = (0x400000, false),
        ["TrustedToAuthForDelegation"] = (0x1000000, false),
    };

    // The parameters that name the object, the transport or the output rather
    // than a property to write.
    private static readonly HashSet<string> NotProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Identity", "Instance", "Server", "Credential", "AuthType", "PassThru", "Partition", "Add", "Remove",
        "Replace", "Clear", "Path", "Name", "Type", "AccountPassword", "OtherAttributes", "WhatIf", "Confirm",
        "RestrictToSingleComputer", "RestrictToOutboundAuthenticationOnly", "CreateDelegatedServiceAccount",
        "InterSiteTransportProtocol",
        "Verbose", "Debug", "ErrorAction", "WarningAction", "InformationAction", "ProgressAction", "ErrorVariable",
        "WarningVariable", "InformationVariable", "OutVariable", "OutBuffer", "PipelineVariable",
    };

    // The properties an object read holds that name it or that the directory
    // computes, which -Instance does not copy and Set- -Instance cannot change.
    private static readonly HashSet<string> ReadOnlyProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "DistinguishedName", "ObjectGUID", "ObjectClass", "Name", "CN", "SID", "objectSid", "PropertyNames",
        "AddedProperties", "RemovedProperties", "ModifiedProperties", "PropertyCount", "Created", "Modified",
        "whenCreated", "whenChanged", "createTimeStamp", "modifyTimeStamp", "uSNCreated", "uSNChanged",
        "instanceType", "objectCategory", "CanonicalName", "Deleted", "isDeleted", "MemberOf", "memberOf",
        "LastLogonDate", "lastLogon", "lastLogonTimestamp", "logonCount", "BadLogonCount", "badPwdCount",
        "LastBadPasswordAttempt", "badPasswordTime", "LockedOut", "PasswordExpired", "PasswordLastSet",
        "AccountLockoutTime", "SIDHistory", "PrimaryGroup", "primaryGroupID", "HostComputers", "dSCorePropagationData",
        "nTSecurityDescriptor", "sAMAccountType", "msDS-User-Account-Control-Computed", "objectGUID",
        "distinguishedName", "name", "cn", "objectClass", "IPv4Address", "IPv6Address", "LinkedGroupPolicyObjects",
        "Members", "member", "isCriticalSystemObject", "systemFlags", "showInAdvancedViewOnly", "tokenGroups",
        "AutoGenerated", "ReplicateToDirectoryServer", "InterSiteTransportProtocol",
    };

    private static readonly ConcurrentDictionary<string, string> AttributeSyntaxes = new(StringComparer.OrdinalIgnoreCase);

    // How a password policy setting is stored.
    protected enum PolicyValue
    {
        // A Boolean: an attribute of its own on a password settings object,
        // a bit of pwdProperties on the domain.
        Flag,
        // A period, as a negative count of 100 nanoseconds.
        Period,
        // A period where zero means never, stored as the smallest 64-bit
        // value ("setting MaxPwdAge to 0 will convert it to never").
        MaxAge,
        // A number.
        Count,
    }

    // The password and lockout settings, by the parameter and property name
    // the Windows module gives them: the attribute of a password settings
    // object, the attribute of the domain, and the pwdProperties bit of a
    // flag (DOMAIN_PASSWORD_COMPLEX, DOMAIN_PASSWORD_STORE_CLEARTEXT).
    protected static readonly Dictionary<string, (string Pso, string Domain, PolicyValue Kind, int Bit)> PolicySettings =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["ComplexityEnabled"] = ("msDS-PasswordComplexityEnabled", "pwdProperties", PolicyValue.Flag, 0x1),
            ["ReversibleEncryptionEnabled"] = ("msDS-PasswordReversibleEncryptionEnabled", "pwdProperties", PolicyValue.Flag, 0x10),
            ["LockoutDuration"] = ("msDS-LockoutDuration", "lockoutDuration", PolicyValue.Period, 0),
            ["LockoutObservationWindow"] = ("msDS-LockoutObservationWindow", "lockOutObservationWindow", PolicyValue.Period, 0),
            ["LockoutThreshold"] = ("msDS-LockoutThreshold", "lockoutThreshold", PolicyValue.Count, 0),
            ["MaxPasswordAge"] = ("msDS-MaximumPasswordAge", "maxPwdAge", PolicyValue.MaxAge, 0),
            ["MinPasswordAge"] = ("msDS-MinimumPasswordAge", "minPwdAge", PolicyValue.Period, 0),
            ["MinPasswordLength"] = ("msDS-MinimumPasswordLength", "minPwdLength", PolicyValue.Count, 0),
            ["PasswordHistoryCount"] = ("msDS-PasswordHistoryLength", "pwdHistoryLength", PolicyValue.Count, 0),
        };

    // A password policy value as its attribute stores it; a flag as TRUE or
    // FALSE, as a password settings object holds it.
    protected static string PolicyText(string name, PolicyValue kind, object value) => kind switch
    {
        PolicyValue.Flag => AsBool(name, value) ? "TRUE" : "FALSE",
        PolicyValue.Count => Converted<int>(name, value).ToString(CultureInfo.InvariantCulture),
        PolicyValue.MaxAge when Converted<TimeSpan>(name, value) == TimeSpan.Zero => long.MinValue.ToString(CultureInfo.InvariantCulture),
        _ => (-Converted<TimeSpan>(name, value).Ticks).ToString(CultureInfo.InvariantCulture),
    };

    // What one write does to an object: attribute changes in order, the
    // userAccountControl bits to set and clear, and the edits that need the
    // object's current state, made when the plan is carried out.
    protected sealed class WritePlan
    {
        public List<AttributeChange> Changes { get; } = new();
        public int UacSet { get; set; }
        public int UacClear { get; set; }
        public bool? Protect { get; set; }
        public bool? CannotChangePassword { get; set; }
        public int? EncryptionTypes { get; set; }
        public bool? CompoundIdentity { get; set; }
        public int? GroupScopeBits { get; set; }
        public bool? GroupSecurity { get; set; }
        public bool? ChangePasswordAtLogon { get; set; }

        // The properties the cmdlet resolves itself once the plan is built,
        // such as the source of a claim type, by name.
        public Dictionary<string, object?> Special { get; } = new(StringComparer.OrdinalIgnoreCase);

        // Whether protecting the object leaves its parent as it is, as
        // samba-tool protects the objects of the Services container: only
        // their own DACL is changed.
        public bool LeaveParent { get; set; }

        public bool TouchesAccountControl => UacSet != 0 || UacClear != 0;

        public void Replace(string attribute, IReadOnlyList<DirectoryValue> values) =>
            Changes.Add(new AttributeChange(attribute, ChangeOperation.Replace, values));

        public void SetBit(int bit, bool on)
        {
            if (on)
            {
                UacSet |= bit;
                UacClear &= ~bit;
            }
            else
            {
                UacClear |= bit;
                UacSet &= ~bit;
            }
        }

        public bool IsEmpty => Changes.Count == 0 && !TouchesAccountControl && Protect == null && CannotChangePassword == null &&
                               EncryptionTypes == null && CompoundIdentity == null && GroupScopeBits == null &&
                               GroupSecurity == null && ChangePasswordAtLogon == null && Special.Count == 0;
    }

    protected bool Bound(string name) => MyInvocation.BoundParameters.ContainsKey(name);

    protected static object? Unwrap(object? value) => value is PSObject wrapped ? wrapped.BaseObject : value;

    // An RDN value escaped as RFC 4514 wants it.
    protected static string EscapeRdn(string value)
    {
        var escaped = new StringBuilder();
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            bool special = c is ',' or '+' or '"' or '\\' or '<' or '>' or ';' or '=' ||
                           (i == 0 && (c == ' ' || c == '#')) || (i == value.Length - 1 && c == ' ');
            if (special)
            {
                escaped.Append('\\');
            }
            if (c < 0x20)
            {
                escaped.Append('\\').Append(((int)c).ToString("X2", CultureInfo.InvariantCulture));
                continue;
            }
            escaped.Append(c);
        }
        return escaped.ToString();
    }

    // The distinguished name of the object an identity names: that of an
    // object already read, else the one a search finds.
    protected string DistinguishedNameOf(ADType type, ADEntity identity, string? partition)
    {
        if (identity.ReadAs != null && identity.IdentityDistinguishedName != null)
        {
            return identity.IdentityDistinguishedName;
        }
        if ((type == ADTypes.Object || type == ADTypes.OrganizationalUnit) &&
            identity.IdentityDistinguishedName == null && identity.IdentityGuid == null)
        {
            // The Windows cmdlets take these only as a distinguished name or a
            // GUID: a name could stand for any object of the domain.
            throw new ADIdentityNotFoundException(
                $"Cannot find an object with identity: '{identity.IdentityText}' under: '{partition ?? DefaultBase(type)}'.");
        }
        return ResolveEntry(type, identity, partition, new[] { "objectClass" }).DistinguishedName;
    }

    // The default parent of a type's new objects: a well-known container of
    // the domain (Users, Computers, Managed Service Accounts), from
    // wellKnownObjects or otherWellKnownObjects, or the domain itself.
    protected string WellKnownContainer(string guid)
    {
        string domain = DefaultNamingContext;
        var root = ReadEntry(domain, new[] { "wellKnownObjects", "otherWellKnownObjects" });
        foreach (string value in Strings(root, "wellKnownObjects").Concat(Strings(root, "otherWellKnownObjects")))
        {
            string[] parts = value.Split(':', 4);
            if (parts.Length == 4 && parts[2].Equals(guid, StringComparison.OrdinalIgnoreCase))
            {
                return parts[3];
            }
        }
        return domain;
    }

    protected const string UsersContainerGuid = "A9D1CA15768811D1ADED00C04FD8D5CD";
    protected const string ComputersContainerGuid = "AA312825768811D1ADED00C04FD8D5CD";
    protected const string ManagedServiceAccountsContainerGuid = "1EB93889E40C45DF9F0C64D23BBB6237";

    // The values a PowerShell value stands for: none for $null or an empty
    // collection, each element of a collection, else the value itself.
    protected IReadOnlyList<DirectoryValue> ValuesFor(string attribute, object? value)
    {
        value = Unwrap(value);
        if (value == null)
        {
            return Array.Empty<DirectoryValue>();
        }
        if (value is IEnumerable many && value is not string && value is not byte[])
        {
            return many.Cast<object?>().Select(Unwrap).Where(v => v != null && v is not string { Length: 0 })
                       .Select(v => ValueFor(attribute, v!)).ToList();
        }
        // An empty string is no value: the server cannot write one.
        return value is string { Length: 0 } ? Array.Empty<DirectoryValue>() : new[] { ValueFor(attribute, value) };
    }

    // One value as the attribute stores it: text for strings, numbers and
    // Booleans, bytes for binary values, the distinguished name of an object,
    // and a date as the attribute's syntax writes it.
    protected DirectoryValue ValueFor(string attribute, object value) => value switch
    {
        string text => DirectoryValue.Of(text),
        byte[] bytes => DirectoryValue.Of(bytes),
        bool flag => DirectoryValue.Of(flag ? "TRUE" : "FALSE"),
        Guid guid => DirectoryValue.Of(guid.ToByteArray()),
        SecurityIdentifier sid => DirectoryValue.Of(sid.ToBytes()),
        X509Certificate certificate => DirectoryValue.Of(certificate.GetRawCertData()),
        DateTime time => DirectoryValue.Of(IsLargeInteger(attribute)
            ? FileTime(time).ToString(CultureInfo.InvariantCulture)
            : time.ToUniversalTime().ToString("yyyyMMddHHmmss.0'Z'", CultureInfo.InvariantCulture)),
        TimeSpan span => DirectoryValue.Of((-span.Ticks).ToString(CultureInfo.InvariantCulture)),
        ADEntity entity => DirectoryValue.Of(entity.IdentityDistinguishedName ?? entity.IdentityText),
        Enum flags => DirectoryValue.Of(Convert.ToInt64(flags, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)),
        IFormattable formattable => DirectoryValue.Of(formattable.ToString(null, CultureInfo.InvariantCulture)),
        _ => DirectoryValue.Of(value.ToString() ?? ""),
    };

    // A date as the 100-nanosecond count since 1601 that intervals hold;
    // local time unless it says otherwise, as the Windows module reads it.
    protected static long FileTime(DateTime time) =>
        time.Kind == DateTimeKind.Utc ? time.ToFileTimeUtc() : time.ToFileTime();

    // Whether the schema gives an attribute the Large Integer syntax, which
    // stores dates as file times.
    private bool IsLargeInteger(string attribute)
    {
        string syntax = AttributeSyntaxes.GetOrAdd(ControllerName.Host + "|" + attribute, _ =>
        {
            string schema = NamingContext("schemaNamingContext");
            return Find(schema, Transport.SearchScope.OneLevel, $"(lDAPDisplayName={LdapEscape.Value(attribute)})",
                        new[] { "attributeSyntax" }).FirstOrDefault()?.FirstString("attributeSyntax") ?? "";
        });
        return syntax == "2.5.5.16";
    }

    // The -Remove, -Add, -Replace and -Clear tables, in the order the Windows
    // module applies them.
    protected void ApplyTables(WritePlan plan, Hashtable? remove, Hashtable? add, Hashtable? replace, string[]? clear)
    {
        var names = new[] { remove, add, replace }.Where(t => t != null).SelectMany(t => t!.Keys.Cast<object>())
                                                    .Select(k => k.ToString() ?? "").Concat(clear ?? Array.Empty<string>());
        if (FirstUnknownAttribute(names) is string unknown)
        {
            throw new ArgumentException($"The specified directory service attribute or value does not exist.{Environment.NewLine}Parameter name: {unknown}");
        }
        foreach (var (operation, table) in new[] { (ChangeOperation.Delete, remove), (ChangeOperation.Add, add), (ChangeOperation.Replace, replace) })
        {
            if (table == null)
            {
                continue;
            }
            foreach (DictionaryEntry entry in table)
            {
                string attribute = entry.Key.ToString() ?? "";
                var values = ValuesFor(attribute, entry.Value);
                if (values.Count == 0)
                {
                    throw new ArgumentException($"The value of '{attribute}' is null or empty; -Add, -Remove and -Replace need a value.");
                }
                plan.Changes.Add(new AttributeChange(attribute, operation, values));
            }
        }
        foreach (string attribute in clear ?? Array.Empty<string>())
        {
            plan.Changes.Add(new AttributeChange(attribute, ChangeOperation.Replace, Array.Empty<DirectoryValue>()));
        }
    }

    // The plan for the properties given, by name as the parameters and the
    // properties of the Windows module call them: their attribute, or the
    // account bit, the descriptor edit or the computed value behind them. A
    // property no rule covers stops the cmdlet rather than being dropped.
    protected void ApplyProperties(WritePlan plan, ADType type, IEnumerable<KeyValuePair<string, object?>> properties)
    {
        foreach (var (name, raw) in properties)
        {
            if (NotProperties.Contains(name))
            {
                continue;
            }
            object? value = Unwrap(raw);
            if (type == ADTypes.FineGrainedPasswordPolicy && ApplyPolicyProperty(plan, name, value))
            {
                continue;
            }
            if (IsServicesType(type) && ApplyServicesProperty(plan, type, name, value))
            {
                continue;
            }
            if (TextAttributes.TryGetValue(name, out string? attribute))
            {
                if (name.Equals("StreetAddress", StringComparison.OrdinalIgnoreCase) && type == ADTypes.OrganizationalUnit)
                {
                    attribute = "street";
                }
                plan.Replace(attribute, ValuesFor(attribute, value?.ToString()));
                continue;
            }
            if (AccountBits.TryGetValue(name, out var bit))
            {
                if (value != null)
                {
                    bool on = AsBool(name, value);
                    plan.SetBit(bit.Bit, bit.Inverted ? !on : on);
                }
                continue;
            }
            switch (name.ToLowerInvariant())
            {
                case "samaccountname":
                    string account = value?.ToString() ?? "";
                    if ((type == ADTypes.Computer || type == ADTypes.ServiceAccount) && account.Length > 0 && !account.EndsWith('$'))
                    {
                        account += "$";
                    }
                    plan.Replace("sAMAccountName", ValuesFor("sAMAccountName", account.Length == 0 ? null : account));
                    break;
                case "accountexpirationdate":
                    plan.Replace("accountExpires", new[] { DirectoryValue.Of(value == null || value is string { Length: 0 }
                        ? "0" : FileTime(Converted<DateTime>(name, value)).ToString(CultureInfo.InvariantCulture)) });
                    break;
                case "changepasswordatlogon":
                    plan.ChangePasswordAtLogon = value == null ? null : AsBool(name, value);
                    break;
                case "cannotchangepassword":
                    plan.CannotChangePassword = value == null ? null : AsBool(name, value);
                    break;
                case "protectedfromaccidentaldeletion":
                    plan.Protect = value == null ? null : AsBool(name, value);
                    break;
                case "kerberosencryptiontype":
                    plan.EncryptionTypes = value == null ? 0 : (int)Converted<ADKerberosEncryptionType>(name, value) & 0x1F;
                    break;
                case "compoundidentitysupported":
                    plan.CompoundIdentity = value == null ? null : AsBool(name, value);
                    break;
                case "manager":
                    plan.Replace("manager", DistinguishedNames(ADTypes.User, value));
                    break;
                case "managedby":
                    plan.Replace("managedBy", DistinguishedNames(ADTypes.Principal, value));
                    break;
                case "authenticationpolicy":
                    plan.Replace("msDS-AssignedAuthNPolicy", ConfigurationObjects("msDS-AuthNPolicy", value));
                    break;
                case "authenticationpolicysilo":
                    plan.Replace("msDS-AssignedAuthNPolicySilo", ConfigurationObjects("msDS-AuthNPolicySilo", value));
                    break;
                case "principalsallowedtodelegatetoaccount":
                    var sids = Enumerate(value).Select(p => SidOfPrincipal(p)).ToList();
                    plan.Replace("msDS-AllowedToActOnBehalfOfOtherIdentity", sids.Count == 0
                        ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(SecurityDescriptor.ForDelegation(sids).ToBytes()) });
                    break;
                case "principalsallowedtoretrievemanagedpassword":
                    // The same descriptor form, in msDS-GroupMSAMembership:
                    // the principals given are allowed to read the password.
                    var readers = Enumerate(value).Select(p => SidOfPrincipal(p)).ToList();
                    plan.Replace("msDS-GroupMSAMembership", readers.Count == 0
                        ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(SecurityDescriptor.ForDelegation(readers).ToBytes()) });
                    break;
                case "managedpasswordintervalindays":
                    plan.Replace("msDS-ManagedPasswordInterval", value == null ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(Converted<int>(name, value).ToString(CultureInfo.InvariantCulture)) });
                    break;
                case "serviceprincipalnames":
                    ApplyListParameter(plan, "servicePrincipalName", value);
                    break;
                case "certificates":
                    ApplyListParameter(plan, "userCertificate", value);
                    break;
                case "groupscope":
                    if (value != null)
                    {
                        plan.GroupScopeBits = GroupScopeBits(value);
                    }
                    break;
                case "groupcategory":
                    if (value != null)
                    {
                        plan.GroupSecurity = GroupIsSecurity(value);
                    }
                    break;
                case "replicationschedule" when type.Property(name) != null && !type.Property(name)!.OnCompanion:
                    plan.Replace("schedule", value == null ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(Converted<ActiveDirectorySchedule>(name, value).ToBytes()) });
                    break;
                case "cost" when type == ADTypes.ReplicationSiteLink:
                    plan.Replace("cost", value == null ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(Converted<int>(name, value).ToString(CultureInfo.InvariantCulture)) });
                    break;
                case "replicationfrequencyinminutes" when type == ADTypes.ReplicationSiteLink:
                    plan.Replace("replInterval", value == null ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(Converted<int>(name, value).ToString(CultureInfo.InvariantCulture)) });
                    break;
                case "sitesincluded" when type == ADTypes.ReplicationSiteLink:
                    ApplyLinkList(plan, "siteList", ADTypes.ReplicationSite, value);
                    break;
                case "sitelinksincluded" when type == ADTypes.ReplicationSiteLinkBridge:
                    ApplyLinkList(plan, "siteLinkList", ADTypes.ReplicationSiteLink, value);
                    break;
                case "site" when type == ADTypes.ReplicationSubnet:
                    plan.Replace("siteObject", DistinguishedNames(ADTypes.ReplicationSite, value));
                    break;
                case "replicatefromdirectoryserver" when type == ADTypes.ReplicationConnection:
                    plan.Replace("fromServer", value == null ? Array.Empty<DirectoryValue>()
                        : new[] { DirectoryValue.Of(DirectoryAgentOf(value)) });
                    break;
                default:
                    var property = type.Property(name);
                    if (property != null && (property.Attributes.Length == 0 || property.OnCompanion))
                    {
                        throw new ArgumentException($"The {property.Name} property cannot be written: {property.FilterNote ?? "it is computed"}.");
                    }
                    if (property != null && property.Attributes.Length == 1 && !ReadOnlyProperties.Contains(name) &&
                        !property.Name.Equals(property.Attributes[0], StringComparison.OrdinalIgnoreCase))
                    {
                        // A property whose read is computed cannot be written
                        // back through its attribute without a rule of its own.
                        throw new NotImplementedException($"Writing the {property.Name} property is not implemented in SambaAD yet.");
                    }
                    if (ReadOnlyProperties.Contains(name))
                    {
                        throw new ArgumentException($"The {name} property cannot be written: the directory sets it, or another cmdlet changes it.");
                    }
                    plan.Replace(property?.Attributes[0] ?? name, ValuesFor(name, value));
                    break;
            }
        }
    }

    // A property of a password settings object: a password or lockout
    // setting, the precedence, or the principals it applies to. False for a
    // name that is none of them.
    private bool ApplyPolicyProperty(WritePlan plan, string name, object? value)
    {
        if (PolicySettings.TryGetValue(name, out var setting))
        {
            plan.Replace(setting.Pso, value == null ? Array.Empty<DirectoryValue>()
                : new[] { DirectoryValue.Of(PolicyText(name, setting.Kind, value)) });
            return true;
        }
        if (name.Equals("Precedence", StringComparison.OrdinalIgnoreCase))
        {
            plan.Replace("msDS-PasswordSettingsPrecedence", value == null ? Array.Empty<DirectoryValue>()
                : new[] { DirectoryValue.Of(PolicyText(name, PolicyValue.Count, value)) });
            return true;
        }
        if (name.Equals("AppliesTo", StringComparison.OrdinalIgnoreCase))
        {
            plan.Replace("msDS-PSOAppliesTo", DistinguishedNames(ADTypes.Principal, value));
            return true;
        }
        return false;
    }

    // A list parameter: the values of New-, or the Add, Remove and Replace
    // table of Set-, $null clearing the attribute.
    protected void ApplyListParameter(WritePlan plan, string attribute, object? value)
    {
        if (value is Hashtable table)
        {
            var unknown = table.Keys.Cast<object>().Select(k => k.ToString() ?? "")
                               .Where(k => !new[] { "Add", "Remove", "Replace" }.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();
            if (unknown.Count > 0)
            {
                throw new ArgumentException($"The key '{unknown[0]}' of the value for '{attribute}' is none of Add, Remove and Replace.");
            }
            foreach (var (key, operation) in new[] { ("Remove", ChangeOperation.Delete), ("Add", ChangeOperation.Add), ("Replace", ChangeOperation.Replace) })
            {
                object? found = table.Keys.Cast<object>().FirstOrDefault(k => key.Equals(k.ToString(), StringComparison.OrdinalIgnoreCase));
                if (found != null)
                {
                    var values = ValuesFor(attribute, table[found]);
                    if (values.Count == 0)
                    {
                        throw new ArgumentException($"The {key} value for '{attribute}' is null or empty; pass $null to the parameter to clear it.");
                    }
                    plan.Changes.Add(new AttributeChange(attribute, operation, values));
                }
            }
            return;
        }
        plan.Replace(attribute, ValuesFor(attribute, value));
    }

    // A list of links to objects of a type: the values of New-, or the Add,
    // Remove and Replace table of Set-, each value naming an object of the
    // type that is resolved to its distinguished name.
    protected void ApplyLinkList(WritePlan plan, string attribute, ADType type, object? value)
    {
        if (value is Hashtable table)
        {
            var unknown = table.Keys.Cast<object>().Select(k => k.ToString() ?? "")
                               .Where(k => !new[] { "Add", "Remove", "Replace" }.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();
            if (unknown.Count > 0)
            {
                throw new ArgumentException($"The key '{unknown[0]}' of the value for '{attribute}' is none of Add, Remove and Replace.");
            }
            foreach (var (key, operation) in new[] { ("Remove", ChangeOperation.Delete), ("Add", ChangeOperation.Add), ("Replace", ChangeOperation.Replace) })
            {
                object? found = table.Keys.Cast<object>().FirstOrDefault(k => key.Equals(k.ToString(), StringComparison.OrdinalIgnoreCase));
                if (found != null)
                {
                    var values = DistinguishedNames(type, table[found]);
                    if (values.Count == 0)
                    {
                        throw new ArgumentException($"The {key} value for '{attribute}' is null or empty; pass $null to the parameter to clear it.");
                    }
                    plan.Changes.Add(new AttributeChange(attribute, operation, values));
                }
            }
            return;
        }
        plan.Replace(attribute, DistinguishedNames(type, value));
    }

    // A Boolean given as a Boolean, or as its text through -Instance.
    protected static bool AsBool(string name, object value) => value switch
    {
        bool flag => flag,
        string text when bool.TryParse(text, out bool parsed) => parsed,
        _ => throw new ArgumentException($"The value '{value}' of {name} is not a Boolean."),
    };

    // A value converted to the type a property holds, as PowerShell converts
    // it, or an ArgumentException.
    protected static T Converted<T>(string name, object value)
    {
        try
        {
            return LanguagePrimitives.ConvertTo<T>(value);
        }
        catch (PSInvalidCastException error)
        {
            throw new ArgumentException($"The value '{value}' of {name} cannot be converted to {typeof(T).Name}.", error);
        }
    }

    protected static IEnumerable<object> Enumerate(object? value)
    {
        value = Unwrap(value);
        if (value == null)
        {
            yield break;
        }
        if (value is IEnumerable many && value is not string)
        {
            foreach (object? item in many)
            {
                if (Unwrap(item) is object found)
                {
                    yield return found;
                }
            }
            yield break;
        }
        yield return value;
    }

    // The distinguished names of the objects of a type the values name.
    protected IReadOnlyList<DirectoryValue> DistinguishedNames(ADType type, object? value) =>
        Enumerate(value).Select(v => DirectoryValue.Of(DistinguishedNameOf(type, v as ADEntity ?? new ADEntity(v.ToString() ?? ""), null)))
                        .ToList();

    // The distinguished names of the objects of a class of the configuration
    // partition, such as authentication policies, the values name by
    // distinguished name, GUID or name.
    private IReadOnlyList<DirectoryValue> ConfigurationObjects(string objectClass, object? value)
    {
        var found = new List<DirectoryValue>();
        foreach (object item in Enumerate(value))
        {
            var identity = item as ADEntity ?? new ADEntity(item.ToString() ?? "");
            string filter = identity.IdentityGuid is Guid guid
                ? $"(&(objectClass={objectClass})(objectGUID={LdapEscape.Bytes(guid.ToByteArray())}))"
                : identity.IdentityDistinguishedName != null
                    ? $"(&(objectClass={objectClass})(distinguishedName={LdapEscape.Value(identity.IdentityDistinguishedName)}))"
                    : $"(&(objectClass={objectClass})(name={LdapEscape.Value(identity.IdentityText)}))";
            var matches = Find(ConfigurationNamingContext, Transport.SearchScope.Subtree, filter, new[] { "objectClass" });
            if (matches.Count != 1)
            {
                throw matches.Count == 0
                    ? new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{ConfigurationNamingContext}'.")
                    : new ADMultipleMatchingIdentitiesException($"Multiple objects were found with identity: '{identity.IdentityText}' under: '{ConfigurationNamingContext}'.");
            }
            found.Add(DirectoryValue.Of(matches[0].DistinguishedName));
        }
        return found;
    }

    // The SID of the principal a value names.
    protected SecurityIdentifier SidOfPrincipal(object value)
    {
        var identity = value as ADEntity ?? new ADEntity(value.ToString() ?? "");
        if (identity.IdentitySid != null && identity.IdentityDistinguishedName == null)
        {
            return identity.IdentitySid;
        }
        var entry = ResolveEntry(ADTypes.Principal, identity, null, new[] { "objectSid" });
        return SidOf(entry, "objectSid") ?? throw new ArgumentException($"'{identity.IdentityText}' has no SID.");
    }

    private static int GroupScopeBits(object value) =>
        (value is ADGroupScope scope ? scope : Enum.Parse<ADGroupScope>(value.ToString() ?? "", true)) switch
        {
            ADGroupScope.DomainLocal => 0x4,
            ADGroupScope.Global => 0x2,
            _ => 0x8,
        };

    private static bool GroupIsSecurity(object value) =>
        (value is ADGroupCategory category ? category : Enum.Parse<ADGroupCategory>(value.ToString() ?? "", true)) == ADGroupCategory.Security;

    // The properties of -Instance to write: for New-, every property that
    // holds a value except those that name the object or that the directory
    // sets; for Set-, those changed since the object was read.
    protected List<KeyValuePair<string, object?>> InstanceProperties(ADEntity instance, bool changedOnly)
    {
        var shown = PSObject.AsPSObject(instance);
        var read = instance.Values.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);
        var found = new List<KeyValuePair<string, object?>>();
        foreach (var property in shown.Properties.Where(p => p.MemberType == PSMemberTypes.NoteProperty))
        {
            if (property.Name is "PropertyNames" or "AddedProperties" or "RemovedProperties" or "ModifiedProperties" or "PropertyCount")
            {
                continue;
            }
            object? value = Unwrap(property.Value);
            if (changedOnly)
            {
                if (read.TryGetValue(property.Name, out object? before) && SameValue(before, value))
                {
                    continue;
                }
                if (ReadOnlyProperties.Contains(property.Name))
                {
                    throw new ArgumentException($"The {property.Name} property cannot be changed through -Instance.");
                }
            }
            else if (value == null || ReadOnlyProperties.Contains(property.Name) || IsEmptyList(value))
            {
                continue;
            }
            found.Add(new KeyValuePair<string, object?>(property.Name, value));
        }
        return found;
    }

    private static bool IsEmptyList(object value) => value is ICollection collection && collection.Count == 0;

    private static bool SameValue(object? left, object? right)
    {
        left = Unwrap(left);
        right = Unwrap(right);
        if (left == null || right == null)
        {
            return left == null && (right == null || IsEmptyList(right)) || right == null && left != null && IsEmptyList(left);
        }
        if (left is ActiveDirectorySchedule before && right is ActiveDirectorySchedule after)
        {
            return before.ToBytes().AsSpan().SequenceEqual(after.ToBytes());
        }
        if (left is IEnumerable a && left is not string && right is IEnumerable b && right is not string)
        {
            var x = a.Cast<object?>().Select(v => Convert.ToString(Unwrap(v), CultureInfo.InvariantCulture)).ToList();
            var y = b.Cast<object?>().Select(v => Convert.ToString(Unwrap(v), CultureInfo.InvariantCulture)).ToList();
            return x.SequenceEqual(y);
        }
        return Equals(left, right) || Convert.ToString(left, CultureInfo.InvariantCulture) == Convert.ToString(right, CultureInfo.InvariantCulture);
    }

    // The attributes a plan needs read from the object before it is written.
    private static List<string> StateAttributes(WritePlan plan)
    {
        var names = new List<string>();
        if (plan.TouchesAccountControl || plan.ChangePasswordAtLogon != null)
        {
            names.Add("userAccountControl");
        }
        if ((plan.UacSet & 0x10000) != 0)
        {
            names.Add("pwdLastSet");
        }
        if (plan.EncryptionTypes != null || plan.CompoundIdentity != null)
        {
            names.Add("msDS-SupportedEncryptionTypes");
        }
        if (plan.GroupScopeBits != null || plan.GroupSecurity != null)
        {
            names.Add("groupType");
        }
        if (plan.Protect != null || plan.CannotChangePassword != null)
        {
            names.Add("nTSecurityDescriptor");
        }
        return names;
    }

    // The changes of a plan for an object in its current state: the computed
    // values (account bits, encryption types, group type, descriptor) joined
    // to the plain changes.
    protected List<AttributeChange> Resolved(WritePlan plan, DirectoryEntry? state, int accountControlBase = 0)
    {
        var changes = new List<AttributeChange>(plan.Changes);
        int? uac = int.TryParse(state?.FirstString("userAccountControl"), out int current) ? current : null;
        if ((plan.UacSet & 0x10000) != 0 && uac is int before && (before & 0x10000) == 0 &&
            state?.FirstString("pwdLastSet") == "0" && plan.ChangePasswordAtLogon != false)
        {
            throw new ArgumentException("PasswordNeverExpires cannot be $true for an account whose ChangePasswordAtLogon property is $true.");
        }
        if (plan.TouchesAccountControl)
        {
            int value = ((uac ?? accountControlBase) | plan.UacSet) & ~plan.UacClear & ~0x800010;
            changes.Add(new AttributeChange("userAccountControl", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(value.ToString(CultureInfo.InvariantCulture)) }));
            uac = value;
        }
        if (plan.ChangePasswordAtLogon == true && uac is int flags && (flags & 0x10000) != 0)
        {
            throw new ArgumentException("ChangePasswordAtLogon cannot be $true for an account whose PasswordNeverExpires property is $true.");
        }
        if (plan.ChangePasswordAtLogon is bool atLogon)
        {
            changes.Add(new AttributeChange("pwdLastSet", ChangeOperation.Replace, new[] { DirectoryValue.Of(atLogon ? "0" : "-1") }));
        }
        if (plan.EncryptionTypes != null || plan.CompoundIdentity != null)
        {
            int types = int.TryParse(state?.FirstString("msDS-SupportedEncryptionTypes"), out int had) ? had : 0;
            if (plan.EncryptionTypes is int kerberos)
            {
                types = (types & ~0x1F) | kerberos;
            }
            if (plan.CompoundIdentity is bool compound)
            {
                types = compound ? types | 0x20000 : types & ~0x20000;
            }
            changes.Add(new AttributeChange("msDS-SupportedEncryptionTypes", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(types.ToString(CultureInfo.InvariantCulture)) }));
        }
        if (plan.GroupScopeBits != null || plan.GroupSecurity != null)
        {
            int groupType = int.TryParse(state?.FirstString("groupType"), out int was) ? was : unchecked((int)0x80000002);
            if (plan.GroupScopeBits is int scope)
            {
                groupType = (groupType & ~0xE) | scope;
            }
            if (plan.GroupSecurity is bool security)
            {
                groupType = security ? groupType | unchecked((int)0x80000000) : groupType & 0x7FFFFFFF;
            }
            changes.Add(new AttributeChange("groupType", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(groupType.ToString(CultureInfo.InvariantCulture)) }));
        }
        if (plan.Protect != null || plan.CannotChangePassword != null)
        {
            if (state?.ValuesOf("nTSecurityDescriptor").FirstOrDefault() is not byte[] bytes)
            {
                throw new ADException($"The security descriptor of '{state?.DistinguishedName}' could not be read; " +
                                      "ProtectedFromAccidentalDeletion and CannotChangePassword were not changed.");
            }
            var descriptor = SecurityDescriptor.Parse(bytes);
            if (plan.Protect is bool protect)
            {
                descriptor.SetDeletionProtection(protect);
            }
            if (plan.CannotChangePassword is bool cannot)
            {
                descriptor.SetPasswordChangeDenied(cannot);
            }
            changes.Add(new AttributeChange("nTSecurityDescriptor", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(descriptor.ToBytes()) }));
        }
        return changes;
    }

    // Carries out a plan on an existing object: reads what it needs, writes
    // the changes, then protects the parent when the object was protected.
    protected void Apply(string dn, WritePlan plan)
    {
        var needed = StateAttributes(plan);
        var state = needed.Count > 0 ? ReadEntry(dn, needed) : null;
        if (needed.Count > 0 && state == null)
        {
            throw new ADIdentityNotFoundException("Directory object not found");
        }
        var changes = Folded(dn, Resolved(plan, state));
        if (changes.Count > 0)
        {
            Directory(c => { c.Modify(dn, changes); return 0; });
        }
        if (plan.Protect == true && !plan.LeaveParent)
        {
            ProtectParent(dn);
        }
    }

    // The changes of a write whose attributes are changed more than once,
    // checked against the values the object holds: removing a value it does
    // not hold, or adding one it holds, is refused before anything is
    // written, with the error the directory gives, so that the requests the
    // server needs for them (it lets a second change of an attribute in one
    // request replace the first) do not stop halfway. Adds and removes stay
    // as they are, touching only the values named, so a change another client
    // makes meanwhile is kept; an attribute also replaced or cleared in the
    // call becomes one replace of its resulting values.
    private List<AttributeChange> Folded(string dn, List<AttributeChange> changes)
    {
        var repeated = changes.GroupBy(c => c.Attribute, StringComparer.OrdinalIgnoreCase)
                              .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repeated.Count == 0)
        {
            return changes;
        }
        var current = ReadEntry(dn, repeated) ?? throw new ADIdentityNotFoundException("Directory object not found");
        var folded = new List<AttributeChange>();
        foreach (var change in changes)
        {
            if (!repeated.Contains(change.Attribute, StringComparer.OrdinalIgnoreCase))
            {
                folded.Add(change);
                continue;
            }
            var steps = changes.Where(c => c.Attribute.Equals(change.Attribute, StringComparison.OrdinalIgnoreCase)).ToList();
            bool replaced = steps.Any(c => c.Operation == ChangeOperation.Replace || c.Values.Count == 0);
            if (!replaced)
            {
                if (ReferenceEquals(steps[0], change))
                {
                    Checked(current, steps);
                }
                folded.Add(change);
                continue;
            }
            if (folded.Any(c => c.Attribute.Equals(change.Attribute, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            var values = current.ValuesOf(change.Attribute).Select(v => v is byte[] bytes ? DirectoryValue.Of(bytes)
                                                                                         : DirectoryValue.Of(v.ToString() ?? "")).ToList();
            foreach (var step in steps)
            {
                switch (step.Operation)
                {
                    case ChangeOperation.Replace:
                        values = step.Values.ToList();
                        break;
                    case ChangeOperation.Delete when step.Values.Count == 0:
                        values.Clear();
                        break;
                    case ChangeOperation.Delete:
                        foreach (var value in step.Values)
                        {
                            int at = values.FindIndex(v => SameDirectoryValue(v, value));
                            if (at < 0 && IsDistinguishedName(value))
                            {
                                continue;
                            }
                            if (at < 0)
                            {
                                throw new ADException("The specified directory service attribute or value does not exist.", 8202, step.Attribute)
                                { IsServerError = true };
                            }
                            values.RemoveAt(at);
                        }
                        break;
                    default:
                        foreach (var value in step.Values)
                        {
                            if (values.Any(v => SameDirectoryValue(v, value)))
                            {
                                throw new ADException("The specified directory service attribute or value already exists.", 8205, step.Attribute)
                                { IsServerError = true };
                            }
                            values.Add(value);
                        }
                        break;
                }
            }
            folded.Add(new AttributeChange(change.Attribute, ChangeOperation.Replace, values));
        }
        return folded;
    }

    // Adds and removes of one attribute checked in order against the values it
    // holds. A distinguished name the object may store spelled otherwise is
    // left to the server.
    private static void Checked(DirectoryEntry current, List<AttributeChange> steps)
    {
        var values = current.ValuesOf(steps[0].Attribute).Select(v => v is byte[] bytes ? DirectoryValue.Of(bytes)
                                                                                      : DirectoryValue.Of(v.ToString() ?? "")).ToList();
        foreach (var step in steps)
        {
            foreach (var value in step.Values)
            {
                int at = values.FindIndex(v => SameDirectoryValue(v, value));
                if (step.Operation == ChangeOperation.Delete)
                {
                    if (at >= 0)
                    {
                        values.RemoveAt(at);
                    }
                    else if (!IsDistinguishedName(value))
                    {
                        throw new ADException("The specified directory service attribute or value does not exist.", 8202, step.Attribute)
                        { IsServerError = true };
                    }
                }
                else if (at >= 0)
                {
                    throw new ADException("The specified directory service attribute or value already exists.", 8205, step.Attribute)
                    { IsServerError = true };
                }
                else
                {
                    values.Add(value);
                }
            }
        }
    }

    private static bool IsDistinguishedName(DirectoryValue value) =>
        value.Text != null && System.Text.RegularExpressions.Regex.IsMatch(value.Text, @"^\s*[A-Za-z][A-Za-z0-9-]*\s*=");

    // Two values the same: bytes by content, text without regard to case and,
    // for distinguished names, to the spaces around separators.
    private static bool SameDirectoryValue(DirectoryValue left, DirectoryValue right) =>
        left.Bytes != null || right.Bytes != null
            ? left.Bytes != null && right.Bytes != null && left.Bytes.AsSpan().SequenceEqual(right.Bytes)
            : IsDistinguishedName(left) && IsDistinguishedName(right)
                ? string.Equals(Normalized(left.Text!), Normalized(right.Text!), StringComparison.OrdinalIgnoreCase)
                : string.Equals(left.Text, right.Text, StringComparison.OrdinalIgnoreCase);

    private static string Normalized(string dn) =>
        System.Text.RegularExpressions.Regex.Replace(dn.Trim(), @"\s*([,=+])\s*", "$1");

    // Denies Everyone the deletion of children on a protected object's
    // parent, so that deleting the child is refused even to those who may
    // delete children there.
    protected void ProtectParent(string dn)
    {
        string parent = DirectoryClient.ParentOf(dn);
        var entry = ReadEntry(parent, new[] { "nTSecurityDescriptor" });
        if (entry == null)
        {
            // A naming context head has no parent object to protect.
            return;
        }
        if (entry.ValuesOf("nTSecurityDescriptor").FirstOrDefault() is not byte[] bytes)
        {
            throw new ADException($"The security descriptor of '{parent}' could not be read; the deletion of its children " +
                                  "was not denied, so the protected object can still be deleted through its parent.");
        }
        var descriptor = SecurityDescriptor.Parse(bytes);
        if (descriptor.DeniesChildDeletion)
        {
            return;
        }
        descriptor.DenyChildDeletion();
        Directory(c =>
        {
            c.Modify(parent, new[] { new AttributeChange("nTSecurityDescriptor", ChangeOperation.Replace,
                new[] { DirectoryValue.Of(descriptor.ToBytes()) }) });
            return 0;
        });
    }

    // A SecureString as text, for the moment it is written into a request.
    protected static string Plain(System.Security.SecureString secure)
    {
        IntPtr pointer = System.Runtime.InteropServices.Marshal.SecureStringToGlobalAllocUnicode(secure);
        try
        {
            return System.Runtime.InteropServices.Marshal.PtrToStringUni(pointer) ?? "";
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.ZeroFreeGlobalAllocUnicode(pointer);
        }
    }

    // A random password for a new computer account: 120 printable characters
    // from every class the complexity rule counts.
    protected static string RandomPassword()
    {
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lower = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string symbols = "!#$%()*+,-./:;=?@[]^_{|}~";
        string all = upper + lower + digits + symbols;
        var chars = new char[120];
        for (int i = 0; i < chars.Length; i++)
        {
            string pool = i switch { 0 => upper, 1 => lower, 2 => digits, 3 => symbols, _ => all };
            chars[i] = pool[RandomNumberGenerator.GetInt32(pool.Length)];
        }
        for (int i = chars.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }
        return new string(chars);
    }

    // The object written, read again for -PassThru.
    protected void PassThruAs(ADType type, string dn)
    {
        if (ReadAs(type, dn) is ADEntity written)
        {
            WriteObject(written.ToPSObject());
        }
    }
}
