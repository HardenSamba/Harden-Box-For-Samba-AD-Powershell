"""Generates the cmdlet classes, object types and enumerations of the module.

Usage: python3 csharp/codegen/generate.py

Reads csharp/codegen/cmdlets.json, the parameter metadata of the 151 cmdlets
of the Windows ActiveDirectory module as Microsoft Learn publishes it, and
writes csharp/SambaAD/Generated/. Every cmdlet gets exactly the parameter sets,
names, types, positions, pipeline bindings and aliases listed there, plus
-Server, which every cmdlet of this module takes. A cmdlet listed in
IMPLEMENTED derives from the hand-written base class that carries its logic;
one listed in PARTIAL gets its ProcessRecord from a hand-written part of the
same partial class; every other one stops with a NotImplemented error naming
what is missing. It writes csharp/module/SambaAD.psd1 from its template, then
runs helpgen.py, which writes the help, csharp/module/en-US/SambaAD.dll-Help.xml.
"""

from __future__ import annotations

import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent
OUT = ROOT.parent / "SambaAD" / "Generated"

# Cmdlet name: (base class, ADTypes field or None, parameters the base declares).
GET_BASE = ("ADGetCmdlet", ["Filter", "LDAPFilter", "Properties", "ResultPageSize", "ResultSetSize",
                            "SearchBase", "SearchScope"])
IMPLEMENTED = {
    "Get-ADUser": ("ADGetCmdlet", "User", GET_BASE[1]),
    "Get-ADComputer": ("ADGetCmdlet", "Computer", GET_BASE[1]),
    "Get-ADGroup": ("ADGetCmdlet", "Group", GET_BASE[1]),
    "Get-ADObject": ("ADGetCmdlet", "Object", GET_BASE[1]),
    "Get-ADOrganizationalUnit": ("ADGetCmdlet", "OrganizationalUnit", GET_BASE[1]),
    "Get-ADRootDSE": ("ADRootDseCmdlet", None, ["Properties"]),
    "Get-ADServiceAccount": ("ADGetCmdlet", "ServiceAccount", GET_BASE[1]),
    "Get-ADFineGrainedPasswordPolicy": ("ADGetCmdlet", "FineGrainedPasswordPolicy", GET_BASE[1]),
    "Get-ADOptionalFeature": ("ADGetCmdlet", "OptionalFeature", GET_BASE[1]),
}

