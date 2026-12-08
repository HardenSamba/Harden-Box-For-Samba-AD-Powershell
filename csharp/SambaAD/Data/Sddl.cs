using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SambaAD.Management;

namespace SambaAD.Data;

// The text form of a security descriptor, SDDL ([MS-DTYP] 2.5.1), with the
// conditional expressions of callback ACEs ([MS-DTYP] 2.5.1.1 and the binary
// form of 2.4.4.17), converted to the self-relative descriptor an
// authentication policy stores and back. The conversion is the one
// "samba-tool domain auth policy" makes with Samba's own SDDL code: the same
// ACE types, flags, rights and SID aliases, domain-relative aliases taken
// from the domain's SID, ACL revision 4, and device-relative expressions
// refused where a policy's "allowed to authenticate from" attributes cannot
// use them. Resource attribute ACEs (RA) are not converted.
public static class Sddl
{
    private const ushort SelfRelative = 0x8000;
    private const ushort DaclPresent = 0x0004;
    private const ushort SaclPresent = 0x0010;

    // The ACE types SDDL names, as Samba's SDDL code knows them.
    private static readonly (string Code, byte Type)[] AceTypes =
    {
        ("A", 0x00), ("D", 0x01), ("AU", 0x02), ("AL", 0x03), ("OA", 0x05), ("OD", 0x06), ("OU", 0x07),
        ("OL", 0x08), ("XA", 0x09), ("XD", 0x0A), ("ZA", 0x0B), ("XU", 0x0D),
    };

    private static readonly (string Code, byte Flag)[] AceFlags =
    {
        ("OI", 0x01), ("CI", 0x02), ("NP", 0x04), ("IO", 0x08), ("ID", 0x10), ("SA", 0x40), ("FA", 0x80),
    };

    // The rights codes, in the order a mask is written with them; the file
    // rights are written only when they are the whole mask.
    private static readonly (string Code, uint Mask)[] Rights =
    {
        ("CC", 0x1), ("DC", 0x2), ("LC", 0x4), ("SW", 0x8), ("RP", 0x10), ("WP", 0x20), ("DT", 0x40), ("LO", 0x80),
        ("CR", 0x100), ("SD", 0x10000), ("RC", 0x20000), ("WD", 0x40000), ("WO", 0x80000), ("GA", 0x10000000),
        ("GX", 0x20000000), ("GW", 0x40000000), ("GR", 0x80000000),
    };

    private static readonly (string Code, uint Mask)[] FileRights =
    {
        ("FA", 0x1F01FF), ("FR", 0x120089), ("FW", 0x120116), ("FX", 0x1200A0),
    };

    // The SID aliases ([MS-DTYP] 2.4.2.4): well-known SIDs, and the RIDs of
    // the domain's own accounts and groups.
    private static readonly (string Code, string Sid)[] WellKnown =
    {
        ("WD", "S-1-1-0"), ("CO", "S-1-3-0"), ("CG", "S-1-3-1"), ("OW", "S-1-3-4"), ("NU", "S-1-5-2"),
        ("IU", "S-1-5-4"), ("SU", "S-1-5-6"), ("AN", "S-1-5-7"), ("ED", "S-1-5-9"), ("PS", "S-1-5-10"),
        ("AU", "S-1-5-11"), ("RC", "S-1-5-12"), ("SY", "S-1-5-18"), ("LS", "S-1-5-19"), ("NS", "S-1-5-20"),
        ("WR", "S-1-5-33"), ("UD", "S-1-5-84-0-0-0-0-0"), ("BA", "S-1-5-32-544"), ("BU", "S-1-5-32-545"),
        ("BG", "S-1-5-32-546"), ("PU", "S-1-5-32-547"), ("AO", "S-1-5-32-548"), ("SO", "S-1-5-32-549"),
        ("PO", "S-1-5-32-550"), ("BO", "S-1-5-32-551"), ("RE", "S-1-5-32-552"), ("RU", "S-1-5-32-554"),
        ("RD", "S-1-5-32-555"), ("NO", "S-1-5-32-556"), ("MU", "S-1-5-32-558"), ("LU", "S-1-5-32-559"),
        ("IS", "S-1-5-32-568"), ("CY", "S-1-5-32-569"), ("ER", "S-1-5-32-573"), ("CD", "S-1-5-32-574"),
        ("RA", "S-1-5-32-575"), ("ES", "S-1-5-32-576"), ("MS", "S-1-5-32-577"), ("HA", "S-1-5-32-578"),
        ("AA", "S-1-5-32-579"), ("RM", "S-1-5-32-580"), ("AC", "S-1-15-2-1"), ("LW", "S-1-16-4096"),
        ("ME", "S-1-16-8192"), ("MP", "S-1-16-8448"), ("HI", "S-1-16-12288"), ("SI", "S-1-16-16384"),
        ("AS", "S-1-18-1"), ("SS", "S-1-18-2"),
    };

