using System;
using System.Collections.Generic;
using System.Globalization;
using SambaAD.Management;
using SambaAD.Data;

namespace SambaAD.Query;

// What each -Filter property name stands for in LDAP, for one object type:
// an LDAP name stands for itself; a Windows property name for the attribute
// behind it; and the properties computed from flags, such as Enabled, for a
// bitwise test of userAccountControl. Values are written the way the
// attribute stores them.
public static class FilterTerms
{
    private static readonly HashSet<string> IntervalAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "accountExpires", "pwdLastSet", "lastLogon", "lastLogonTimestamp", "badPasswordTime", "lockoutTime",
    };

    private static readonly HashSet<string> TimeAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "whenCreated", "whenChanged", "createTimeStamp", "modifyTimeStamp",
    };

    private static readonly Dictionary<string, int> AccountFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PasswordNeverExpires"] = 0x10000,
        ["PasswordNotRequired"] = 0x20,
        ["SmartcardLogonRequired"] = 0x40000,
        ["TrustedForDelegation"] = 0x80000,
        ["AccountNotDelegated"] = 0x100000,
        ["DoesNotRequirePreAuth"] = 0x400000,
    };

    public static Func<string, FilterTerm> For(ADType type) => name => Term(type, name);

    private static FilterTerm Term(ADType type, string name)
    {
        if (name.Equals("Enabled", StringComparison.OrdinalIgnoreCase))
        {
            return new FilterTerm("userAccountControl", rewrite: (op, value) => Flag("userAccountControl", 0x2, op, !Truth(value)));
        }
        if (AccountFlags.TryGetValue(name, out int flag))
        {
            return new FilterTerm("userAccountControl", rewrite: (op, value) => Flag("userAccountControl", flag, op, Truth(value)));
        }
        if (name.Equals("GroupCategory", StringComparison.OrdinalIgnoreCase))
        {
            return new FilterTerm("groupType", rewrite: (op, value) =>
            {
                bool security = string.Equals(Convert.ToString(value, CultureInfo.InvariantCulture), "Security", StringComparison.OrdinalIgnoreCase) ||
                                Convert.ToString(value, CultureInfo.InvariantCulture) == "1";
                return Flag("groupType", unchecked((int)0x80000000), op, security);
            });
        }
        if (name.Equals("GroupScope", StringComparison.OrdinalIgnoreCase))
        {
            return new FilterTerm("groupType", rewrite: (op, value) =>
            {
                string scope = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
                int bit = scope.ToLowerInvariant() switch
                {
                    "global" or "1" => 0x2,
                    "domainlocal" or "0" => 0x4,
                    "universal" or "2" => 0x8,
                    _ => throw new FilterException($"'{scope}' is not a GroupScope."),
                };
                return Flag("groupType", bit, op, true);
            });
        }
        var property = type.Property(name);
        string attribute = property != null && property.Attributes.Length == 1 ? property.Attributes[0] : name;
        if (name.Equals("SID", StringComparison.OrdinalIgnoreCase)) attribute = "objectSid";
        if (name.Equals("ObjectGUID", StringComparison.OrdinalIgnoreCase)) attribute = "objectGUID";
        if (name.Equals("DistinguishedName", StringComparison.OrdinalIgnoreCase)) attribute = "distinguishedName";
        if (name.Equals("Name", StringComparison.OrdinalIgnoreCase)) attribute = "name";
        if (name.Equals("ObjectClass", StringComparison.OrdinalIgnoreCase)) attribute = "objectClass";
        string target = attribute;
        return new FilterTerm(target, value => Encode(target, value));
    }

    // A test of one bit of a flags attribute, kept or negated as the operator
    // and the value ask: Enabled -eq $true tests that ACCOUNTDISABLE is clear.
    private static string Flag(string attribute, int bit, string op, bool set)
    {
        bool wantSet = op switch
        {
            "-eq" => set,
            "-ne" => !set,
            _ => throw new FilterException($"Operator '{op}' cannot compare a flag property."),
        };
        string test = $"({attribute}:1.2.840.113556.1.4.803:={(uint)bit})";
        return wantSet ? test : $"(!{test})";
    }

    private static bool Truth(object value) => value switch
    {
        bool b => b,
        string s => s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1",
        long l => l != 0,
        int i => i != 0,
        _ => Convert.ToBoolean(value, CultureInfo.InvariantCulture),
    };

    // A value as the attribute stores it: a SID as text, a GUID as escaped
    // bytes are handled by the caller's escaping, times in their stored form.
    private static string Encode(string attribute, object value)
    {
        switch (value)
        {
            case bool b:
                return b ? "TRUE" : "FALSE";
            case DateTime time when IntervalAttributes.Contains(attribute):
                return time.ToFileTimeUtc().ToString(CultureInfo.InvariantCulture);
            case DateTime time when TimeAttributes.Contains(attribute):
                return time.ToUniversalTime().ToString("yyyyMMddHHmmss.0'Z'", CultureInfo.InvariantCulture);
            case SecurityIdentifier sid:
                return sid.Value;
            case Enum e:
                return Convert.ToInt64(e, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            default:
                return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }
    }
}
