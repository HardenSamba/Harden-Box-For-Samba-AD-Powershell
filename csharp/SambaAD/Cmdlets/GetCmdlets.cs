using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;

namespace SambaAD.Commands;

// Get-ADObject -IncludeDeletedObjects reads deleted objects and deactivated
// links: every read carries the Show Deleted and Show Deactivated Links
// controls, as the Windows cmdlet sends them, and every object carries the
// Deleted property, as in the Windows cmdlet's output. A recycled object stays
// hidden, as on Windows. A samba-adws that does not apply the controls of a
// Get and a Pull answers without the deleted objects.
public sealed partial class GetADObjectCommand
{
    protected override IReadOnlyCollection<string>? ReadControls => IncludeDeletedObjects ? DeletedObjectControls : null;

    protected override void BeginProcessing()
    {
        var asked = Properties ?? Array.Empty<string>();
        if (IncludeDeletedObjects && !asked.Any(p => p.Trim() == "*" || p.Trim().Equals("Deleted", StringComparison.OrdinalIgnoreCase)))
        {
            Properties = asked.Append("Deleted").ToArray();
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
