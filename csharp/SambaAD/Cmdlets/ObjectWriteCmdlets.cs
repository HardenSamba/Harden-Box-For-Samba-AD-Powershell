using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// What the New-, Set- and Remove- cmdlets share: creating an object from a
// plan, the changes made after it exists, and the Set- and Remove- flows.
public abstract partial class ADCmdlet
{
    // The bound parameters, as name and value, for the property rules.
    protected IEnumerable<KeyValuePair<string, object?>> BoundProperties() =>
        MyInvocation.BoundParameters.Select(p => new KeyValuePair<string, object?>(p.Key, p.Value));

    // The properties of a template that must be unique in the domain, which a
    // new object cannot repeat: Windows' own template examples give the new
    // object only -Name.
    private static readonly HashSet<string> TemplateIdentity = new(StringComparer.OrdinalIgnoreCase)
    {
        "SamAccountName", "sAMAccountName", "UserPrincipalName", "userPrincipalName", "DNSHostName", "dNSHostName",
        "ServicePrincipalNames", "servicePrincipalName",
    };

    // The plan of a New- cmdlet: the template's properties, then the bound
    // parameters, which win, then -OtherAttributes.
    protected WritePlan CreationPlan(ADType type, ADEntity? template, Hashtable? otherAttributes)
    {
        var plan = new WritePlan();
        if (template != null)
        {
            ApplyProperties(plan, type, InstanceProperties(template, changedOnly: false).Where(p => !TemplateIdentity.Contains(p.Key)));
        }
        ApplyProperties(plan, type, BoundProperties());
        ApplyTables(plan, null, null, otherAttributes, null);
        if (plan.ChangePasswordAtLogon == true && (plan.UacSet & 0x10000) != 0)
        {
            throw new ArgumentException("ChangePasswordAtLogon cannot be $true for an account whose PasswordNeverExpires property is $true.");
        }
        return plan;
    }

    // Takes out of a creation plan what can only be written once the object
    // exists: the descriptor edits and pwdLastSet.
    protected static WritePlan Deferred(WritePlan plan)
    {
        var later = new WritePlan
        {
            Protect = plan.Protect,
            CannotChangePassword = plan.CannotChangePassword,
            ChangePasswordAtLogon = plan.ChangePasswordAtLogon == true ? true : null,
            LeaveParent = plan.LeaveParent,
        };
        plan.Protect = null;
        plan.CannotChangePassword = null;
        plan.ChangePasswordAtLogon = null;
        return later;
    }

    // Whether a plan names a value for an attribute.
    protected static bool Names(WritePlan plan, string attribute) =>
        plan.Changes.Any(c => c.Attribute.Equals(attribute, StringComparison.OrdinalIgnoreCase) && c.Values.Count > 0);

    // Creates an object of a class under a parent from a plan, the account
    // bits starting from those given. Returns its distinguished name.
    protected string CreateObject(string relativeName, string parent, string objectClass, WritePlan plan, int accountControlBase = 0)
    {
        var attributes = new List<KeyValuePair<string, List<DirectoryValue>>>
        {
            new("objectClass", new List<DirectoryValue> { DirectoryValue.Of(objectClass) }),
        };
        foreach (var change in Resolved(plan, null, accountControlBase))
        {
            if (change.Values.Count == 0 || change.Operation == ChangeOperation.Delete)
            {
                continue;
            }
            int at = attributes.FindIndex(a => a.Key.Equals(change.Attribute, StringComparison.OrdinalIgnoreCase));
            if (at < 0)
            {
                attributes.Add(new(change.Attribute, change.Values.ToList()));
            }
            else if (change.Operation == ChangeOperation.Replace)
            {
                attributes[at] = new(attributes[at].Key, change.Values.ToList());
            }
            else
            {
                attributes[at].Value.AddRange(change.Values);
            }
        }
        return Directory(c => c.Create(relativeName, parent,
            attributes.Select(a => new KeyValuePair<string, IReadOnlyList<DirectoryValue>>(a.Key, a.Value))));
    }

