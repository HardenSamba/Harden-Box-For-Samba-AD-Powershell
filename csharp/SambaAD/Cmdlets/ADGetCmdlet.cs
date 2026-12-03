using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;

namespace SambaAD.Commands;

// The Get-AD* cmdlets of one object type: the Identity, Filter and LDAPFilter
// parameter sets of the Windows module, -Properties, paging, -SearchBase,
// -SearchScope, and the objects of the type they read.
public abstract class ADGetCmdlet : ADCmdlet
{
    protected const string IdentitySet = "Identity";
    protected const string FilterSet = "Filter";
    protected const string LdapFilterSet = "LdapFilter";

    [Parameter(Mandatory = true, ParameterSetName = FilterSet)]
    [ValidateNotNullOrEmpty]
    public string? Filter { get; set; }

    [Parameter(Mandatory = true, ParameterSetName = LdapFilterSet)]
    [ValidateNotNullOrEmpty]
    public string? LDAPFilter { get; set; }

    [Parameter]
    [Alias("Property")]
    [ValidateNotNullOrEmpty]
    public string[]? Properties { get; set; }

    [Parameter(ParameterSetName = FilterSet)]
    [Parameter(ParameterSetName = LdapFilterSet)]
    [ValidateRange(0, int.MaxValue)]
    public int ResultPageSize { get; set; } = 256;

    [Parameter(ParameterSetName = FilterSet)]
    [Parameter(ParameterSetName = LdapFilterSet)]
    public int? ResultSetSize { get; set; }

    [Parameter(ParameterSetName = FilterSet)]
    [Parameter(ParameterSetName = LdapFilterSet)]
    [ValidateNotNull]
    public string? SearchBase { get; set; }

    [Parameter(ParameterSetName = FilterSet)]
    [Parameter(ParameterSetName = LdapFilterSet)]
    public ADSearchScope SearchScope { get; set; } = ADSearchScope.Subtree;

    // The object type this cmdlet reads.
    protected abstract ADType Type { get; }

    // The -Identity given, which each cmdlet types as the Windows module does.
    protected abstract ADEntity? IdentityValue { get; }

    // The -Partition given, for the cmdlets whose Windows version takes it.
    protected virtual string? PartitionValue => null;

    protected override void ProcessRecord()
    {
        Guarded(ParameterSetName == IdentitySet ? IdentityValue : (object?)Filter ?? LDAPFilter, () =>
        {
            CheckProperties(Type, Properties);
            if (ParameterSetName == IdentitySet)
            {
                WriteObject(Resolve(Type, IdentityValue!, PartitionValue, Properties).ToPSObject());
                return;
            }
            string filter = ParameterSetName == FilterSet ? TranslateFilter(Type, Filter!) : LDAPFilter!.Trim();
            WriteEntities(Search(Type, SearchBase ?? DefaultBase(Type), SearchScope, filter, Properties,
                                 ResultPageSize, ResultSetSize ?? 0));
        });
    }
}
