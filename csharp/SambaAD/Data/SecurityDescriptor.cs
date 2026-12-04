using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SambaAD.Management;

namespace SambaAD.Data;

// A self-relative security descriptor as nTSecurityDescriptor holds it
// (MS-DTYP 2.4.6), with its discretionary ACL opened into ACEs so that the
// cmdlets can read and set what the Windows module keeps there: protection
// from accidental deletion, the right to change one's password, and the
// principals allowed to delegate to an account. Owner, group and system ACL
// are kept as they were read. .NET's own security descriptor classes rely on
// a security identifier type that exists on Windows only.
public sealed class SecurityDescriptor
{
    private const ushort DaclPresent = 0x0004;
    private const ushort SelfRelative = 0x8000;

    public const byte AccessAllowed = 0x00;
    public const byte AccessDenied = 0x01;
    public const byte AccessAllowedObject = 0x05;
    public const byte AccessDeniedObject = 0x06;
    public const byte InheritedAce = 0x10;
    public const byte ObjectInherit = 0x01;
    public const byte ContainerInherit = 0x02;
    public const byte InheritOnly = 0x08;

    public const int Delete = 0x00010000;
    public const int DeleteTree = 0x00000040;
    public const int DeleteChild = 0x00000002;
    public const int ControlAccess = 0x00000100;
    public const int GenericAllDirectory = 0x000F01FF;

    // The User-Change-Password extended right, MS-ADTS 5.1.3.2.1.
    public static readonly Guid UserChangePassword = new("ab721a53-1e2f-11d0-9819-00aa0040529b");

    public static readonly SecurityIdentifier Everyone = new("S-1-1-0");
    public static readonly SecurityIdentifier Self = new("S-1-5-10");
    public static readonly SecurityIdentifier Administrators = new("S-1-5-32-544");

    private ushort control;
    private byte[]? owner;
    private byte[]? group;
    private byte[]? sacl;
    private byte daclRevision = 2;
    private bool hasDacl;

    // Whether the descriptor has a DACL; one without grants everything, and
    // adding a deny ACE to it would deny everything else.
    public bool HasDacl => hasDacl;

    public List<Ace> Dacl { get; } = new();

    private SecurityDescriptor()
    {
    }

    // One ACE: its type, flags and mask, the object type of an object ACE,
    // the trustee, and anything else it holds, kept as read.
    public sealed class Ace
    {
        public byte Type { get; init; }
        public byte Flags { get; init; }
        public int Mask { get; set; }
        public Guid? ObjectType { get; init; }
        public SecurityIdentifier? Trustee { get; init; }
        public byte[] Raw { get; init; } = Array.Empty<byte>();
        public bool Inherited => (Flags & InheritedAce) != 0;

        // An explicit ACE that applies to the object itself, not only to
        // its children.
        public bool OnObject => (Flags & (InheritedAce | InheritOnly)) == 0;
        public bool IsDeny => Type is AccessDenied or AccessDeniedObject;

        public byte[] ToBytes()
        {
            if (Raw.Length > 0 && !Modified)
            {
                return Raw;
            }
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(Type);
            writer.Write(Flags);
            writer.Write((ushort)0);
            writer.Write(Mask);
            if (Type is AccessAllowedObject or AccessDeniedObject)
            {
                writer.Write(ObjectType.HasValue ? 1 : 0);
                if (ObjectType is Guid guid)
                {
                    writer.Write(guid.ToByteArray());
                }
            }
            writer.Write(Trustee!.ToBytes());
            byte[] bytes = stream.ToArray();
            BitConverter.TryWriteBytes(bytes.AsSpan(2, 2), (ushort)bytes.Length);
            return bytes;
        }

        internal bool Modified { get; set; }
    }

    public static Ace Allowed(int mask, SecurityIdentifier trustee) =>
        new() { Type = AccessAllowed, Mask = mask, Trustee = trustee };

    public static Ace Denied(int mask, SecurityIdentifier trustee) =>
        new() { Type = AccessDenied, Mask = mask, Trustee = trustee };

    public static Ace ObjectAce(byte type, int mask, Guid objectType, SecurityIdentifier trustee) =>
        new() { Type = type, Mask = mask, ObjectType = objectType, Trustee = trustee };

    // A descriptor owned by Administrators whose DACL allows the trustees
    // given every directory right, as msDS-AllowedToActOnBehalfOfOtherIdentity
    // holds the principals allowed to delegate to an account.
    public static SecurityDescriptor ForDelegation(IEnumerable<SecurityIdentifier> trustees)
    {
        var made = new SecurityDescriptor { control = DaclPresent | SelfRelative, owner = Administrators.ToBytes(), hasDacl = true };
        foreach (var trustee in trustees)
        {
            made.Dacl.Add(Allowed(GenericAllDirectory, trustee));
        }
        return made;
    }