    // Set-ADObject, Set-ADGroup, Set-ADOrganizationalUnit, Set-ADUser and
    // Set-ADComputer: the named parameters, then the -Remove, -Add, -Replace
    // and -Clear tables, or the properties of -Instance changed since it was
    // read, written to the object in one pass. A check given sees the plan
    // before anything is written.
    protected void SetObject(ADType type, ADEntity? identity, ADEntity? instance, string? partition, Hashtable? add,
                             Hashtable? remove, Hashtable? replace, string[]? clear, bool passThru,
                             Action<string, WritePlan>? check = null)
    {
        var plan = new WritePlan();
        string dn;
        if (instance != null)
        {
            dn = instance.IdentityDistinguishedName ?? throw new ArgumentException(
                "The Instance parameter takes an object read by a Get- cmdlet of this module.");
            ApplyProperties(plan, type, InstanceProperties(instance, changedOnly: true));
        }
        else
        {
            dn = DistinguishedNameOf(type, identity!, partition);
        }
        ApplyProperties(plan, type, BoundProperties());
        ApplyTables(plan, remove, add, replace, clear);
        check?.Invoke(dn, plan);
        if (!ShouldProcess(dn, "Set"))
        {
            return;
        }
        if (!plan.IsEmpty)
        {
            Apply(dn, plan);
        }
        if (passThru)
        {
            PassThruAs(type, dn);
        }
    }

    // Remove-ADObject, Remove-ADUser, Remove-ADGroup, Remove-ADComputer and
    // Remove-ADOrganizationalUnit without -Recursive. The delete carries the
    // controls the reads of the cmdlet carry, so with Remove-ADObject
    // -IncludeDeletedObjects a deleted object is found and deleted.
    protected void RemoveObject(ADType type, ADEntity identity, string? partition, bool recursive)
    {
        string dn = DistinguishedNameOf(type, identity, partition);
        if (type == ADTypes.Object)
        {
            RefuseProtectedServicesObject(dn);
        }
        if (ShouldProcess(dn, "Remove"))
        {
            Directory(c => { c.Delete(dn, recursive, ReadControls); return 0; });
        }
    }

    // The attribute a class names its objects by, as its classSchema object
    // gives it (rDNAttID): CN for most, OU for organizational units.
    protected string NamingAttributeOf(string objectClass)
    {
        string schema = NamingContext("schemaNamingContext");
        var found = Find(schema, Transport.SearchScope.OneLevel,
            $"(&(objectClass=classSchema)(lDAPDisplayName={LdapEscape.Value(objectClass)}))", new[] { "rDNAttID" }).FirstOrDefault();
        if (found == null)
        {
            throw new ArgumentException($"The object class '{objectClass}' is not defined in the schema.");
        }
        string naming = found.FirstString("rDNAttID") ?? "cn";
        if (naming.Length > 0 && char.IsDigit(naming[0]))
        {
            naming = Find(schema, Transport.SearchScope.OneLevel, $"(&(objectClass=attributeSchema)(attributeID={naming}))",
                          new[] { "lDAPDisplayName" }).FirstOrDefault()?.FirstString("lDAPDisplayName") ?? "cn";
        }
        return naming.Length <= 2 ? naming.ToUpperInvariant() : naming;
    }
}

