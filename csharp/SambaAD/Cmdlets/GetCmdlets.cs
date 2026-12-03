using System;
using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;

namespace SambaAD.Commands;

// Get-ADObject reads deleted objects only through the show-deleted control,
// which the Web Services of the controller do not honour yet.
public sealed partial class GetADObjectCommand
{
    protected override void BeginProcessing()
    {
        if (IncludeDeletedObjects)
        {
            NotSupported("-IncludeDeletedObjects needs the show-deleted control, which the Web Services of this domain controller do not honour yet.");
        }
        base.BeginProcessing();
    }
}

// Get-ADRootDSE: the RootDSE of the controller, every attribute it publishes,
// times and numbers typed as on Windows.
public abstract class ADRootDseCmdlet : ADCmdlet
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
