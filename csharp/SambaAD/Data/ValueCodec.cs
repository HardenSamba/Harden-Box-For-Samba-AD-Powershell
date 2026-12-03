using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Management;

namespace SambaAD.Data;

// Converts the values Web Services sends into the .NET types the cmdlets
// return, by the LDAP syntax the server names for each attribute: text stays
// text, integers become Int32 or Int64, booleans Boolean, times DateTime in
// local time, objectGUID a Guid, SIDs a SecurityIdentifier, other binary
// values byte arrays.
public static class ValueCodec
{
    private static readonly HashSet<string> GuidAttributes = new(StringComparer.OrdinalIgnoreCase)
    {
        "objectGUID", "schemaIDGUID", "attributeSecurityGUID", "msDS-AuthNPolicySiloMembersBL",
    };

    public static object? Decode(string attribute, string syntax, object raw)
    {
        if (raw is byte[] bytes)
        {
            if (syntax.Equals("SidString", StringComparison.OrdinalIgnoreCase) ||
                attribute.Equals("objectSid", StringComparison.OrdinalIgnoreCase))
            {
                return Sid(bytes);
            }
            if (bytes.Length == 16 && GuidAttributes.Contains(attribute))
            {
                return new Guid(bytes);
            }
            return bytes;
        }
        string text = (string)raw;
        switch (syntax)
        {
            case "Integer":
            case "Enumeration":
                return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) ? i
                     : long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long wide) ? wide : text;
            case "LargeInteger":
                return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l) ? l : text;
            case "Boolean":
                return text.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ? true
                     : text.Equals("FALSE", StringComparison.OrdinalIgnoreCase) ? false : text;
            case "GeneralizedTimeString":
                return GeneralizedTime(text) ?? (object)text;
            case "UTCTimeString":
                return UtcTime(text) ?? (object)text;
            default:
                return text;
        }
    }

    // A SID in its binary form, as a SecurityIdentifier; bytes that are not a
    // SID are returned as they came.
    public static object Sid(byte[] bytes)
    {
        try
        {
            return new SecurityIdentifier(bytes, 0);
        }
        catch (ArgumentException)
        {
            return bytes;
        }
    }

    // A generalized time such as 20261126100900.0Z, in local time as the
    // Windows cmdlets return it.
    public static DateTime? GeneralizedTime(string text)
    {
        string trimmed = text.Trim();
        string core = trimmed.TrimEnd('Z');
        int dot = core.IndexOf('.');
        string seconds = dot >= 0 ? core.Substring(0, dot) : core;
        if (DateTime.TryParseExact(seconds, "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime utc))
        {
            if (dot >= 0 && double.TryParse("0" + core.Substring(dot), NumberStyles.Float, CultureInfo.InvariantCulture, out double fraction))
            {
                utc = utc.AddTicks((long)Math.Round(fraction * TimeSpan.TicksPerSecond));
            }
            return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        }
        return null;
    }

    private static DateTime? UtcTime(string text)
    {
        string core = text.Trim().TrimEnd('Z');
        string[] formats = { "yyMMddHHmmss", "yyMMddHHmm" };
        if (DateTime.TryParseExact(core, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime utc))
        {
            return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        }
        return null;
    }

    // A 100-nanosecond count since 1601 as a local DateTime, or null for the
    // two values that mean "never", as the Windows extended properties
    // (PasswordLastSet, AccountExpirationDate, ...) render it.
    public static DateTime? FileTime(object? value)
    {
        long ticks = value switch
        {
            long l => l,
            int i => i,
            string s when long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsed) => parsed,
            _ => 0,
        };
        if (ticks <= 0 || ticks == long.MaxValue)
        {
            return null;
        }
        try
        {
            return DateTime.FromFileTime(ticks);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    // All the values of an attribute, decoded.
    public static List<object?> DecodeAll(DirectoryAttribute attribute) =>
        attribute.Values.Select(v => Decode(attribute.Name, attribute.Syntax, v)).ToList();
}