// New-ADUser: the account is created disabled, its password set, then the
// account enabled when asked and a password or PasswordNotRequired allows it,
// as the Windows cmdlet does.
public sealed partial class NewADUserCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.User, Instance, OtherAttributes);
        bool enable = (plan.UacClear & 0x2) != 0;
        bool askedToEnable = Bound("Enabled") && Enabled == true;
        bool noPassword = (plan.UacSet & 0x20) != 0;
        plan.SetBit(0x2, true);
        var later = Deferred(plan);
        string parent = Path ?? WellKnownContainer(UsersContainerGuid);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, Type ?? "user", plan, 0x200);
        bool passwordSet = false;
        if (AccountPassword != null)
        {
            string password = Plain(AccountPassword);
            Directory(c => { c.SetPassword(dn, DefaultNamingContext, password); return 0; });
            passwordSet = true;
        }
        if (enable && !passwordSet && !noPassword)
        {
            // A user is enabled only with a password, or without one when it
            // needs none. Asked for by -Enabled, it is the error a Windows
            // controller gives; taken from a template, the user stays disabled.
            Apply(dn, later);
            if (askedToEnable)
            {
                throw new ADPasswordComplexityException(
                    "The password does not meet the length, complexity, or history requirement of the domain.", null, null)
                { IsServerError = true };
            }
            enable = false;
        }
        if (enable)
        {
            later.SetBit(0x2, false);
        }
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.User, dn);
        }
    });
}

// New-ADComputer: created disabled, given its password or a random one, then
// enabled unless -Enabled $false, as the Windows cmdlet does.
public sealed partial class NewADComputerCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.Computer, Instance, OtherAttributes);
        bool enable = (plan.UacSet & 0x2) == 0;
        plan.SetBit(0x2, true);
        if (!Names(plan, "sAMAccountName"))
        {
            plan.Replace("sAMAccountName", new[] { DirectoryValue.Of(Name + "$") });
        }
        var later = Deferred(plan);
        string parent = Path ?? WellKnownContainer(ComputersContainerGuid);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "computer", plan, 0x1000);
        string password = AccountPassword != null ? Plain(AccountPassword) : RandomPassword();
        Directory(c => { c.SetPassword(dn, DefaultNamingContext, password); return 0; });
        if (enable)
        {
            later.SetBit(0x2, false);
        }
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.Computer, dn);
        }
    });
}

// New-ADGroup: a security group unless -GroupCategory says otherwise, its
// pre-Windows 2000 name its name unless -SamAccountName gives one.
public sealed partial class NewADGroupCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.Group, Instance, OtherAttributes);
        if (!Names(plan, "sAMAccountName"))
        {
            plan.Replace("sAMAccountName", new[] { DirectoryValue.Of(Name!) });
        }
        var later = Deferred(plan);
        string parent = Path ?? WellKnownContainer(UsersContainerGuid);
        string rdn = "CN=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn;
        try
        {
            dn = CreateObject(rdn, parent, "group", plan);
        }
        catch (ADIdentityAlreadyExistsException exists) when (exists.ErrorCode == 1316)
        {
            throw new ADIdentityAlreadyExistsException("The specified group already exists", 1318, exists.ServerErrorMessage, exists)
            { IsServerError = true };
        }
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.Group, dn);
        }
    });
}

// New-ADOrganizationalUnit: protected from accidental deletion unless
// -ProtectedFromAccidentalDeletion $false, under the domain by default.
public sealed partial class NewADOrganizationalUnitCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.OrganizationalUnit, Instance, OtherAttributes);
        plan.Protect ??= true;
        var later = Deferred(plan);
        string parent = Path ?? DefaultNamingContext;
        string rdn = "OU=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, "organizationalUnit", plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.OrganizationalUnit, dn);
        }
    });
}

// New-ADObject: an object of any class, named by the class's naming
// attribute, under the domain by default.
public sealed partial class NewADObjectCommand
{
    protected override void ProcessRecord() => Guarded(Name, () =>
    {
        var plan = CreationPlan(ADTypes.Object, Instance, OtherAttributes);
        var later = Deferred(plan);
        string parent = Path ?? DefaultNamingContext;
        string rdn = NamingAttributeOf(Type!) + "=" + EscapeRdn(Name!);
        if (!ShouldProcess(rdn + "," + parent, "New"))
        {
            return;
        }
        string dn = CreateObject(rdn, parent, Type!, plan);
        Apply(dn, later);
        if (PassThru)
        {
            PassThruAs(ADTypes.Object, dn);
        }
    });
}