    private static readonly (string Code, int Rid)[] DomainRelative =
    {
        ("RO", 498), ("LA", 500), ("LG", 501), ("DA", 512), ("DU", 513), ("DG", 514), ("DC", 515), ("DD", 516),
        ("CA", 517), ("SA", 518), ("EA", 519), ("PA", 520), ("CN", 522), ("AP", 525), ("KA", 526), ("EK", 527),
        ("RS", 553),
    };

    // The operators of conditional expressions ([MS-DTYP] 2.4.4.17.6-8).
    private static readonly (string Name, byte Code)[] MemberOperators =
    {
        ("Not_Device_Member_of_Any", 0x93), ("Not_Device_Member_of", 0x91), ("Device_Member_of_Any", 0x8C),
        ("Device_Member_of", 0x8A), ("Not_Member_of_Any", 0x92), ("Not_Member_of", 0x90), ("Member_of_any", 0x8B),
        ("Member_of", 0x89),
    };

    private static readonly (string Name, byte Code)[] WordOperators =
    {
        ("Not_Contains", 0x8E), ("Not_Any_of", 0x8F), ("Contains", 0x86), ("Any_of", 0x88),
    };

    private static readonly (string Name, byte Code)[] Comparisons =
    {
        ("==", 0x80), ("!=", 0x81), ("<=", 0x83), (">=", 0x85), ("<", 0x82), (">", 0x84),
    };

    private const byte Exists = 0x87;
    private const byte NotExists = 0x8D;
    private const byte And = 0xA0;
    private const byte Or = 0xA1;
    private const byte Not = 0xA2;
    private const byte Int64Token = 0x04;
    private const byte StringToken = 0x10;
    private const byte OctetToken = 0x18;
    private const byte CompositeToken = 0x50;
    private const byte SidToken = 0x51;
    private static readonly byte[] ApplicationData = Encoding.ASCII.GetBytes("artx");

    private static readonly (string Prefix, byte Code)[] AttributePrefixes =
    {
        ("@USER.", 0xF9), ("@RESOURCE.", 0xFA), ("@DEVICE.", 0xFB),
    };

    // The binary descriptor an SDDL string stands for. With allowDevice
    // false, an expression about the device is refused, as Samba refuses it
    // for msDS-UserAllowedToAuthenticateFrom and
    // msDS-ServiceAllowedToAuthenticateFrom.
    public static byte[] ToBinary(string sddl, SecurityIdentifier domain, bool allowDevice) =>
        new Parser(sddl, domain, allowDevice).Descriptor();

    // The SDDL text of a binary descriptor, written as Samba writes it.
    public static string ToText(byte[] bytes, SecurityIdentifier domain) => new Renderer(bytes, domain).Descriptor();

    private static SecurityIdentifier? AliasSid(string code, SecurityIdentifier domain)
    {
        foreach (var (alias, sid) in WellKnown)
        {
            if (alias == code)
            {
                return new SecurityIdentifier(sid);
            }
        }
        foreach (var (alias, rid) in DomainRelative)
        {
            if (alias == code)
            {
                return new SecurityIdentifier(domain.Value + "-" + rid.ToString(CultureInfo.InvariantCulture));
            }
        }
        return null;
    }

    // A SID as its alias, or as S-1-...; a domain-relative alias is not
    // used inside a conditional expression, as Samba writes none there.
    private static string SidText(SecurityIdentifier sid, SecurityIdentifier? domain)
    {
        foreach (var (alias, known) in WellKnown)
        {
            if (known == sid.Value)
            {
                return alias;
            }
        }
        foreach (var (alias, rid) in DomainRelative)
        {
            if (domain != null && sid.Value == domain.Value + "-" + rid.ToString(CultureInfo.InvariantCulture))
            {
                return alias;
            }
        }
        return sid.Value;
    }

    private sealed class Parser
    {
        private readonly string text;
        private readonly SecurityIdentifier domain;
        private readonly bool allowDevice;
        private int at;

        public Parser(string text, SecurityIdentifier domain, bool allowDevice)
        {
            this.text = text;
            this.domain = domain;
            this.allowDevice = allowDevice;
        }

        private SddlException Fail(string reason) => new(reason, at, text);

        private char Peek => at < text.Length ? text[at] : '\0';

