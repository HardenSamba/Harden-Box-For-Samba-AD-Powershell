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
// and, with Seize and only when the transfer fails, writes fSMORoleOwner. The
// handler of samba-adws up to 1.0.6 does neither: it never transfers, it
// writes fSMORoleOwner at once whatever Seize says, for the first NTDS
// Settings object of the forest rather than its own, and it answers without
// WasSeized. A rootDSE modify cannot be sent through its Put either. A role
// that would move is therefore refused, after -WhatIf and -Confirm and
// before anything is sent.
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
        var moving = new List<ADOperationMasterRole>();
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
            moving.Add(role);
        }
        if (moving.Count > 0)
        {
            if (!ShouldProcess(name, $"Move the {string.Join(", ", moving)} role"))
            {
                return;
            }
            throw new ADNotSupportedException(
                $"Moving the {string.Join(", ", moving)} role to '{name}' is not supported: the MoveADOperationMasterRole action of " +
                "samba-adws (up to 1.0.6) does not transfer a role through the rootDSE as [MS-ADCAP] 3.4.4.6 requires; it writes " +
                "fSMORoleOwner directly, ignoring Seize, for the first NTDS Settings object it finds rather than its own server. " +
                "Run 'samba-tool fsmo transfer --role=<role>' (or 'samba-tool fsmo seize') on the domain controller that is to hold it.");
        }
        if (PassThru)
        {
            WriteObject(target.ToPSObject());
        }
    });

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