public sealed partial class SetADUserCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.User, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class SetADComputerCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.Computer, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class SetADGroupCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.Group, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class SetADOrganizationalUnitCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.OrganizationalUnit, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class SetADObjectCommand
{
    protected override void ProcessRecord() => Guarded(Identity ?? Instance, () =>
        SetObject(ADTypes.Object, Identity, Instance, Partition, Add, Remove, Replace, Clear, PassThru));
}

public sealed partial class RemoveADUserCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () => RemoveObject(ADTypes.User, Identity!, Partition, false));
}

public sealed partial class RemoveADComputerCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () => RemoveObject(ADTypes.Computer, Identity!, Partition, false));
}

public sealed partial class RemoveADGroupCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () => RemoveObject(ADTypes.Group, Identity!, Partition, false));
}

// Remove-ADOrganizationalUnit: with -Recursive, the OU and everything under
// it in one tree delete, after the confirmation the Windows cmdlet asks.
public sealed partial class RemoveADOrganizationalUnitCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        if (!Recursive)
        {
            RemoveObject(ADTypes.OrganizationalUnit, Identity!, Partition, false);
            return;
        }
        string dn = DistinguishedNameOf(ADTypes.OrganizationalUnit, Identity!, Partition);
        if (ShouldProcess($"Performing recursive remove on Target: '{dn}'.",
                          "Are you sure you want to remove the item and all its children?", "Confirm"))
        {
            Directory(c => { c.Delete(dn, true); return 0; });
        }
    });
}

// Remove-ADObject: with -Recursive, the object and everything under it. With
// -IncludeDeletedObjects, which empties the Recycle Bin, the reads and the
// Delete carry the Show Deleted and Show Deactivated Links controls, so a
// deleted object is found and deleted: once the Recycle Bin is enabled, the
// directory recycles it. samba-adws forwards the controls of a Delete after
// 1.0.7; one before applies only tree delete, and does not find the object.
public sealed partial class RemoveADObjectCommand
{
    protected override IReadOnlyCollection<string>? ReadControls => IncludeDeletedObjects ? DeletedObjectControls : null;

    protected override void ProcessRecord() =>
        Guarded(Identity, () => RemoveObject(ADTypes.Object, Identity!, Partition, Recursive));
}

// Rename-ADObject: a new relative name under the same parent; the account
// name and the display name stay as they are.
public sealed partial class RenameADObjectCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string dn = DistinguishedNameOf(ADTypes.Object, Identity!, Partition);
        string first = DirectoryClient.FirstRdn(dn);
        string rdn = first.Substring(0, first.IndexOf('=')).Trim() + "=" + EscapeRdn(NewName!);
        if (!ShouldProcess(dn, "Rename"))
        {
            return;
        }
        string renamed = Directory(c => c.Rename(dn, rdn, null));
        if (PassThru)
        {
            PassThruAs(ADTypes.Object, renamed);
        }
    });
}

// Move-ADObject: the object under a new parent of the same domain, given by
// distinguished name or GUID.
public sealed partial class MoveADObjectCommand
{
    protected override void ProcessRecord()
    {
        if (TargetServer != null && !SameController(TargetServer))
        {
            NotSupported("Move-ADObject -TargetServer moves an object to another domain, which needs the cross-domain move " +
                         "control that samba-adws does not forward.");
            return;
        }
        Guarded(Identity, () =>
        {
            string dn = DistinguishedNameOf(ADTypes.Object, Identity!, Partition);
            string target = DistinguishedNameOf(ADTypes.Object, new ADEntity(TargetPath!), Partition);
            if (!ShouldProcess(dn, "Move"))
            {
                return;
            }
            string moved = Directory(c => c.Rename(dn, null, target));
            if (PassThru)
            {
                PassThruAs(ADTypes.Object, moved);
            }
        });
    }

    private bool SameController(string server)
    {
        string host = server.Split(':')[0];
        return host.Equals(ControllerName.Host, StringComparison.OrdinalIgnoreCase) ||
               ControllerName.Host.StartsWith(host + ".", StringComparison.OrdinalIgnoreCase);
    }
}
