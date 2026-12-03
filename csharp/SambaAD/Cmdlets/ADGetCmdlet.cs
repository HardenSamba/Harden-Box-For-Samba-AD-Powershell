using System;
using System.Collections.Generic;
using System.Linq;
using System.Management.Automation;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// The Get-AD* cmdlets of one object type: the Identity, Filter and LDAPFilter
// parameter sets of the Windows module, -Properties, paging, -SearchBase,
// -SearchScope and -Partition, and the objects of the type they read.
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

    [Parameter(ParameterSetName = IdentitySet)]
    [ValidateNotNullOrEmpty]
    public string? Partition { get; set; }

    // The object type this cmdlet reads.
    protected abstract ADType Type { get; }

    // The -Identity given, which each cmdlet types as the Windows module does.
    protected abstract ADEntity? IdentityValue { get; }

    protected override void ProcessRecord()
    {
        Guarded(ParameterSetName == IdentitySet ? IdentityValue : (object?)Filter ?? LDAPFilter, () =>
        {
            if (ParameterSetName == IdentitySet)
            {
                WriteObject(Resolve(IdentityValue!).ToPSObject());
                return;
            }
            string filter = ParameterSetName == FilterSet ? TranslateFilter(Filter!) : LDAPFilter!.Trim();
            foreach (var entity in Find(filter))
            {
                WriteObject(entity.ToPSObject());
            }
        });
    }

    private bool WantsAll => Properties?.Any(p => p.Trim() == "*") == true;

    // The LDAP attributes a search asks for: those behind the default set,
    // behind each property asked for, and objectClass.
    protected List<string> AttributesToFetch()
    {
        var names = new List<string> { "objectClass", "objectGUID" };
        foreach (var property in Type.Defaults)
        {
            names.AddRange(property.Attributes);
        }
        foreach (string requested in Properties ?? Array.Empty<string>())
        {
            var property = Type.Property(requested.Trim());
            if (property != null)
            {
                names.AddRange(property.Attributes);
            }
            else if (requested.Trim() != "*")
            {
                names.Add(requested.Trim());
            }
        }
        return names.Where(n => !n.Equals("distinguishedName", StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private IEnumerable<ADEntity> Find(string ldapFilter)
    {
        string searchBase = SearchBase ?? Directory(c => c.NamingContext("defaultNamingContext"));
        string filter = Type.ClassFilter == "(objectClass=*)" ? ldapFilter : $"(&{Type.ClassFilter}{ldapFilter})";
        int sizeLimit = ResultSetSize ?? 0;
        var attributes = AttributesToFetch();
        var entries = Directory(c => c.Search(searchBase, (SearchScope)(int)SearchScope, filter, attributes, ResultPageSize, sizeLimit).ToList());
        foreach (var entry in entries)
        {
            yield return Build(entry);
        }
    }

    private ADEntity Build(DirectoryEntry entry)
    {
        var source = WantsAll ? Directory(c => c.GetWhole(entry.DistinguishedName)) : entry;
        return ADEntity.Read(source, Type, Properties?.Select(p => p.Trim()).ToList() ?? new List<string>(),
                             WantsAll, ControllerName.Host);
    }

    // Finds the one object of this type an identity names, in the partition
    // given or the domain, as on Windows: a distinguished name by a base read,
    // a GUID or a SID by a search, and an account name by a search of
    // sAMAccountName where the type has one.
    protected ADEntity Resolve(ADEntity identity)
    {
        string partition = Partition ?? Directory(c => c.NamingContext("defaultNamingContext"));
        string filter;
        string searchBase = partition;
        Transport.SearchScope scope = Transport.SearchScope.Subtree;
        if (identity.IdentityDistinguishedName != null)
        {
            filter = Type.ClassFilter;
            searchBase = identity.IdentityDistinguishedName;
            scope = Transport.SearchScope.Base;
        }
        else if (identity.IdentityGuid is Guid guid)
        {
            filter = $"(&{Type.ClassFilter}(objectGUID={LdapEscape.Bytes(guid.ToByteArray())}))";
        }
        else if (identity.IdentitySid != null && Type.AcceptsSid)
        {
            filter = $"(&{Type.ClassFilter}(objectSid={identity.IdentitySid.Value}))";
        }
        else if (Type.AcceptsAccountName)
        {
            string name = LdapEscape.Value(identity.IdentityText);
            string names = Type == ADTypes.Computer && !identity.IdentityText.EndsWith("$", StringComparison.Ordinal)
                ? $"(|(sAMAccountName={name})(sAMAccountName={name}$))"
                : $"(sAMAccountName={name})";
            filter = $"(&{Type.ClassFilter}{names})";
        }
        else
        {
            filter = $"(&{Type.ClassFilter}({Type.NameAttribute}={LdapEscape.Value(identity.IdentityText)}))";
        }
        List<DirectoryEntry> found;
        try
        {
            found = Directory(c => c.Search(searchBase, scope, filter, AttributesToFetch(), 2, 2).ToList());
        }
        catch (ADIdentityNotFoundException)
        {
            found = new List<DirectoryEntry>();
        }
        if (found.Count == 0)
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: '{partition}'.");
        }
        if (found.Count > 1)
        {
            throw new ADMultipleMatchingIdentitiesException($"Multiple objects were found with identity: '{identity.IdentityText}' under: '{partition}'.");
        }
        return Build(found[0]);
    }

    // Translates -Filter, mapping the Windows property names of this type to
    // the attributes behind them and reading $variables from the caller.
    protected string TranslateFilter(string expression)
    {
        var translator = new FilterTranslator(FilterTerms.For(Type), ResolveVariable);
        return translator.Translate(expression);
    }

    private object? ResolveVariable(string reference)
    {
        string path = reference.TrimStart('$');
        string[] parts = path.Split('.');
        object? value = SessionState.PSVariable.GetValue(parts[0]);
        foreach (string member in parts.Skip(1))
        {
            if (value == null) break;
            value = PSObject.AsPSObject(value).Properties[member]?.Value;
        }
        return value is PSObject wrapped ? wrapped.BaseObject : value;
    }
}