# Cmdlets whose logic a hand-written partial class supplies: the generator
# declares every parameter and leaves ProcessRecord to that class.
PARTIAL = {
    "Get-ADTrust", "Get-ADDomain", "Get-ADForest", "Get-ADDomainController", "Get-ADGroupMember",
    "Get-ADPrincipalGroupMembership", "Get-ADAccountAuthorizationGroup", "Get-ADFineGrainedPasswordPolicySubject",
    "Get-ADDefaultDomainPasswordPolicy", "Get-ADUserResultantPasswordPolicy", "Get-ADComputerServiceAccount",
    "Search-ADAccount",
    # Wave 2: the core writes.
    "New-ADUser", "Set-ADUser", "Remove-ADUser", "New-ADGroup", "Set-ADGroup", "Remove-ADGroup",
    "New-ADComputer", "Set-ADComputer", "Remove-ADComputer", "New-ADOrganizationalUnit",
    "Set-ADOrganizationalUnit", "Remove-ADOrganizationalUnit", "New-ADObject", "Set-ADObject", "Remove-ADObject",
    "Rename-ADObject", "Move-ADObject", "Add-ADGroupMember", "Remove-ADGroupMember",
    "Add-ADPrincipalGroupMembership", "Remove-ADPrincipalGroupMembership", "Enable-ADAccount",
    "Disable-ADAccount", "Unlock-ADAccount", "Set-ADAccountPassword", "Set-ADAccountExpiration",
    "Clear-ADAccountExpiration", "Set-ADAccountControl",
    # Wave 3: policies, service accounts and the domain.
    "New-ADFineGrainedPasswordPolicy", "Set-ADFineGrainedPasswordPolicy", "Remove-ADFineGrainedPasswordPolicy",
    "Add-ADFineGrainedPasswordPolicySubject", "Remove-ADFineGrainedPasswordPolicySubject",
    "Set-ADDefaultDomainPasswordPolicy", "New-ADServiceAccount", "Set-ADServiceAccount", "Remove-ADServiceAccount",
    "Add-ADComputerServiceAccount", "Remove-ADComputerServiceAccount", "Set-ADDomain", "Set-ADForest",
    "Set-ADDomainMode", "Set-ADForestMode", "Add-ADDomainControllerPasswordReplicationPolicy",
    "Remove-ADDomainControllerPasswordReplicationPolicy", "Get-ADDomainControllerPasswordReplicationPolicy",
    "Get-ADDomainControllerPasswordReplicationPolicyUsage", "Get-ADAccountResultantPasswordReplicationPolicy",
    # Wave 4: topology.
    "Get-ADReplicationSite", "New-ADReplicationSite", "Set-ADReplicationSite", "Remove-ADReplicationSite",
    "Get-ADReplicationSiteLink", "New-ADReplicationSiteLink", "Set-ADReplicationSiteLink", "Remove-ADReplicationSiteLink",
    "Get-ADReplicationSiteLinkBridge", "New-ADReplicationSiteLinkBridge", "Set-ADReplicationSiteLinkBridge",
    "Remove-ADReplicationSiteLinkBridge", "Get-ADReplicationSubnet", "New-ADReplicationSubnet", "Set-ADReplicationSubnet",
    "Remove-ADReplicationSubnet", "Get-ADReplicationConnection", "Set-ADReplicationConnection", "Move-ADDirectoryServer",
    "Move-ADDirectoryServerOperationMasterRole",
    # Wave 5: claims, central access and authentication policies.
    "Get-ADClaimType", "New-ADClaimType", "Set-ADClaimType", "Remove-ADClaimType",
    "Get-ADClaimTransformPolicy", "New-ADClaimTransformPolicy", "Set-ADClaimTransformPolicy",
    "Remove-ADClaimTransformPolicy", "Set-ADClaimTransformLink", "Clear-ADClaimTransformLink",
    "Get-ADResourceProperty", "New-ADResourceProperty", "Set-ADResourceProperty", "Remove-ADResourceProperty",
    "Get-ADResourcePropertyValueType", "Get-ADResourcePropertyList", "New-ADResourcePropertyList",
    "Set-ADResourcePropertyList", "Remove-ADResourcePropertyList", "Add-ADResourcePropertyListMember",
    "Remove-ADResourcePropertyListMember", "Get-ADCentralAccessPolicy", "New-ADCentralAccessPolicy",
    "Set-ADCentralAccessPolicy", "Remove-ADCentralAccessPolicy", "Add-ADCentralAccessPolicyMember",
    "Remove-ADCentralAccessPolicyMember", "Get-ADCentralAccessRule", "New-ADCentralAccessRule",
    "Set-ADCentralAccessRule", "Remove-ADCentralAccessRule", "Get-ADAuthenticationPolicy",
    "New-ADAuthenticationPolicy", "Set-ADAuthenticationPolicy", "Remove-ADAuthenticationPolicy",
    "Get-ADAuthenticationPolicySilo", "New-ADAuthenticationPolicySilo", "Set-ADAuthenticationPolicySilo",
    "Remove-ADAuthenticationPolicySilo", "Grant-ADAuthenticationPolicySiloAccess",
    "Revoke-ADAuthenticationPolicySiloAccess", "Set-ADAccountAuthenticationPolicySilo",
    # Wave 6: the Recycle Bin.
    "Enable-ADOptionalFeature", "Disable-ADOptionalFeature", "Restore-ADObject",
}

# The cmdlets a Samba domain controller cannot back at all.
OUT_OF_REACH = {
    "Get-ADDCCloningExcludedApplicationList": "cloning a domain controller is a Windows Server virtualization feature",
    "New-ADDCCloneConfigFile": "cloning a domain controller is a Windows Server virtualization feature",
    "Install-ADServiceAccount": "it configures the local Windows computer's LSA",
    "Uninstall-ADServiceAccount": "it configures the local Windows computer's LSA",
    "Test-ADServiceAccount": "it tests the local Windows computer's LSA",
    "Reset-ADServiceAccountPassword": "it resets the secret held by the local Windows computer's LSA",
    "Start-ADServiceAccountMigration": "delegated managed service accounts are absent from the Samba schema",
    "Complete-ADServiceAccountMigration": "delegated managed service accounts are absent from the Samba schema",
    "Reset-ADServiceAccountMigration": "delegated managed service accounts are absent from the Samba schema",
    "Undo-ADServiceAccountMigration": "delegated managed service accounts are absent from the Samba schema",
    "Show-ADAuthenticationPolicyExpression": "it opens a Windows dialog box",
}

