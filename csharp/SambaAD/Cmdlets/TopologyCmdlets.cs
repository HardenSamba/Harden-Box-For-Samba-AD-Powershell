using System;
using System.Collections.Generic;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;

namespace SambaAD.Commands;

// Get-ADDomain: the domain this controller holds, or the one -Identity names.
public sealed partial class GetADDomainCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string domain = Identity == null ? DefaultNamingContext : DomainNamed(Identity);
        WriteObject(ReadDomain(domain).ToPSObject());
    });
}

// Get-ADForest: the forest of this controller, which -Identity may name.
public sealed partial class GetADForestCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var forest = ReadForest();
        if (Identity != null)
        {
            string text = Identity.IdentityDistinguishedName ?? Identity.IdentityText;
            string root = NamingContext("rootDomainNamingContext");
            if (!SameName(text, forest.ValueOf("Name") as string) && !SameName(text, root))
            {
                throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{Identity.IdentityText}' under: '{PartitionsContainer}'.");
            }
        }
        WriteObject(forest.ToPSObject());
    });
}

// Get-ADDefaultDomainPasswordPolicy: the password and lockout settings of the
// domain root.
public sealed partial class GetADDefaultDomainPasswordPolicyCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        string domain = Identity == null ? DefaultNamingContext : DomainNamed(Identity);
        var policy = ReadAs(ADTypes.DefaultDomainPasswordPolicy, domain)
                     ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{domain}' under: '{domain}'.");
        WriteObject(policy.ToPSObject());
    });
}

// Get-ADDomainController: the controller -Server names, the one -Identity
// names, those -Filter selects, or, with -Discover, the controller -Server
// names when it offers what was asked for. The module does not use the
// domain controller locator: a stock Samba controller does not advertise the
// Web Services through it.
public sealed partial class GetADDomainControllerCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter, () =>
    {
        var controllers = ReadDomainControllers();
        switch (ParameterSetName)
        {
            case "Filter":
                string ldap = new FilterTranslator(name => new FilterTerm(name, v => LdapEscape.Value(Text(v))), ResolveVariable)
                    .Translate(Filter!);
                foreach (var controller in controllers.Where(c => ldap == "(objectClass=*)" || LdapMatcher.Matches(ldap, c.ValueOf)))
                {
                    WriteObject(controller.ToPSObject());
                }
                return;
            case "DiscoverByService":
                WriteObject(Discovered(controllers).ToPSObject());
                return;
            default:
                WriteObject((Identity == null ? Current(controllers) : Named(controllers, Identity)).ToPSObject());
                return;
        }
    });

    private ADEntity Current(List<ADEntity> controllers)
    {
        string service = NamingContext("dsServiceName");
        return controllers.FirstOrDefault(c => SameName(c.ValueOf("NTDSSettingsObjectDN") as string, service))
               ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{ControllerName.Host}' under: '{DefaultNamingContext}'.");
    }

    private ADEntity Named(List<ADEntity> controllers, ADEntity identity)
    {
        string text = identity.IdentityDistinguishedName ?? identity.IdentityText;
        var match = controllers.FirstOrDefault(c =>
            new[] { "Name", "HostName", "ServerObjectDN", "ComputerObjectDN", "NTDSSettingsObjectDN", "IPv4Address", "IPv6Address" }
                .Any(p => SameName(c.ValueOf(p) as string, text)) ||
            (identity.IdentityGuid is Guid guid && (Equals(c.ValueOf("ServerObjectGuid"), guid) || Equals(c.ValueOf("InvocationId"), guid))));
        return match ?? throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{identity.IdentityText}' under: 'CN=Sites,{ConfigurationNamingContext}'.");
    }

    // What -Discover finds without a locator: the controller -Server names,
    // provided it is of the domain and site asked for and offers each service.
    private ADEntity Discovered(List<ADEntity> controllers)
    {
        var controller = Current(controllers);
        var missing = new List<string>();
        if (DomainName != null && !SameName(DomainName, controller.ValueOf("Domain") as string) &&
            !SameName(DomainName, DefaultNamingContext))
        {
            missing.Add($"domain {DomainName}");
        }
        if (SiteName != null && !SameName(SiteName, controller.ValueOf("Site") as string) && !NextClosestSite)
        {
            missing.Add($"site {SiteName}");
        }
        if (Writable && Equals(controller.ValueOf("IsReadOnly"), true))
        {
            missing.Add("writable");
        }
        foreach (var service in Service ?? Array.Empty<ADDiscoverableService>())
        {
            bool offered = service switch
            {
                ADDiscoverableService.GlobalCatalog => Equals(controller.ValueOf("IsGlobalCatalog"), true),
                ADDiscoverableService.PrimaryDC => ((ADOperationMasterRole[])controller.ValueOf("OperationMasterRoles")!)
                                                   .Contains(ADOperationMasterRole.PDCEmulator),
                _ => true,
            };
            if (!offered)
            {
                missing.Add(service.ToString());
            }
        }
        if (missing.Count > 0)
        {
            throw new ADServerDownException(
                $"The domain controller '{ControllerName.Host}' does not meet the discovery criteria: {string.Join(", ", missing)}. " +
                "SambaAD does not search for other domain controllers; name one that does with -Server.", ControllerName.Host);
        }
        return controller;
    }

    private static string Text(object value) => value switch
    {
        bool b => b ? "TRUE" : "FALSE",
        IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}

// Get-ADTrust: the trustedDomain objects of the domain's System container.
public sealed partial class GetADTrustCommand
{
    protected override void ProcessRecord() => Guarded((object?)Identity ?? Filter ?? LDAPFilter ?? InputObject, () =>
    {
        var type = ADTypes.Trust;
        CheckProperties(type, Properties);
        string system = "CN=System," + DefaultNamingContext;
        switch (ParameterSetName)
        {
            case "Identity":
                WriteObject(Resolve(type, Identity!, system, Properties).ToPSObject());
                return;
            case "InputObject":
                object? input = InputObject is System.Management.Automation.PSObject wrapped ? wrapped.BaseObject : InputObject;
                string? dn = input is ADEntity entity ? entity.IdentityDistinguishedName ?? entity.ValueOf("DistinguishedName") as string
                                                      : input?.ToString();
                if (string.IsNullOrEmpty(dn))
                {
                    throw new ArgumentException("The input object names no domain whose trusts could be read.");
                }
                WriteEntities(Search(type, "CN=System," + ADTypes.ParentDomain(dn), ADSearchScope.Subtree, "(objectClass=*)",
                                     Properties, 256, 0));
                return;
            default:
                string filter = ParameterSetName == "Filter" ? TranslateFilter(type, Filter!) : LDAPFilter!.Trim();
                WriteEntities(Search(type, system, ADSearchScope.Subtree, filter, Properties, 256, 0));
                return;
        }
    });
}