        private void Expect(char c)
        {
            if (Peek != c)
            {
                throw Fail($"expected '{c}'");
            }
            at++;
        }

        public byte[] Descriptor()
        {
            byte[]? owner = null, group = null, dacl = null, sacl = null;
            ushort control = SelfRelative;
            while (at < text.Length)
            {
                if (at + 1 >= text.Length || text[at + 1] != ':' || "OGDS".IndexOf(text[at]) < 0)
                {
                    throw Fail("expected '[OGDS]:' section start (or the previous section ended prematurely)");
                }
                char section = text[at];
                at += 2;
                switch (section)
                {
                    case 'O':
                        owner = Sid().ToBytes();
                        break;
                    case 'G':
                        group = Sid().ToBytes();
                        break;
                    case 'D':
                        control |= DaclPresent;
                        control |= (ushort)AclFlags();
                        dacl = Acl(system: false);
                        break;
                    default:
                        control |= SaclPresent;
                        control |= (ushort)(AclFlags() << 1);
                        sacl = Acl(system: true);
                        break;
                }
            }
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(new byte[20]);
            int[] offsets = new int[4];
            byte[]?[] parts = { owner, group, sacl, dacl };
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] is byte[] part)
                {
                    offsets[i] = (int)stream.Position;
                    writer.Write(part);
                }
            }
            byte[] bytes = stream.ToArray();
            bytes[0] = 1;
            BitConverter.TryWriteBytes(bytes.AsSpan(2, 2), control);
            for (int i = 0; i < 4; i++)
            {
                BitConverter.TryWriteBytes(bytes.AsSpan(4 + 4 * i, 4), offsets[i]);
            }
            return bytes;
        }

        // The P, AR and AI flags of a DACL, as their DACL control bits; a
        // SACL's are the same shifted left by one.
        private int AclFlags()
        {
            int flags = 0;
            while (true)
            {
                if (Peek == 'P')
                {
                    flags |= 0x1000;
                    at++;
                }
                else if (string.CompareOrdinal(text, at, "AR", 0, 2) == 0)
                {
                    flags |= 0x0100;
                    at += 2;
                }
                else if (string.CompareOrdinal(text, at, "AI", 0, 2) == 0)
                {
                    flags |= 0x0400;
                    at += 2;
                }
                else
                {
                    return flags;
                }
            }
        }

        private byte[] Acl(bool system)
        {
            var aces = new List<byte[]>();
            while (Peek == '(')
            {
                aces.Add(Ace(system));
            }
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write((byte)4);
            writer.Write((byte)0);
            writer.Write((ushort)(8 + aces.Sum(a => a.Length)));
            writer.Write((ushort)aces.Count);
            writer.Write((ushort)0);
            foreach (var ace in aces)
            {
                writer.Write(ace);
            }
            return stream.ToArray();
        }

        private byte[] Ace(bool system)
        {
            int start = at;
            Expect('(');
            string typeCode = Field();
            var found = AceTypes.FirstOrDefault(t => t.Code == typeCode);
            if (found.Code == null)
            {
                at = start + 1;
                throw Fail(typeCode == "RA"
                    ? "resource attribute ACEs (RA) are not supported by SambaAD's SDDL conversion"
                    : $"Unknown ACE type - {typeCode}");
            }
            byte type = found.Type;
            Expect(';');
            byte flags = Flags();
            Expect(';');
            uint mask = Mask();
            Expect(';');
            Guid? objectType = GuidField();
            Expect(';');
            Guid? inherited = GuidField();
            Expect(';');
            var trustee = Sid();
            bool callback = type is 0x09 or 0x0A or 0x0B or 0x0D;
            bool isObject = type is 0x05 or 0x06 or 0x07 or 0x08 or 0x0B;
            byte[]? condition = null;
            if (Peek == ';')
            {
                if (!callback)
                {
                    throw Fail("ACE has trailing section but is not a callback or resource ACE");
                }
                at++;
                condition = Condition();
            }
            else if (callback)
            {
                at = start;
                throw Fail("callback ACE has no trailing data");
            }
            Expect(')');
            if (!isObject && (objectType != null || inherited != null))
            {
                at = start;
                throw Fail("an object GUID is given for an ACE type that holds none");
            }
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(type);
            writer.Write(flags);
            writer.Write((ushort)0);
            writer.Write(mask);
            if (isObject)
            {
                writer.Write((objectType != null ? 1 : 0) | (inherited != null ? 2 : 0));
                if (objectType is Guid o)
                {
                    writer.Write(o.ToByteArray());
                }
                if (inherited is Guid i)
                {
                    writer.Write(i.ToByteArray());
                }
            }
            writer.Write(trustee.ToBytes());
            if (condition != null)
            {
                writer.Write(ApplicationData);
                writer.Write(condition);
            }
            while (stream.Length % 4 != 0)
            {
                writer.Write((byte)0);
            }
            byte[] bytes = stream.ToArray();
            BitConverter.TryWriteBytes(bytes.AsSpan(2, 2), (ushort)bytes.Length);
            return bytes;
        }

        private string Field()
        {
            int start = at;
            while (at < text.Length && text[at] != ';' && text[at] != ')')
            {
                at++;
            }
            return text[start..at];
        }

        private byte Flags()
        {
            int start = at;
            string field = Field();
            byte flags = 0;
            for (int i = 0; i < field.Length; i += 2)
            {
                var flag = i + 2 <= field.Length ? AceFlags.FirstOrDefault(f => f.Code == field.Substring(i, 2)) : default;
                if (flag.Code == null)
                {
                    at = start;
                    throw Fail("could not parse flags");
                }
                flags |= flag.Flag;
            }
            return flags;
        }

        private uint Mask()
        {
            int start = at;
            string field = Field();
            if (field.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (uint.TryParse(field.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint hex))
                {
                    return hex;
                }
            }
            else if (field.Length > 0 && char.IsDigit(field[0]))
            {
                if (uint.TryParse(field, NumberStyles.None, CultureInfo.InvariantCulture, out uint number))
                {
                    return number;
                }
            }
            else
            {
                uint mask = 0;
                int i = 0;
                while (i + 2 <= field.Length)
                {
                    string code = field.Substring(i, 2);
                    var right = Rights.Concat(FileRights).FirstOrDefault(r => r.Code == code);
                    if (right.Code == null)
                    {
                        break;
                    }
                    mask |= right.Mask;
                    i += 2;
                }
                if (i == field.Length)
                {
                    return mask;
                }
            }
            at = start;
            throw Fail("could not parse access string");
        }

        private Guid? GuidField()
        {
            int start = at;
            string field = Field();
            if (field.Length == 0)
            {
                return null;
            }
            if (Guid.TryParseExact(field, "D", out Guid guid))
            {
                return guid;
            }
            at = start;
            throw Fail("could not parse GUID");
        }

        // A SID as S-1-... or a two-letter alias; an owner or group SID ends
        // where the next section starts.
        private SecurityIdentifier Sid()
        {
            int start = at;
            if (Peek == 'S' && at + 1 < text.Length && text[at + 1] == '-')
            {
                at += 2;
                while (true)
                {
                    if (at + 1 < text.Length && text[at] == '0' && text[at + 1] is 'x' or 'X')
                    {
                        at += 2;
                        while (at < text.Length && Uri.IsHexDigit(text[at])) at++;
                    }
                    else
                    {
                        while (at < text.Length && char.IsDigit(text[at])) at++;
                    }
                    if (at + 1 < text.Length && text[at] == '-' && char.IsDigit(text[at + 1]))
                    {
                        at++;
                        continue;
                    }
                    break;
                }
                try
                {
                    return new SecurityIdentifier(text[start..at]);
                }
                catch (ArgumentException)
                {
                    at = start;
                    throw Fail("could not parse SID");
                }
            }
            if (at + 2 <= text.Length && AliasSid(text.Substring(at, 2), domain) is SecurityIdentifier alias)
            {
                at += 2;
                return alias;
            }
            throw Fail("could not parse SID");
        }

        // A conditional expression in its parentheses, as the tokens of
        // [MS-DTYP] 2.4.4.17 in postfix order.
        private byte[] Condition()
        {
            Expect('(');
            var tokens = new List<byte>();
            Expression(tokens);
            Space();
            Expect(')');
            return tokens.ToArray();
        }

        private void Space()
        {
            while (at < text.Length && text[at] == ' ')
            {
                at++;
            }
        }

        private bool Take(string symbol)
        {
            Space();
            if (string.CompareOrdinal(text, at, symbol, 0, symbol.Length) == 0)
            {
                at += symbol.Length;
                return true;
            }
            return false;
        }

        // || binds less tightly than &&, which binds less tightly than !.
        private void Expression(List<byte> tokens)
        {
            Conjunction(tokens);
            while (Take("||"))
            {
                Conjunction(tokens);
                tokens.Add(Or);
            }
        }

        private void Conjunction(List<byte> tokens)
        {
            Unary(tokens);
            while (Take("&&"))
            {
                Unary(tokens);
                tokens.Add(And);
            }
        }

        private void Unary(List<byte> tokens)
        {
            Space();
            if (Peek == '!' && (at + 1 >= text.Length || text[at + 1] != '='))
            {
                at++;
                Unary(tokens);
                tokens.Add(Not);
                return;
            }
            Primary(tokens);
        }

        private void Primary(List<byte> tokens)
        {
            Space();
            if (Peek == '(')
            {
                at++;
                Expression(tokens);
                Space();
                Expect(')');
                return;
            }
            bool notExists = Word("Not_Exists");
            if (notExists || Word("Exists"))
            {
                Space();
                Attribute(tokens);
                tokens.Add(notExists ? NotExists : Exists);
                return;
            }
            foreach (var (name, code) in MemberOperators)
            {
                if (Word(name))
                {
                    if (!allowDevice && name.Contains("Device", StringComparison.Ordinal))
                    {
                        at -= name.Length;
                        throw DeviceRefused();
                    }
                    Space();
                    if (Peek == '{')
                    {
                        Composite(tokens, sidsOnly: true);
                    }
                    else
                    {
                        SidLiteral(tokens);
                    }
                    tokens.Add(code);
                    return;
                }
            }
            Attribute(tokens);
            Space();
            foreach (var (symbol, code) in Comparisons)
            {
                if (Take(symbol))
                {
                    Operand(tokens);
                    tokens.Add(code);
                    return;
                }
            }
            foreach (var (name, code) in WordOperators)
            {
                if (Word(name))
                {
                    Operand(tokens);
                    tokens.Add(code);
                    return;
                }
            }
        }

        private SddlException DeviceRefused() =>
            Fail("a device-relative expression will never evaluate to true in this context " +
                 "(did you intend a user-relative expression?)");

        // A keyword, matched without regard to case, not followed by a
        // character of a name.
        private bool Word(string word)
        {
            Space();
            if (at + word.Length > text.Length ||
                string.Compare(text, at, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }
            int end = at + word.Length;
            if (end < text.Length && IsNameChar(text[end]))
            {
                return false;
            }
            at = end;
            return true;
        }

        private static bool IsNameChar(char c) => char.IsAsciiLetterOrDigit(c) || c is ':' or '/' or '.' or '_' or '%';

        // An attribute: @USER., @RESOURCE. or @DEVICE. and a name, or a local
        // attribute's name alone.
        private void Attribute(List<byte> tokens)
        {
            Space();
            int start = at;
            byte code = 0xF8;
            if (Peek == '@')
            {
                var prefix = AttributePrefixes.FirstOrDefault(p =>
                    string.Compare(text, at, p.Prefix, 0, p.Prefix.Length, StringComparison.OrdinalIgnoreCase) == 0);
                if (prefix.Prefix == null)
                {
                    throw Fail("unknown attribute prefix");
                }
                if (!allowDevice && prefix.Code == 0xFB)
                {
                    throw DeviceRefused();
                }
                code = prefix.Code;
                at += prefix.Prefix.Length;
            }
            else if (!char.IsAsciiLetter(Peek))
            {
                throw Fail("expected an attribute name");
            }
            int nameStart = at;
            var name = new StringBuilder();
            while (at < text.Length && IsNameChar(text[at]))
            {
                if (text[at] == '%')
                {
                    if (at + 5 > text.Length || !ushort.TryParse(text.AsSpan(at + 1, 4), NumberStyles.HexNumber,
                                                                 CultureInfo.InvariantCulture, out ushort escaped))
                    {
                        throw Fail("could not parse an escaped character of an attribute name");
                    }
                    name.Append((char)escaped);
                    at += 5;
                    continue;
                }
                name.Append(text[at]);
                at++;
            }
            if (at == nameStart)
            {
                at = start;
                throw Fail("expected an attribute name");
            }
            tokens.Add(code);
            AddText(tokens, name.ToString());
        }

        private static void AddLength(List<byte> tokens, int length) => tokens.AddRange(BitConverter.GetBytes(length));

        private static void AddText(List<byte> tokens, string value)
        {
            byte[] bytes = Encoding.Unicode.GetBytes(value);
            AddLength(tokens, bytes.Length);
            tokens.AddRange(bytes);
        }

        // The right side of a comparison: a literal, a composite of
        // literals, or another attribute.
        private void Operand(List<byte> tokens)
        {
            Space();
            if (Peek == '{')
            {
                Composite(tokens, sidsOnly: false);
            }
            else if (Peek == '@' || (char.IsAsciiLetter(Peek) && !Word("SID", peek: true)))
            {
                Attribute(tokens);
            }
            else
            {
                Literal(tokens);
            }
        }

        private bool Word(string word, bool peek)
        {
            int saved = at;
            bool found = Word(word);
            if (peek)
            {
                at = saved;
            }
            return found;
        }

        private void Composite(List<byte> tokens, bool sidsOnly)
        {
            Expect('{');
            var inner = new List<byte>();
            Space();
            if (Peek != '}')
            {
                while (true)
                {
                    if (sidsOnly)
                    {
                        SidLiteral(inner);
                    }
                    else
                    {
                        Literal(inner);
                    }
                    Space();
                    if (Peek != ',')
                    {
                        break;
                    }
                    at++;
                }
            }
            Space();
            Expect('}');
            tokens.Add(CompositeToken);
            AddLength(tokens, inner.Count);
            tokens.AddRange(inner);
        }

        private void SidLiteral(List<byte> tokens)
        {
            Space();
            if (!Word("SID") || Peek != '(')
            {
                throw Fail("expected SID(...)");
            }
            at++;
            var sid = Sid();
            Expect(')');
            byte[] bytes = sid.ToBytes();
            tokens.Add(SidToken);
            AddLength(tokens, bytes.Length);
            tokens.AddRange(bytes);
        }

        // A literal: a number, a "string", an #octet string or a SID(...).
        private void Literal(List<byte> tokens)
        {
            Space();
            if (Peek == '"')
            {
                int close = text.IndexOf('"', at + 1);
                if (close < 0)
                {
                    throw Fail("unterminated string");
                }
                tokens.Add(StringToken);
                AddText(tokens, text[(at + 1)..close]);
                at = close + 1;
                return;
            }
            if (Peek == '#')
            {
                int start = ++at;
                while (at < text.Length && Uri.IsHexDigit(text[at]))
                {
                    at++;
                }
                if ((at - start) % 2 != 0)
                {
                    throw Fail("an octet string needs an even number of hexadecimal digits");
                }
                byte[] octets = Convert.FromHexString(text[start..at]);
                tokens.Add(OctetToken);
                AddLength(tokens, octets.Length);
                tokens.AddRange(octets);
                return;
            }
            if (Word("SID", peek: true))
            {
                SidLiteral(tokens);
                return;
            }
            Number(tokens);
        }

        // An integer with its sign and base ([MS-DTYP] 2.4.4.17.4): sign 1
        // for +, 2 for -, 3 for none; base 1 octal, 2 decimal, 3 hexadecimal.
        private void Number(List<byte> tokens)
        {
            int start = at;
            byte sign = 3;
            if (Peek is '+' or '-')
            {
                sign = Peek == '+' ? (byte)1 : (byte)2;
                at++;
            }
            byte numberBase;
            int digits = at;
            ulong magnitude;
            if (Peek == '0' && at + 1 < text.Length && text[at + 1] is 'x' or 'X')
            {
                at += 2;
                digits = at;
                while (at < text.Length && Uri.IsHexDigit(text[at])) at++;
                numberBase = 3;
                if (!ulong.TryParse(text.AsSpan(digits, at - digits), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out magnitude))
                {
                    at = start;
                    throw Fail("could not parse an integer");
                }
            }
            else if (Peek == '0' && at + 1 < text.Length && char.IsDigit(text[at + 1]))
            {
                while (at < text.Length && text[at] is >= '0' and <= '7') at++;
                numberBase = 1;
                magnitude = 0;
                foreach (char c in text.AsSpan(digits, at - digits))
                {
                    magnitude = checked(magnitude * 8 + (ulong)(c - '0'));
                }
            }
            else
            {
                while (at < text.Length && char.IsDigit(text[at])) at++;
                numberBase = 2;
                if (at == digits || !ulong.TryParse(text.AsSpan(digits, at - digits), NumberStyles.None, CultureInfo.InvariantCulture, out magnitude))
                {
                    at = start;
                    throw Fail("could not parse an integer");
                }
            }
            if (magnitude > (sign == 2 ? 1UL << 63 : long.MaxValue))
            {
                at = start;
                throw Fail("the integer is out of range");
            }
            long value = sign == 2 ? unchecked(-(long)magnitude) : (long)magnitude;
            tokens.Add(Int64Token);
            tokens.AddRange(BitConverter.GetBytes(value));
            tokens.Add(sign);
            tokens.Add(numberBase);
        }
    }

    private sealed class Renderer
    {
        private readonly byte[] bytes;
        private readonly SecurityIdentifier domain;

        public Renderer(byte[] bytes, SecurityIdentifier domain)
        {
            this.bytes = bytes;
            this.domain = domain;
        }

        public string Descriptor()
        {
            if (bytes.Length < 20 || bytes[0] != 1)
            {
                throw new FormatException("The value is not a self-relative security descriptor of revision 1.");
            }
            ushort control = BitConverter.ToUInt16(bytes, 2);
            int owner = BitConverter.ToInt32(bytes, 4);
            int group = BitConverter.ToInt32(bytes, 8);
            int sacl = BitConverter.ToInt32(bytes, 12);
            int dacl = BitConverter.ToInt32(bytes, 16);
            var text = new StringBuilder();
            if (owner > 0)
            {
                text.Append("O:").Append(SidText(new SecurityIdentifier(bytes, owner), domain));
            }
            if (group > 0)
            {
                text.Append("G:").Append(SidText(new SecurityIdentifier(bytes, group), domain));
            }
            if ((control & DaclPresent) != 0)
            {
                text.Append("D:").Append(ControlText(control, 0)).Append(dacl > 0 ? Acl(dacl) : "");
            }
            if ((control & SaclPresent) != 0)
            {
                text.Append("S:").Append(ControlText(control, 1)).Append(sacl > 0 ? Acl(sacl) : "");
            }
            return text.ToString();
        }

        private static string ControlText(ushort control, int shift) =>
            ((control & (0x1000 << shift)) != 0 ? "P" : "") + ((control & (0x0100 << shift)) != 0 ? "AR" : "") +
            ((control & (0x0400 << shift)) != 0 ? "AI" : "");

        private string Acl(int offset)
        {
            int count = BitConverter.ToUInt16(bytes, offset + 4);
            var text = new StringBuilder();
            int position = offset + 8;
            for (int i = 0; i < count; i++)
            {
                int size = BitConverter.ToUInt16(bytes, position + 2);
                text.Append(Ace(bytes.AsSpan(position, size).ToArray()));
                position += size;
            }
            return text.ToString();
        }

        private string Ace(byte[] ace)
        {
            byte type = ace[0];
            var known = AceTypes.FirstOrDefault(t => t.Type == type);
            if (known.Code == null)
            {
                throw new FormatException($"The ACE type 0x{type:x2} has no SDDL form SambaAD writes.");
            }
            var text = new StringBuilder("(").Append(known.Code).Append(';');
            foreach (var (code, flag) in AceFlags)
            {
                if ((ace[1] & flag) != 0)
                {
                    text.Append(code);
                }
            }
            text.Append(';').Append(MaskText(BitConverter.ToUInt32(ace, 4))).Append(';');
            int position = 8;
            string objectType = "", inherited = "";
            if (type is 0x05 or 0x06 or 0x07 or 0x08 or 0x0B)
            {
                int flags = BitConverter.ToInt32(ace, 8);
                position = 12;
                if ((flags & 1) != 0)
                {
                    objectType = new Guid(ace.AsSpan(position, 16)).ToString("D");
                    position += 16;
                }
                if ((flags & 2) != 0)
                {
                    inherited = new Guid(ace.AsSpan(position, 16)).ToString("D");
                    position += 16;
                }
            }
            var trustee = new SecurityIdentifier(ace, position);
            position += trustee.BinaryLength;
            text.Append(objectType).Append(';').Append(inherited).Append(';').Append(SidText(trustee, domain));
            if (type is 0x09 or 0x0A or 0x0B or 0x0D)
            {
                text.Append(';').Append(Condition(ace, position));
            }
            return text.Append(')').ToString();
        }

        private static string MaskText(uint mask)
        {
            foreach (var (code, value) in FileRights)
            {
                if (mask == value)
                {
                    return code;
                }
            }
            var text = new StringBuilder();
            uint rest = mask;
            foreach (var (code, value) in Rights)
            {
                if ((mask & value) != 0)
                {
                    text.Append(code);
                    rest &= ~value;
                }
            }
            return rest != 0 || mask == 0 ? "0x" + mask.ToString("x", CultureInfo.InvariantCulture) : text.ToString();
        }

        // The infix text of the postfix tokens after "artx", every operation
        // in parentheses as Samba writes them.
        private string Condition(byte[] ace, int position)
        {
            if (ace.Length < position + 4 || !ace.AsSpan(position, 4).SequenceEqual(ApplicationData))
            {
                throw new FormatException("The callback ACE does not hold a conditional expression.");
            }
            position += 4;
            var stack = new Stack<(string Text, bool Operation)>();
            while (position < ace.Length && ace[position] != 0)
            {
                byte code = ace[position++];
                switch (code)
                {
                    case 0xF8 or 0xF9 or 0xFA or 0xFB:
                        string prefix = code switch { 0xF9 => "@USER.", 0xFA => "@RESOURCE.", 0xFB => "@DEVICE.", _ => "" };
                        stack.Push((prefix + EscapedName(Text(ace, ref position)), false));
                        break;
                    case Exists or NotExists:
                        stack.Push(($"({(code == Exists ? "Exists" : "Not_Exists")} {stack.Pop().Text})", true));
                        break;
                    case Not:
                        var operand = stack.Pop();
                        stack.Push(($"(!{(operand.Operation ? operand.Text : "(" + operand.Text + ")")})", true));
                        break;
                    case And or Or:
                        var right = stack.Pop();
                        var left = stack.Pop();
                        stack.Push(($"({Wrapped(left)} {(code == And ? "&&" : "||")} {Wrapped(right)})", true));
                        break;
                    default:
                        if (MemberOperators.Any(m => m.Code == code))
                        {
                            stack.Push(($"({MemberOperators.First(m => m.Code == code).Name} {stack.Pop().Text})", true));
                        }
                        else if (Comparisons.Any(c => c.Code == code) || WordOperators.Any(w => w.Code == code))
                        {
                            string name = Comparisons.Concat(WordOperators).First(o => o.Code == code).Name;
                            var value = stack.Pop();
                            var attribute = stack.Pop();
                            stack.Push(($"({attribute.Text} {name} {value.Text})", true));
                        }
                        else
                        {
                            position--;
                            stack.Push((Literal(ace, ref position), false));
                        }
                        break;
                }
            }
            if (stack.Count != 1)
            {
                throw new FormatException("The conditional expression of the ACE is not well formed.");
            }
            var whole = stack.Pop();
            return whole.Operation ? whole.Text : "(" + whole.Text + ")";
        }

        private static string Wrapped((string Text, bool Operation) item) => item.Operation ? item.Text : "(" + item.Text + ")";

        private static string EscapedName(string name)
        {
            var text = new StringBuilder();
            foreach (char c in name)
            {
                if (char.IsAsciiLetterOrDigit(c) || c is ':' or '/' or '.' or '_')
                {
                    text.Append(c);
                }
                else
                {
                    text.Append('%').Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                }
            }
            return text.ToString();
        }

        private static string Text(byte[] ace, ref int position)
        {
            int length = BitConverter.ToInt32(ace, position);
            string value = Encoding.Unicode.GetString(ace, position + 4, length);
            position += 4 + length;
            return value;
        }

        private string Literal(byte[] ace, ref int position)
        {
            byte code = ace[position++];
            switch (code)
            {
                case 0x01 or 0x02 or 0x03 or Int64Token:
                    long value = BitConverter.ToInt64(ace, position);
                    byte sign = ace[position + 8];
                    byte numberBase = ace[position + 9];
                    position += 10;
                    ulong magnitude = value < 0 ? unchecked((ulong)-value) : (ulong)value;
                    string digits = numberBase switch
                    {
                        1 => magnitude == 0 ? "0" : "0" + Convert.ToString(unchecked((long)magnitude), 8),
                        3 => "0x" + magnitude.ToString("x", CultureInfo.InvariantCulture),
                        _ => magnitude.ToString(CultureInfo.InvariantCulture),
                    };
                    return (value < 0 ? "-" : sign == 1 ? "+" : "") + digits;
                case StringToken:
                    return "\"" + Text(ace, ref position) + "\"";
                case OctetToken:
                    int octets = BitConverter.ToInt32(ace, position);
                    string hex = Convert.ToHexString(ace, position + 4, octets);
                    position += 4 + octets;
                    return "#" + hex;
                case SidToken:
                    int length = BitConverter.ToInt32(ace, position);
                    var sid = new SecurityIdentifier(ace, position + 4);
                    position += 4 + length;
                    return "SID(" + SidText(sid, null) + ")";
                case CompositeToken:
                    int size = BitConverter.ToInt32(ace, position);
                    position += 4;
                    int end = position + size;
                    var items = new List<string>();
                    while (position < end)
                    {
                        items.Add(Literal(ace, ref position));
                    }
                    return "{" + string.Join(", ", items) + "}";
                default:
                    throw new FormatException($"The token 0x{code:x2} of the conditional expression is not known.");
            }
        }
    }
}

// SDDL that cannot be converted, reported as Samba reports it: the reason,
// where in the text, and the text.
public sealed class SddlException : ArgumentException
{
    public SddlException(string reason, int position, string sddl)
        : base($"Unable to parse SDDL: {reason}, at position {position} of '{sddl}'.")
    {
    }
}
