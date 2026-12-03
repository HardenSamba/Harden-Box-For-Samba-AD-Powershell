using System;
using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;

namespace SambaAD.Commands;

// Get-ADUser: one user by identity, or the users a filter matches.
[Cmdlet(VerbsCommon.Get, "ADUser", DefaultParameterSetName = FilterSet)]
[OutputType("SambaAD.Management.ADUser")]
public sealed class GetADUserCommand : ADGetCmdlet
{
    protected override ADType Type => ADTypes.User;
}

// Get-ADComputer: one computer by identity, or the computers a filter matches.
[Cmdlet(VerbsCommon.Get, "ADComputer", DefaultParameterSetName = FilterSet)]
[OutputType("SambaAD.Management.ADComputer")]
public sealed class GetADComputerCommand : ADGetCmdlet
{
    protected override ADType Type => ADTypes.Computer;
}

// Get-ADGroup: one group by identity, or the groups a filter matches.
[Cmdlet(VerbsCommon.Get, "ADGroup", DefaultParameterSetName = FilterSet)]
[OutputType("SambaAD.Management.ADGroup")]
public sealed class GetADGroupCommand : ADGetCmdlet
{
    protected override ADType Type => ADTypes.Group;
}

// Get-ADOrganizationalUnit: one OU by identity, or the OUs a filter matches.
[Cmdlet(VerbsCommon.Get, "ADOrganizationalUnit", DefaultParameterSetName = FilterSet)]
[OutputType("SambaAD.Management.ADOrganizationalUnit")]
public sealed class GetADOrganizationalUnitCommand : ADGetCmdlet
{
    protected override ADType Type => ADTypes.OrganizationalUnit;
}

// Get-ADObject: any object by distinguished name or GUID, or the objects a
// filter matches. Deleted objects need a Web Services server that honours the
// show-deleted control, which this one does not yet.
[Cmdlet(VerbsCommon.Get, "ADObject", DefaultParameterSetName = FilterSet)]
[OutputType("SambaAD.Management.ADObject")]
public sealed class GetADObjectCommand : ADGetCmdlet
{
    [Parameter]
    public SwitchParameter IncludeDeletedObjects { get; set; }

    protected override ADType Type => ADTypes.Object;

    protected override void BeginProcessing()
    {
        if (IncludeDeletedObjects)
        {
            ThrowTerminatingError(RecordFor(new ADNotSupportedException(
                "-IncludeDeletedObjects needs the show-deleted control, which the Web Services of this domain controller do not honour yet."),
                IncludeDeletedObjects));
        }
        base.BeginProcessing();
    }
}

// Get-ADRootDSE: the RootDSE of the controller, every attribute it publishes,
// times and numbers typed as on Windows.
[Cmdlet(VerbsCommon.Get, "ADRootDSE")]
[OutputType("SambaAD.Management.ADRootDSE")]
public sealed class GetADRootDSECommand : ADCmdlet
{
    [Parameter]
    [Alias("Property")]
    [ValidateNotNullOrEmpty]
    public string[]? Properties { get; set; }

    protected override void ProcessRecord()
    {
        Guarded(null, () =>
        {
            var entry = Directory(c => c.RootDse());
            var shown = new PSObject();
            shown.TypeNames.Insert(0, "Microsoft.ActiveDirectory.Management.ADRootDSE");
            shown.TypeNames.Insert(0, "SambaAD.Management.ADRootDSE");
            foreach (var attribute in entry.Attributes.Values.OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
            {
                var values = ValueCodec.DecodeAll(attribute);
                object? value = values.Count == 1 && !MultiValued(attribute.Name) ? values[0] : values.ToArray();
                shown.Properties.Add(new PSNoteProperty(attribute.Name, value));
            }
            WriteObject(shown);
        });
    }

    private static bool MultiValued(string name) => name is "namingContexts" or "supportedControl" or
        "supportedLDAPVersion" or "supportedLDAPPolicies" or "supportedSASLMechanisms" or "supportedCapabilities";
}
