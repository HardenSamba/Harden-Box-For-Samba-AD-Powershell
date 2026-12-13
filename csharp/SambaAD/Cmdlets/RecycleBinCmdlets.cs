using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SambaAD.Data;
using SambaAD.Management;
using SambaAD.Query;
using SambaAD.Transport;

namespace SambaAD.Commands;

// What Enable- and Disable-ADOptionalFeature share: the feature an identity
// names, the scope a -Scope and -Target name, and the checks of MS-ADTS
// 3.1.1.9 made before anything is sent.
public abstract partial class ADCmdlet
{
    // The optional feature an identity names, with the attributes the checks
    // read: by distinguished name, by name, or by GUID, which may be the
    // object's objectGUID or the feature's msDS-OptionalFeatureGUID, as the
    // Windows cmdlets take either.
    protected DirectoryEntry OptionalFeatureEntry(ADEntity identity)
    {
        var type = ADTypes.OptionalFeature;
        var attributes = new[]
        {
            "objectClass", "objectGUID", "name", "msDS-OptionalFeatureGUID", "msDS-OptionalFeatureFlags",
            "msDS-RequiredForestBehaviorVersion", "msDS-RequiredDomainBehaviorVersion", "msDS-EnabledFeatureBL",
        };
        if (identity.IdentityDistinguishedName == null && identity.IdentityGuid is Guid guid)
        {
            string bytes = LdapEscape.Bytes(guid.ToByteArray());
            string filter = $"(&{type.ClassFilter}(|(objectGUID={bytes})(msDS-OptionalFeatureGUID={bytes})))";
            var found = Find(DefaultBase(type), SearchScope.Subtree, filter, attributes);
            return found.Count switch
            {
                1 => found[0],
                0 => throw new ADIdentityNotFoundException(
                    $"Cannot find an object with identity: '{identity.IdentityText}' under: '{DefaultBase(type)}'."),
                _ => throw new ADMultipleMatchingIdentitiesException(
                    $"Multiple objects were found with identity: '{identity.IdentityText}' under: '{DefaultBase(type)}'."),
            };
        }
        return ResolveEntry(type, identity, null, attributes);
    }

    // The name of a feature, for messages.
    protected static string FeatureName(DirectoryEntry feature) =>
        feature.FirstString("name") ?? ADTypes.RdnValue(feature.DistinguishedName);

    // The feature's msDS-OptionalFeatureGUID, which the custom action names it by.
    protected static Guid FeatureGuid(DirectoryEntry feature) =>
        feature.ValuesOf("msDS-OptionalFeatureGUID").FirstOrDefault() is byte[] raw && raw.Length == 16
            ? new Guid(raw)
            : throw new ADException($"The optional feature '{feature.DistinguishedName}' has no msDS-OptionalFeatureGUID.");

    // The distinguished name of the scope -Scope and -Target name: the
    // partitions container for the forest, MS-ADTS 3.1.1.9, which -Target
    // names by the DNS or NetBIOS name of the forest root domain or by its
    // distinguished name; the naming context of a domain this controller
    // holds, named as Get-ADDomain -Identity takes it. The feature must apply
    // to that scope, as msDS-OptionalFeatureFlags says: 1 for the forest, 2
    // for a domain.
    protected string FeatureScope(DirectoryEntry feature, ADOptionalFeatureScope scope, ADEntity target)
    {
        int flags = int.TryParse(feature.FirstString("msDS-OptionalFeatureFlags"), out int parsed) ? parsed : 0;
        int needed = scope switch
        {
            ADOptionalFeatureScope.ForestOrConfigurationSet => 0x1,
            ADOptionalFeatureScope.Domain => 0x2,
            _ => throw new ArgumentException($"'{scope}' is not a scope an optional feature applies to: use ForestOrConfigurationSet or Domain."),
        };
        if ((flags & needed) == 0)
        {
            string applies = (flags & 0x3) switch
            {
                0x1 => "the forest only (ForestOrConfigurationSet)",
                0x2 => "a domain only (Domain)",
                _ => "neither a forest nor a domain",
            };
            throw new ArgumentException($"The optional feature '{FeatureName(feature)}' cannot be changed at the {scope} scope: " +
                                        $"it applies to {applies}.");
        }
        return scope == ADOptionalFeatureScope.Domain ? DomainNamed(target) : ForestScope(target);
    }

