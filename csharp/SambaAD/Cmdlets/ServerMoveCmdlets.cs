using System;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Transport;

namespace SambaAD.Commands;

// Move-ADDirectoryServer: the server object of a directory server moved to
// the Servers container of another site, with its NTDS Settings object and
// connections under it. Nothing is written when it already lies there. No
// samba-tool command moves a server between sites.
public sealed partial class MoveADDirectoryServerCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var server = ServerEntryOf(Identity!, new[] { "name" });
        string site = DistinguishedNameOf(ADTypes.ReplicationSite, Site!, null);
        string target = "CN=Servers," + site;
        if (SameName(ParentOf(server.DistinguishedName), target))
        {
            WriteVerbose($"The server '{server.DistinguishedName}' already lies in the site '{site}'.");
            return;
        }
        if (ReadEntry(target, new[] { "objectClass" }) == null)
        {
            throw new ADIdentityNotFoundException($"The site '{site}' has no Servers container to move the server into.");
        }
        if (ShouldProcess(server.DistinguishedName, "Move"))
        {
            Directory(c => c.Rename(server.DistinguishedName, null, target));
        }
    });
}

// Move-ADDirectoryServerOperationMasterRole. The roles are checked as
// "samba-tool fsmo transfer" and "samba-tool fsmo seize" check them: the
// object that carries a role must exist; a role the target already holds is
// left as it is; a role no domain controller holds cannot be transferred,
// only seized (-Force). A read-only domain controller holds no role
// ([MS-ADCAP] 3.4.4.6).
//
// The Windows module moves a role with the MoveADOperationMasterRole custom
// action of [MS-ADCAP] 3.4.4.6, sent to the Web Services of the domain
// controller that is to hold it: the server transfers the role through the
// rootDSE operation of [MS-ADTS] 3.1.1.3.3 (becomeRidMaster, becomePdc, ...)
// and, with Seize and only when the transfer fails, writes fSMORoleOwner.
// samba-adws up to 1.0.6 cannot transfer: its Put takes the object reference
// as a distinguished name, so no rootDSE modify reaches the directory, and
// its MoveADOperationMasterRole handler writes fSMORoleOwner at once,
// whatever Seize says, for the first NTDS Settings object of the forest
// rather than its own. That action is therefore not used.
//
// Without -Force, a role that would move is refused, before anything is
// sent. With -Force, a role is seized as "samba-tool fsmo seize --force"
// seizes it: fSMORoleOwner of the role's object is replaced with the NTDS
// Settings object of the target, written through the Web Services of the
// target itself, as samba-tool writes it on the controller that is to hold
// the role; the value is then read back there. Windows tries a transfer
// first; this cannot, and warns when another controller holds the role. A
// RID master is seized only by a controller that has its RID set already:
// samba-tool makes a missing one (create_own_rid_set), which no ADWS
// operation can.
public sealed partial class MoveADDirectoryServerOperationMasterRoleCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var target = ControllerNamed(ReadDomainControllers(), Identity!);
        string name = target.ValueOf("HostName") as string ?? target.ValueOf("Name") as string ?? Identity!.ToString();
        string agent = target.ValueOf("NTDSSettingsObjectDN") as string ?? "";
        if (target.ValueOf("IsReadOnly") is true)
        {
            throw new ArgumentException($"The read-only domain controller '{name}' cannot hold an operations master role.");
        }
        var moving = new List<(ADOperationMasterRole Role, string Object, string? Owner)>();
        foreach (var role in (OperationMasterRole ?? Array.Empty<ADOperationMasterRole>()).Distinct())
        {
            string roleDn = RoleObjectOf(role);
            var holder = ReadEntry(roleDn, new[] { "fSMORoleOwner" })
                         ?? throw new ADException($"The '{role}' role is not present in this domain: its object '{roleDn}' was not found, " +
                                                  "which samba-tool fsmo refuses.");
            string? owner = holder.FirstString("fSMORoleOwner");
            if (SameName(owner, agent))
            {
                WriteVerbose($"The domain controller '{name}' already holds the {role} role.");
                continue;
            }
            if (string.IsNullOrEmpty(owner) && !Force)
            {
                throw new ADException($"Cannot transfer the {role} role: no domain controller holds it. It can only be seized, " +
                                      "with -Force, as samba-tool fsmo transfer advises.");
            }
            moving.Add((role, roleDn, string.IsNullOrEmpty(owner) ? null : owner));
        }
        if (moving.Count > 0 && !Force)
        {
            throw new ADNotSupportedException(
                $"Transferring the {string.Join(", ", moving.Select(m => m.Role))} role to '{name}' is not supported: a transfer is the " +
                "rootDSE operation of [MS-ADTS] 3.1.1.3.3 (becomeRidMaster, becomePdc, ...) on the controller that is to hold the role, " +
                "which the Web Services of samba-adws (up to 1.0.6) cannot send, and its MoveADOperationMasterRole action writes " +
                "fSMORoleOwner for the first NTDS Settings object it finds rather than its own server. Run 'samba-tool fsmo transfer " +
                "--role=<role>' on that controller, or seize the role with -Force when its holder is gone.");
        }
        if (moving.Any(m => m.Role == ADOperationMasterRole.RIDMaster))
        {
            CheckRidSet(target, name);
        }
        string host = target.ValueOf("HostName") as string ?? name;
        foreach (var (role, roleDn, owner) in moving)
        {
            if (!ShouldProcess(name, $"Seize the {role} role"))
            {
                continue;
            }
            if (owner != null)
            {
                WriteWarning($"The {role} role is seized from '{owner}' without a transfer being tried first, as " +
                             "'samba-tool fsmo seize --force' does: the Web Services of samba-adws cannot transfer a role. " +
                             "Should that controller come back, it must not keep acting as the role's holder.");
            }
            var seized = new[] { new AttributeChange("fSMORoleOwner", ChangeOperation.Replace, new[] { DirectoryValue.Of(agent) }) };
            string? written = DirectoryOn(host, c =>
            {
                c.Modify(roleDn, seized);
                return c.Search(roleDn, SearchScope.Base, "(objectClass=*)", new[] { "fSMORoleOwner" }, 1, 1)
                        .FirstOrDefault()?.FirstString("fSMORoleOwner");
            });
            if (!SameName(written, agent))
            {
                throw new ADException($"The {role} role was written to '{agent}' through '{host}', but its object '{roleDn}' " +
                                      $"names '{written}' as its holder.");
            }
            WriteVerbose($"The {role} role was seized by '{name}'.");
        }
        if (PassThru)
        {
            WriteObject(ControllerNamed(ReadDomainControllers(), Identity!).ToPSObject());
        }
    });

    // A controller that is to seize the RID master role must have its RID
    // set: samba-tool fsmo seize makes a missing one with create_own_rid_set,
    // which allocates a pool and has no ADWS operation.
    private void CheckRidSet(ADEntity target, string name)
    {
        if (target.ValueOf("ComputerObjectDN") is not string computer ||
            ReadEntry(computer, new[] { "rIDSetReferences" })?.FirstString("rIDSetReferences") is not string ridSet ||
            ReadEntry(ridSet, new[] { "objectClass" }) == null)
        {
            throw new ADNotSupportedException(
                $"The domain controller '{name}' has no RID set, which the RID master needs. 'samba-tool fsmo seize --role=rid' " +
                "makes it on that controller; no operation of the Web Services can.");
        }
    }

    // The object that carries a role: the domain for the PDC emulator, the
    // RID Manager$ and Infrastructure objects of the domain, the schema, and
    // the partitions container for the domain naming master.
    private string RoleObjectOf(ADOperationMasterRole role)
    {
        string domain = DefaultNamingContext;
        return role switch
        {
            ADOperationMasterRole.PDCEmulator => domain,
            ADOperationMasterRole.RIDMaster => "CN=RID Manager$,CN=System," + domain,
            ADOperationMasterRole.InfrastructureMaster => "CN=Infrastructure," + domain,
            ADOperationMasterRole.SchemaMaster => NamingContext("schemaNamingContext"),
            ADOperationMasterRole.DomainNamingMaster => PartitionsContainer,
            _ => throw new ArgumentException($"'{role}' is not an operations master role."),
        };
    }
}
