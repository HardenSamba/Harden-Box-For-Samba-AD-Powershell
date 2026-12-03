using System;
using System.Globalization;
using System.Management.Automation;
using SambaAD.Management;
using System.Text.RegularExpressions;
using SambaAD.Data;

namespace SambaAD.Query;

// The value of an -Identity parameter: a distinguished name, a GUID, a SID or
// an account name, given as text, as a Guid or a SecurityIdentifier, or as an
// object a cmdlet returned. PowerShell converts any of these through the
// constructors, as the Windows module accepts them.
public sealed class ADIdentity
{
    private static readonly Regex DistinguishedNameShape = new(@"^[A-Za-z][A-Za-z0-9-]*\s*=", RegexOptions.CultureInvariant);
    private static readonly Regex SidShape = new(@"^S-1-[0-9]+(-[0-9]+)+$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public string Text { get; }
    public string? DistinguishedName { get; }
    public Guid? Guid { get; }
    public SecurityIdentifier? Sid { get; }

    public ADIdentity(string text)
    {
        Text = text.Trim();
        if (System.Guid.TryParse(Text, out var guid))
        {
            Guid = guid;
        }
        else if (SidShape.IsMatch(Text))
        {
            try { Sid = new SecurityIdentifier(Text); } catch (ArgumentException) { }
        }
        else if (DistinguishedNameShape.IsMatch(Text))
        {
            DistinguishedName = Text;
        }
    }

    public ADIdentity(Guid guid)
    {
        Guid = guid;
        Text = guid.ToString();
    }

    public ADIdentity(SecurityIdentifier sid)
    {
        Sid = sid;
        Text = sid.Value;
    }

    public ADIdentity(ADEntity entity)
    {
        DistinguishedName = entity.DistinguishedName;
        Guid = entity.ObjectGuid;
        Sid = entity.Sid;
        Text = entity.DistinguishedName;
    }

    public ADIdentity(PSObject value)
    {
        if (value.BaseObject is ADEntity entity)
        {
            DistinguishedName = entity.DistinguishedName;
            Guid = entity.ObjectGuid;
            Sid = entity.Sid;
            Text = entity.DistinguishedName;
            return;
        }
        var dn = value.Properties["DistinguishedName"]?.Value as string;
        if (!string.IsNullOrEmpty(dn))
        {
            DistinguishedName = dn;
            Text = dn;
            return;
        }
        var parsed = new ADIdentity(Convert.ToString(value.BaseObject, CultureInfo.InvariantCulture) ?? "");
        Text = parsed.Text;
        DistinguishedName = parsed.DistinguishedName;
        Guid = parsed.Guid;
        Sid = parsed.Sid;
    }

    public bool IsAccountName => DistinguishedName == null && Guid == null && Sid == null;

    public override string ToString() => Text;
}