BASE_PARAMETERS = {"WhatIf", "Confirm"}

# The cmdlets that ask for confirmation unless -Confirm:$false: those that
# remove, those that raise a functional level or seize a role, and enabling
# an optional feature, which for the Recycle Bin cannot be undone.
HIGH_IMPACT_NOUNS = {"ADDomainMode", "ADForestMode", "ADDirectoryServerOperationMasterRole"}
HIGH_IMPACT_CMDLETS = {"Enable-ADOptionalFeature"}

# Enumeration values as the Windows module numbers them, where it matters.
ENUM_VALUES = {
    "ADSearchScope": {"Base": 0, "OneLevel": 1, "Subtree": 2},
    "ADAuthType": {"Negotiate": 0, "Basic": 1},
    "ADGroupScope": {"DomainLocal": 0, "Global": 1, "Universal": 2},
    "ADGroupCategory": {"Distribution": 0, "Security": 1},
    "ADKerberosEncryptionType": {"None": 0, "DES": 3, "RC4": 4, "AES128": 8, "AES256": 16},
    "ADDomainMode": {"UnknownDomain": -1, "Windows2000Domain": 0, "Windows2003InterimDomain": 1,
                     "Windows2003Domain": 2, "Windows2008Domain": 3, "Windows2008R2Domain": 4,
                     "Windows2012Domain": 5, "Windows2012R2Domain": 6, "Windows2016Domain": 7,
                     "Windows2025Domain": 10},
    "ADForestMode": {"UnknownForest": -1, "Windows2000Forest": 0, "Windows2003InterimForest": 1,
                     "Windows2003Forest": 2, "Windows2008Forest": 3, "Windows2008R2Forest": 4,
                     "Windows2012Forest": 5, "Windows2012R2Forest": 6, "Windows2016Forest": 7,
                     "Windows2025Forest": 10},
    "ADOperationMasterRole": {"PDCEmulator": 0, "RIDMaster": 1, "InfrastructureMaster": 2,
                              "SchemaMaster": 3, "DomainNamingMaster": 4},
    # The CLAIM_SECURITY_ATTRIBUTE_TYPE values msDS-ClaimValueType holds
    # ([MS-DTYP] 2.4.10.1), Invalid for none.
    "ADClaimValueType": {"Invalid": 0, "Int64": 1, "UInt64": 2, "String": 3, "FQBN": 4, "SID": 5,
                         "Boolean": 6, "OctetString": 16},
    # The values msDS-StrongNTLMPolicy holds, as samba-tool's StrongNTLMPolicy numbers them.
    "ADStrongNTLMPolicyType": {"Disabled": 0, "Optional": 1, "Required": 2},
    "ADTrustRole": {"Trusted": 0, "Trusting": 1},
}
FLAGS = {"ADKerberosEncryptionType", "ADDiscoverableService"}

# Enumerations a cmdlet returns but no parameter takes, which the inventory
# names only as an output type, with the members and values Microsoft Learn
# lists for them.
OUTPUT_ENUMS = {
    # Get-ADAccountResultantPasswordReplicationPolicy, "Outputs".
    "ADResultantPasswordReplicationPolicy": {"Unknown": -1, "DenyExplicit": 0, "Allow": 1, "DenyImplicit": 2},
}

# The class hierarchy of about_ActiveDirectory_ObjectModel; the newer types,
# which that page leaves out, derive from ADObject.
PARENTS = {
    "ADEntity": None, "ADRootDSE": "ADEntity", "ADObject": "ADEntity",
    "ADFineGrainedPasswordPolicy": "ADObject", "ADOptionalFeature": "ADObject",
    "ADOrganizationalUnit": "ADObject", "ADPartition": "ADObject", "ADDomain": "ADPartition",
    "ADPrincipal": "ADObject", "ADAccount": "ADPrincipal", "ADComputer": "ADAccount",
    "ADServiceAccount": "ADAccount", "ADUser": "ADAccount", "ADGroup": "ADPrincipal",
    "ADDefaultDomainPasswordPolicy": "ADEntity", "ADForest": "ADEntity",
    "ADDirectoryServer": "ADEntity", "ADDomainController": "ADDirectoryServer",
}