    // The partitions container, once -Target is checked to name this forest.
    private string ForestScope(ADEntity target)
    {
        string text = target.IdentityDistinguishedName ?? target.IdentityText;
        string root = NamingContext("rootDomainNamingContext");
        var rootReference = CrossReferences().FirstOrDefault(r => SameName(r.NamingContext, root));
        bool named = SameName(text, root) || SameName(text, PartitionsContainer) ||
                     SameName(text.TrimEnd('.'), rootReference?.DnsRoot ?? ADTypes.DnsName(root)) ||
                     SameName(text, rootReference?.NetBiosName);
        if (!named)
        {
            throw new ADIdentityNotFoundException($"Cannot find an object with identity: '{target.IdentityText}' under: '{PartitionsContainer}'.");
        }
        return PartitionsContainer;
    }

    // Whether a feature is enabled on a scope: the scope is among the objects
    // whose msDS-EnabledFeature names it, its back link msDS-EnabledFeatureBL.
    protected static bool EnabledOn(DirectoryEntry feature, string scopeDn) =>
        feature.ValuesOf("msDS-EnabledFeatureBL").OfType<string>().Any(dn => SameName(dn, scopeDn));
}

// Enable-ADOptionalFeature, through the ChangeOptionalFeature custom action of
// MS-ADCAP 3.4.4.1, which a samba-adws server turns into the rootDSE modify
// enableOptionalFeature of MS-ADTS 3.1.1.3.3. Checked before it is sent, as
// MS-ADTS 3.1.1.9 describes optional features: the feature applies to the
// scope; the forest, and for a domain scope the domain, is at the functional
// level the feature requires; the feature is not enabled there already.
// Enabling a feature that cannot be disabled, such as the Recycle Bin, is
// irreversible: the cmdlet warns, as the Windows cmdlet does, and its
// ConfirmImpact is High, so it asks first unless -Confirm:$false. The
// directory checks the right (Manage Optional Features) and enables it; for
// the Recycle Bin a Samba controller does this only with the HardenSamba
// "harden:recycle bin" option, a stock one refusing any account but its own
// system account.
public sealed partial class EnableADOptionalFeatureCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var feature = OptionalFeatureEntry(Identity!);
        string name = FeatureName(feature);
        Guid guid = FeatureGuid(feature);
        string scope = FeatureScope(feature, Scope, Target!);
        CheckLevels(feature, name, scope);
        if (EnabledOn(feature, scope))
        {
            throw new ADException($"The optional feature '{name}' is already enabled on '{scope}'.");
        }
        int flags = int.TryParse(feature.FirstString("msDS-OptionalFeatureFlags"), out int parsed) ? parsed : 0;
        if ((flags & 0x4) == 0)
        {
            WriteWarning($"Enabling '{name}' on '{scope}' is an irreversible action! You will not be able to disable '{name}' " +
                         $"on '{scope}' if you proceed.");
        }
        if (!ShouldProcess(name, "Enable"))
        {
            return;
        }
        Directory(c =>
        {
            c.ChangeOptionalFeature(scope, true, guid);
            return true;
        });
        if (PassThru)
        {
            PassThruAs(ADTypes.OptionalFeature, feature.DistinguishedName);
        }
    });

    // The functional levels the feature requires: the forest's, from the
    // partitions container, always; the domain's, from its root, for a
    // domain scope.
    private void CheckLevels(DirectoryEntry feature, string name, string scope)
    {
        if (int.TryParse(feature.FirstString("msDS-RequiredForestBehaviorVersion"), out int forestNeeded))
        {
            int forest = Level(PartitionsContainer);
            if (forest < forestNeeded)
            {
                throw new ADException($"The optional feature '{name}' requires the forest functional level " +
                                      $"{ForestLevelName(forestNeeded)}; the forest is at {ForestLevelName(forest)}.");
            }
        }
        if (Scope == ADOptionalFeatureScope.Domain &&
            int.TryParse(feature.FirstString("msDS-RequiredDomainBehaviorVersion"), out int domainNeeded))
        {
            int domain = Level(scope);
            if (domain < domainNeeded)
            {
                throw new ADException($"The optional feature '{name}' requires the domain functional level " +
                                      $"{DomainLevelName(domainNeeded)}; the domain '{scope}' is at {DomainLevelName(domain)}.");
            }
        }
    }

    // msDS-Behavior-Version of an object, 0 (Windows 2000) when it has none.
    private int Level(string dn) =>
        int.TryParse(ReadEntry(dn, new[] { "msDS-Behavior-Version" })?.FirstString("msDS-Behavior-Version"),
                     NumberStyles.Integer, CultureInfo.InvariantCulture, out int level) ? level : 0;
}