    public static SecurityDescriptor Parse(byte[] bytes)
    {
        if (bytes.Length < 20 || bytes[0] != 1)
        {
            throw new FormatException("The security descriptor is not a self-relative descriptor of revision 1.");
        }
        var parsed = new SecurityDescriptor { control = BitConverter.ToUInt16(bytes, 2) };
        int ownerOffset = BitConverter.ToInt32(bytes, 4);
        int groupOffset = BitConverter.ToInt32(bytes, 8);
        int saclOffset = BitConverter.ToInt32(bytes, 12);
        int daclOffset = BitConverter.ToInt32(bytes, 16);
        parsed.owner = ownerOffset > 0 ? SidBytes(bytes, ownerOffset) : null;
        parsed.group = groupOffset > 0 ? SidBytes(bytes, groupOffset) : null;
        if (saclOffset > 0 && (parsed.control & 0x0010) != 0)
        {
            int size = BitConverter.ToUInt16(bytes, saclOffset + 2);
            parsed.sacl = bytes.AsSpan(saclOffset, size).ToArray();
        }
        if (daclOffset > 0 && (parsed.control & DaclPresent) != 0)
        {
            parsed.hasDacl = true;
            parsed.daclRevision = bytes[daclOffset];
            int count = BitConverter.ToUInt16(bytes, daclOffset + 4);
            int offset = daclOffset + 8;
            for (int i = 0; i < count; i++)
            {
                int size = BitConverter.ToUInt16(bytes, offset + 2);
                parsed.Dacl.Add(ReadAce(bytes.AsSpan(offset, size).ToArray()));
                offset += size;
            }
        }
        return parsed;
    }

    private static byte[] SidBytes(byte[] bytes, int offset) => bytes.AsSpan(offset, 8 + 4 * bytes[offset + 1]).ToArray();

    private static Ace ReadAce(byte[] raw)
    {
        byte type = raw[0];
        int mask = raw.Length >= 8 ? BitConverter.ToInt32(raw, 4) : 0;
        Guid? objectType = null;
        int sidOffset = 8;
        if (type is AccessAllowedObject or AccessDeniedObject or 0x07 or 0x08)
        {
            int flags = BitConverter.ToInt32(raw, 8);
            sidOffset = 12;
            if ((flags & 1) != 0)
            {
                objectType = new Guid(raw.AsSpan(sidOffset, 16));
                sidOffset += 16;
            }
            if ((flags & 2) != 0)
            {
                sidOffset += 16;
            }
        }
        SecurityIdentifier? trustee = null;
        if (type <= 0x08 && sidOffset + 8 <= raw.Length)
        {
            try { trustee = new SecurityIdentifier(raw, sidOffset); } catch (ArgumentException) { }
        }
        return new Ace { Type = type, Flags = raw[1], Mask = mask, ObjectType = objectType, Trustee = trustee, Raw = raw };
    }

    public byte[] ToBytes()
    {
        RequireDacl();
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(new byte[20]);
        int saclOffset = 0, daclOffset = 0, ownerOffset = 0, groupOffset = 0;
        if (sacl != null)
        {
            saclOffset = (int)stream.Position;
            writer.Write(sacl);
        }
        daclOffset = (int)stream.Position;
        var aces = Dacl.Select(a => a.ToBytes()).ToList();
        byte revision = Dacl.Any(a => a.Type is AccessAllowedObject or AccessDeniedObject) ? (byte)4 : daclRevision;
        writer.Write(revision);
        writer.Write((byte)0);
        writer.Write((ushort)(8 + aces.Sum(a => a.Length)));
        writer.Write((ushort)aces.Count);
        writer.Write((ushort)0);
        foreach (var ace in aces)
        {
            writer.Write(ace);
        }
        if (owner != null)
        {
            ownerOffset = (int)stream.Position;
            writer.Write(owner);
        }
        if (group != null)
        {
            groupOffset = (int)stream.Position;
            writer.Write(group);
        }
        byte[] bytes = stream.ToArray();
        bytes[0] = 1;
        BitConverter.TryWriteBytes(bytes.AsSpan(2, 2), (ushort)(control | DaclPresent | SelfRelative));
        BitConverter.TryWriteBytes(bytes.AsSpan(4, 4), ownerOffset);
        BitConverter.TryWriteBytes(bytes.AsSpan(8, 4), groupOffset);
        BitConverter.TryWriteBytes(bytes.AsSpan(12, 4), saclOffset);
        BitConverter.TryWriteBytes(bytes.AsSpan(16, 4), daclOffset);
        return bytes;
    }