SYSTEM_TYPES = {
    "String": "string", "SwitchParameter": "SwitchParameter", "Int32": "int", "Boolean": "bool?",
    "Hashtable": "System.Collections.Hashtable", "TimeSpan": "TimeSpan", "DateTime": "DateTime?",
    "Object": "object", "SecureString": "System.Security.SecureString", "PSCredential": "PSCredential",
    "X509Certificate": "System.Security.Cryptography.X509Certificates.X509Certificate",
    "Int64": "long", "UInt32": "uint", "Guid": "Guid",
}

# Parameters the Windows module types as nullable, so that unset differs from
# a value and $null binds: the result limits, and every Boolean and DateTime
# setting (Nullable[bool], Nullable[DateTime] in the Windows module), so that
# "-AccountExpirationDate $null" clears as it does on Windows.
NULLABLE_INT = {"ResultSetSize"}


def load() -> list[dict]:
    with open(ROOT / "cmdlets.json", encoding="utf-8") as handle:
        return json.load(handle)["cmdlets"]


def collect_types(cmdlets: list[dict]) -> tuple[dict[str, list[str]], set[str]]:
    enums: dict[str, set[str]] = {}
    classes: set[str] = set()
    for cmdlet in cmdlets:
        for parameter_set in cmdlet["parameterSets"]:
            for parameter in parameter_set["parameters"]:
                bare = parameter["type"].rstrip("[]")
                if parameter.get("acceptedValues") and bare.startswith("AD"):
                    enums.setdefault(bare, set()).update(parameter["acceptedValues"])
                elif bare.startswith("AD") or bare == "ActiveDirectorySchedule":
                    classes.add(bare)
        for output in cmdlet.get("outputs", []):
            for name in re.findall(r"\bAD[A-Za-z]+", output):
                classes.add(name)
    for name, members in OUTPUT_ENUMS.items():
        enums[name] = set(members)
        ENUM_VALUES[name] = members
    return {name: sorted(values) for name, values in enums.items()}, classes - set(enums)


def cs_type(name: str, parameter: str) -> str:
    array = name.endswith("[]")
    bare = name[:-2] if array else name
    mapped = SYSTEM_TYPES.get(bare, bare)
    if parameter in NULLABLE_INT and mapped == "int":
        mapped = "int?"
    return mapped + ("[]" if array else "")


def enums_file(enums: dict[str, list[str]]) -> str:
    lines = header("The enumerations of the module, with the values the Windows module uses.")
    lines.append("namespace SambaAD.Management;\n")
    for name, values in sorted(enums.items()):
        numbers = ENUM_VALUES.get(name)
        if name in FLAGS:
            lines.append("[Flags]")
        lines.append(f"public enum {name}\n{{")
        for index, value in enumerate(values):
            if numbers and value in numbers:
                number = numbers[value]
            elif name in FLAGS:
                number = 0 if value == "None" else 1 << index
            else:
                number = index
            lines.append(f"    {value} = {number},")
        lines.append("}\n")
    return "\n".join(lines)


def types_file(classes: set[str]) -> str:
    lines = header("The object types of the module, in the hierarchy of about_ActiveDirectory_ObjectModel.")
    lines.append("namespace SambaAD.Management;\n")
    every = sorted(classes | set(PARENTS) | {"ADPartition", "ADRootDSE"})
    for name in every:
        if name in ("ADEntity", "ActiveDirectorySchedule", "ADSuggestedValueEntry"):
            continue
        parent = PARENTS.get(name, "ADObject")
        lines.append(f"// A {name} of the directory, or an identity naming one.")
        lines.append(f"public class {name} : {parent}\n{{")
        lines.append(f"    public {name}() {{ }}")
        lines.append(f"    public {name}(string identity) : base(identity) {{ }}")
        lines.append(f"    public {name}(Guid guid) : base(guid) {{ }}")
        lines.append(f"    public {name}(SecurityIdentifier sid) : base(sid) {{ }}")
        lines.append(f"    public {name}(ADEntity identity) : base(identity) {{ }}")
        lines.append("}\n")
    return "\n".join(lines)