// Disable-ADOptionalFeature: the same custom action with Enable false, once
// the feature is found and applies to the scope. Whether it can be disabled
// is the server's to say, and its refusal is the error: samba-adws refuses
// every disable, as a directory refuses to disable the Recycle Bin.
public sealed partial class DisableADOptionalFeatureCommand
{
    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var feature = OptionalFeatureEntry(Identity!);
        string name = FeatureName(feature);
        Guid guid = FeatureGuid(feature);
        string scope = FeatureScope(feature, Scope, Target!);
        if (!ShouldProcess(name, "Disable"))
        {
            return;
        }
        Directory(c =>
        {
            c.ChangeOptionalFeature(scope, false, guid);
            return true;
        });
        if (PassThru)
        {
            PassThruAs(ADTypes.OptionalFeature, feature.DistinguishedName);
        }
    });
}

// Restore-ADObject: a deleted object brought back, with a Put on the deleted
// object that removes isDeleted and names the relative name and the parent
// (see DirectoryClient.Restore). Every read carries the Show Deleted and Show
// Deactivated Links controls, so the deleted object is found: by its
// distinguished name, as Get-ADObject -IncludeDeletedObjects returns it, or
// by its GUID in -Partition, the domain by default. The relative name is
// -NewName, else msDS-LastKnownRDN; the parent -TargetPath, else
// lastKnownParent, as the Windows cmdlet documents them. Whether the object
// can be restored is the directory's to say: Samba sets isRecycled on every
// tombstone made while the Recycle Bin is disabled, and those are restored as
// a Windows controller reanimates a tombstone; once the Recycle Bin is
// enabled, a recycled object is not returned under Show Deleted, so it is
// not found, and the directory would refuse it anyway. It refuses as well a
// parent that does not exist or is itself deleted. samba-adws restores an object from its version after 1.0.7; one
// before renames the deleted object instead, which the directory refuses.
public sealed partial class RestoreADObjectCommand
{
    protected override IReadOnlyCollection<string>? ReadControls => DeletedObjectControls;

    protected override void ProcessRecord() => Guarded(Identity, () =>
    {
        var identity = Identity!;
        if (identity.IdentityDistinguishedName == null && identity.IdentityGuid == null)
        {
            // As for the other ADObject cmdlets: a name could stand for any object.
            throw new ADIdentityNotFoundException(
                $"Cannot find an object with identity: '{identity.IdentityText}' under: '{Partition ?? DefaultNamingContext}'.");
        }
        var deleted = ResolveEntry(ADTypes.Object, identity, Partition,
            new[] { "objectClass", "objectGUID", "isDeleted", "msDS-LastKnownRDN", "lastKnownParent" });
        string dn = deleted.DistinguishedName;
        if (!IsTrue(deleted.FirstString("isDeleted")))
        {
            throw new ADException($"The object '{dn}' is not deleted: only a deleted object can be restored.");
        }
        string rdn = RestoredName(deleted);
        string parent = TargetPath != null
            ? DistinguishedNameOf(ADTypes.Object, new ADEntity(TargetPath), Partition)
            : deleted.FirstString("lastKnownParent") ?? throw new ArgumentException(
                $"The deleted object '{dn}' has no lastKnownParent: name the container to restore it to with -TargetPath.");
        if (!ShouldProcess(dn, "Restore"))
        {
            return;
        }
        string restored = Directory(c => c.Restore(dn, rdn, parent));
        if (PassThru)
        {
            PassThruAs(ADTypes.Object, restored);
        }
    });

    // The relative name of the restored object, with the naming attribute of
    // the deleted one: -NewName, msDS-LastKnownRDN, or the name the deleted
    // object's own carries before the "\0ADEL:" the deletion added.
    private string RestoredName(DirectoryEntry deleted)
    {
        string first = DirectoryClient.FirstRdn(deleted.DistinguishedName);
        int equals = first.IndexOf('=');
        string type = first.Substring(0, equals).Trim();
        if (NewName != null)
        {
            return type + "=" + EscapeRdn(NewName);
        }
        if (deleted.FirstString("msDS-LastKnownRDN") is string known)
        {
            return type + "=" + EscapeRdn(known);
        }
        string value = first.Substring(equals + 1);
        int mangled = value.IndexOf("\\0A", StringComparison.OrdinalIgnoreCase);
        return type + "=" + (mangled >= 0 ? value.Substring(0, mangled) : value);
    }
}
