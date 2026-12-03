using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SambaAD.Management;

// A security identifier, MS-DTYP 2.4.2, in the members the Windows module's
// SID values offer: Value, AccountDomainSid, BinaryLength, GetBinaryForm.
// .NET's own SecurityIdentifier exists only on Windows; this one works on
// every platform, compares by value, and converts to its S-1-... text.
public sealed class SecurityIdentifier : IEquatable<SecurityIdentifier>, IComparable<SecurityIdentifier>
{
    private readonly byte revision;
    private readonly ulong authority;
    private readonly uint[] subAuthorities;

    public string Value { get; }

    public SecurityIdentifier(string sddl)
    {
        string text = sddl.Trim();
        string[] parts = text.Split('-');
        if (parts.Length < 3 || !parts[0].Equals("S", StringComparison.OrdinalIgnoreCase) ||
            !byte.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out revision) ||
            !TryAuthority(parts[2], out authority) || parts.Length - 3 > 15)
        {
            throw new ArgumentException($"'{sddl}' is not a security identifier.", nameof(sddl));
        }
        subAuthorities = new uint[parts.Length - 3];
        for (int i = 3; i < parts.Length; i++)
        {
            if (!uint.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out subAuthorities[i - 3]))
            {
                throw new ArgumentException($"'{sddl}' is not a security identifier.", nameof(sddl));
            }
        }
        Value = Render();
    }

    public SecurityIdentifier(byte[] binaryForm, int offset)
    {
        if (binaryForm.Length - offset < 8)
        {
            throw new ArgumentException("The bytes are too short for a security identifier.", nameof(binaryForm));
        }
        revision = binaryForm[offset];
        int count = binaryForm[offset + 1];
        if (revision != 1 || count > 15 || binaryForm.Length - offset < 8 + 4 * count)
        {
            throw new ArgumentException("The bytes are not a security identifier.", nameof(binaryForm));
        }
        authority = 0;
        for (int i = 0; i < 6; i++)
        {
            authority = (authority << 8) | binaryForm[offset + 2 + i];
        }
        subAuthorities = new uint[count];
        for (int i = 0; i < count; i++)
        {
            subAuthorities[i] = BitConverter.ToUInt32(LittleEndian(binaryForm, offset + 8 + 4 * i), 0);
        }
        Value = Render();
    }

    public int BinaryLength => 8 + 4 * subAuthorities.Length;

    // The domain part of an account SID, S-1-5-21-x-y-z, or null for any other.
    public SecurityIdentifier? AccountDomainSid =>
        authority == 5 && subAuthorities.Length >= 4 && subAuthorities[0] == 21
            ? new SecurityIdentifier($"S-1-5-{string.Join("-", subAuthorities.Take(4))}")
            : null;

    public void GetBinaryForm(byte[] binaryForm, int offset)
    {
        binaryForm[offset] = revision;
        binaryForm[offset + 1] = (byte)subAuthorities.Length;
        for (int i = 0; i < 6; i++)
        {
            binaryForm[offset + 2 + i] = (byte)(authority >> (8 * (5 - i)));
        }
        for (int i = 0; i < subAuthorities.Length; i++)
        {
            byte[] bytes = BitConverter.GetBytes(subAuthorities[i]);
            if (!BitConverter.IsLittleEndian) Array.Reverse(bytes);
            Buffer.BlockCopy(bytes, 0, binaryForm, offset + 8 + 4 * i, 4);
        }
    }

    public byte[] ToBytes()
    {
        var bytes = new byte[BinaryLength];
        GetBinaryForm(bytes, 0);
        return bytes;
    }

    public override string ToString() => Value;

    public bool Equals(SecurityIdentifier? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is SecurityIdentifier other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public int CompareTo(SecurityIdentifier? other) => string.CompareOrdinal(Value, other?.Value);

    private string Render()
    {
        var builder = new StringBuilder("S-");
        builder.Append(revision.ToString(CultureInfo.InvariantCulture)).Append('-');
        builder.Append(authority < (1UL << 32) ? authority.ToString(CultureInfo.InvariantCulture)
                                               : "0x" + authority.ToString("X12", CultureInfo.InvariantCulture));
        foreach (uint part in subAuthorities)
        {
            builder.Append('-').Append(part.ToString(CultureInfo.InvariantCulture));
        }
        return builder.ToString();
    }

    private static bool TryAuthority(string text, out ulong value)
    {
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return ulong.TryParse(text.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value) && value < (1UL << 48);
        }
        return ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value < (1UL << 48);
    }

    private static byte[] LittleEndian(byte[] source, int offset)
    {
        var bytes = new byte[4];
        Buffer.BlockCopy(source, offset, bytes, 0, 4);
        if (!BitConverter.IsLittleEndian) Array.Reverse(bytes);
        return bytes;
    }
}