def header(purpose: str) -> list[str]:
    return [
        "// <auto-generated>",
        "// Written by csharp/codegen/generate.py from csharp/codegen/cmdlets.json; edit those instead.",
        "// </auto-generated>",
        "#nullable enable",
        f"// {purpose}",
        "using System;",
        "using System.Management.Automation;",
        "using SambaAD.Management;",
        "",
    ]


def parameter_block(cmdlet: dict, skip: set[str]) -> list[str]:
    sets = cmdlet["parameterSets"]
    present = {p["name"] for s in sets for p in s["parameters"]}
    if "Server" in present:
        lacking = [s["name"] for s in sets if not any(p["name"] == "Server" for p in s["parameters"])]
        for name in lacking:
            for s in sets:
                if s["name"] == name:
                    s["parameters"] = s["parameters"] + [{"name": "Server", "type": "String", "mandatory": False,
                                                          "position": "Named", "pipeline": "False"}]
    order: list[str] = []
    found: dict[str, list[tuple[str, dict]]] = {}
    for parameter_set in sets:
        for parameter in parameter_set["parameters"]:
            name = parameter["name"]
            if name in BASE_PARAMETERS or name in skip:
                continue
            if name not in found:
                order.append(name)
                found[name] = []
            found[name].append((parameter_set["name"], parameter))
    lines: list[str] = []
    for name in order:
        occurrences = found[name]
        everywhere = len(occurrences) == len(sets) and len({attribute(p, None) for _, p in occurrences}) == 1
        for set_name, parameter in occurrences:
            lines.append("    " + attribute(parameter, None if everywhere or len(sets) == 1 else set_name))
            if everywhere or len(sets) == 1:
                break
        aliases = occurrences[0][1].get("aliases") or []
        if aliases:
            quoted = ", ".join(f'"{alias}"' for alias in aliases)
            lines.append(f"    [Alias({quoted})]")
        if occurrences[0][1]["type"] == "PSCredential":
            lines.append("    [Credential]")
        kind = cs_type(occurrences[0][1]["type"], name)
        lines.append(f"    public {kind}{'' if is_value_type(kind) else '?'} {name} {{ get; set; }}")
        lines.append("")
    return lines


ENUM_NAMES: set[str] = set()
# Cmdlets whose Windows version has -Server in some parameter sets only: the
# sets that lack it, where this module adds it.
SERVER_IN_SETS: dict[str, list[str]] = {}
VALUE_TYPES = {"int", "bool", "TimeSpan", "DateTime", "SwitchParameter", "long", "uint", "Guid"}


# Whether a C# type is a value type, which takes no nullable marker.
def is_value_type(kind: str) -> bool:
    return kind.endswith("?") or kind in VALUE_TYPES or kind in ENUM_NAMES


def attribute(parameter: dict, set_name: str | None) -> str:
    parts = []
    if parameter.get("mandatory"):
        parts.append("Mandatory = true")
    position = parameter.get("position", "Named")
    if position not in ("Named", "", None):
        parts.append(f"Position = {int(position)}")
    pipeline = parameter.get("pipeline", "False")
    if "ByValue" in pipeline:
        parts.append("ValueFromPipeline = true")
    if "ByPropertyName" in pipeline:
        parts.append("ValueFromPipelineByPropertyName = true")
    if set_name:
        parts.append(f'ParameterSetName = "{set_name}"')
    return "[Parameter(" + ", ".join(parts) + ")]"


def class_name(name: str) -> str:
    return name.replace("-", "") + "Command"