    // The trustees the DACL allows, as the principals allowed to delegate.
    public IEnumerable<SecurityIdentifier> AllowedTrustees() =>
        Dacl.Where(a => a.Type == AccessAllowed && a.Trustee != null).Select(a => a.Trustee!);

    private void RequireDacl()
    {
        if (!hasDacl)
        {
            throw new InvalidOperationException("The object's security descriptor has no DACL; it is left as it is.");
        }
    }

    // Whether an explicit ACE that applies to the object denies Everyone
    // Delete and Delete Subtree, the mark of protection from accidental
    // deletion.
    public bool DeniesDeletion =>
        Dacl.Any(a => a.OnObject && a.Type == AccessDenied && Everyone.Equals(a.Trustee) &&
                      (a.Mask & (Delete | DeleteTree)) == (Delete | DeleteTree));

    // Whether an explicit ACE that applies to the object denies Everyone
    // Delete All Child Objects.
    public bool DeniesChildDeletion =>
        Dacl.Any(a => a.OnObject && a.Type == AccessDenied && Everyone.Equals(a.Trustee) && (a.Mask & DeleteChild) != 0);

    // Protects the object from accidental deletion, or lifts it: an explicit
    // deny of Delete and Delete Subtree to Everyone, first in the DACL. Lifting
    // it takes those rights out of the ACEs that apply to the object; an ACE
    // that children inherit keeps them for the children, in an inherit-only
    // copy, so protection set on a whole subtree stays there.
    public void SetDeletionProtection(bool protect)
    {
        RequireDacl();
        if (protect)
        {
            if (!DeniesDeletion)
            {
                Dacl.Insert(0, Denied(Delete | DeleteTree, Everyone));
            }
            return;
        }
        const int rights = Delete | DeleteTree;
        foreach (var ace in Dacl.Where(a => a.OnObject && a.Type == AccessDenied && Everyone.Equals(a.Trustee) &&
                                            (a.Mask & rights) != 0).ToList())
        {
            int index = Dacl.IndexOf(ace);
            if ((ace.Flags & (ObjectInherit | ContainerInherit)) != 0)
            {
                Dacl.Insert(index + 1, new Ace
                {
                    Type = AccessDenied, Flags = (byte)(ace.Flags | InheritOnly), Mask = ace.Mask & rights,
                    Trustee = ace.Trustee, Modified = true,
                });
            }
            ace.Mask &= ~rights;
            ace.Modified = true;
            if (ace.Mask == 0)
            {
                Dacl.Remove(ace);
            }
        }
    }

    // Denies Everyone the deletion of child objects, which a protected
    // object's parent carries.
    public void DenyChildDeletion()
    {
        RequireDacl();
        if (!DeniesChildDeletion)
        {
            Dacl.Insert(0, Denied(DeleteChild, Everyone));
        }
    }

    // Whether Everyone and the account itself are denied the change password
    // right (MS-SAMR 3.1.5.12.1.1, note 68).
    public bool DeniesPasswordChange =>
        new[] { Everyone, Self }.All(trustee => Dacl.Any(a => a.OnObject && a.Type == AccessDeniedObject && trustee.Equals(a.Trustee) &&
                                                             a.ObjectType == UserChangePassword && (a.Mask & ControlAccess) != 0));

    // Sets whether the account may change its own password: the deny or
    // allow object ACEs of the change password right for Everyone and SELF,
    // replacing their opposite, deny ACEs first.
    public void SetPasswordChangeDenied(bool denied)
    {
        RequireDacl();
        byte wanted = denied ? AccessDeniedObject : AccessAllowedObject;
        byte opposite = denied ? AccessAllowedObject : AccessDeniedObject;
        Dacl.RemoveAll(a => a.OnObject && a.Type == opposite && a.ObjectType == UserChangePassword &&
                            (Everyone.Equals(a.Trustee) || Self.Equals(a.Trustee)));
        foreach (var trustee in new[] { Self, Everyone })
        {
            if (Dacl.Any(a => a.OnObject && a.Type == wanted && a.ObjectType == UserChangePassword && trustee.Equals(a.Trustee)))
            {
                continue;
            }
            var ace = ObjectAce(wanted, ControlAccess, UserChangePassword, trustee);
            if (denied)
            {
                Dacl.Insert(0, ace);
            }
            else
            {
                int firstInherited = Dacl.FindIndex(a => a.Inherited);
                Dacl.Insert(firstInherited < 0 ? Dacl.Count : firstInherited, ace);
            }
        }
    }
}