def cmdlet_class(cmdlet: dict) -> str:
    verb, noun = cmdlet["name"].split("-", 1)
    implemented = IMPLEMENTED.get(cmdlet["name"])
    base = implemented[0] if implemented else "ADCmdlet"
    skip = set(implemented[2]) if implemented else set()
    arguments = [f'"{verb}"', f'"{noun}"']
    if cmdlet.get("defaultParameterSet") and len(cmdlet["parameterSets"]) > 1:
        arguments.append(f'DefaultParameterSetName = "{cmdlet["defaultParameterSet"]}"')
    if cmdlet.get("supportsShouldProcess"):
        arguments.append("SupportsShouldProcess = true")
        high = verb == "Remove" or noun in HIGH_IMPACT_NOUNS or cmdlet["name"] in HIGH_IMPACT_CMDLETS
        impact = "High" if high else "Medium"
        arguments.append(f"ConfirmImpact = ConfirmImpact.{impact}")
    lines = [f"// {cmdlet['name']}: {cmdlet.get('url', '')}"]
    lines.append(f"[Cmdlet({', '.join(arguments)})]")
    lines.append(f"public sealed partial class {class_name(cmdlet['name'])} : {base}\n{{")
    lines.extend(parameter_block(cmdlet, skip))
    present = {p["name"] for s in cmdlet["parameterSets"] for p in s["parameters"]}
    aliased = [p["name"] for s in cmdlet["parameterSets"] for p in s["parameters"] if "Server" in (p.get("aliases") or [])]
    if aliased:
        lines.append(f"    protected override string? ServerParameter => {aliased[0]};")
    else:
        if "Server" not in present:
            lines.append("    // Not a parameter of the Windows cmdlet: every cmdlet of this module names its controller.")
            lines.append("    [Parameter()]")
            lines.append("    public string? Server { get; set; }")
            lines.append("")
        lines.append("    protected override string? ServerParameter => Server;")
        missing = [s["name"] for s in cmdlet["parameterSets"]
                   if "Server" in present and not any(p["name"] == "Server" for p in s["parameters"])]
        if missing:
            SERVER_IN_SETS[class_name(cmdlet["name"])] = missing
    if "Credential" in present:
        lines.append("    protected override PSCredential? CredentialParameter => Credential;")
    if "AuthType" in present:
        lines.append("    protected override ADAuthType AuthTypeParameter => AuthType;")
    if implemented and implemented[1]:
        identity = identity_type(cmdlet)
        lines.append(f"    protected override ADType Type => ADTypes.{implemented[1]};")
        lines.append(f"    protected override ADEntity? IdentityValue => {'Identity' if identity else 'null'};")
        if "Partition" in present:
            lines.append("    protected override string? PartitionValue => Partition;")
    elif not implemented and cmdlet["name"] not in PARTIAL:
        reason = OUT_OF_REACH.get(cmdlet["name"])
        if reason:
            message = f"{cmdlet['name']} cannot be carried out against a Samba domain controller: {reason}."
            lines.append(f'    protected override void ProcessRecord() => NotSupported("{message}");')
        else:
            message = f"{cmdlet['name']} is not implemented in SambaAD yet."
            lines.append(f'    protected override void ProcessRecord() => NotYetImplemented("{message}");')
    lines.append("}\n")
    return "\n".join(lines)


def identity_type(cmdlet: dict) -> str | None:
    for parameter_set in cmdlet["parameterSets"]:
        for parameter in parameter_set["parameters"]:
            if parameter["name"] == "Identity":
                return parameter["type"]
    return None


def main() -> int:
    cmdlets = load()
    enums, classes = collect_types(cmdlets)
    ENUM_NAMES.update(enums)
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "Enums.cs").write_text(enums_file(enums), encoding="utf-8")
    (OUT / "Types.cs").write_text(types_file(classes), encoding="utf-8")
    body = header("The cmdlets of the module, with the parameters of the Windows module.")
    body.insert(5, "using SambaAD.Data;")
    body.append("namespace SambaAD.Commands;\n")
    body.extend(cmdlet_class(cmdlet) for cmdlet in sorted(cmdlets, key=lambda c: c["name"]))
    (OUT / "Cmdlets.cs").write_text("\n".join(body), encoding="utf-8")
    names = sorted(c["name"] for c in cmdlets)
    (OUT / "CmdletNames.txt").write_text("\n".join(names) + "\n", encoding="utf-8")
    template = (ROOT.parent / "module" / "SambaAD.psd1.in").read_text(encoding="utf-8")
    listed = ",\n".join(f"        '{name}'" for name in names)
    (ROOT.parent / "module" / "SambaAD.psd1").write_text(template.replace("@CMDLETS@", listed), encoding="utf-8")
    print(f"{len(cmdlets)} cmdlets, {len(enums)} enumerations, {len(classes)} types")
    return 0


if __name__ == "__main__":
    STATUS = main()
    # The help describes the cmdlets just written, so it is written with them.
    # Importing it writes no bytecode cache, which would leave the tree changed.
    sys.dont_write_bytecode = True
    import helpgen

    sys.exit(STATUS or helpgen.run())
