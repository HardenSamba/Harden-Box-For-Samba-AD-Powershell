"""The parameters of a cmdlet as the module declares them, in MAML."""

from __future__ import annotations

import json
from xml.sax.saxutils import escape

from helpdoc.settings import SERVER


# The parameter sets as the module declares them: the inventory's, with -Server
# where generate.py adds it, and without -WhatIf and -Confirm where the cmdlet
# does not support ShouldProcess.
def surface(cmdlet: dict) -> list[dict]:
    sets = json.loads(json.dumps(cmdlet["parameterSets"]))
    aliased = any("Server" in (p.get("aliases") or []) for s in sets for p in s["parameters"])
    for parameter_set in sets:
        names = {parameter["name"] for parameter in parameter_set["parameters"]}
        if not aliased and "Server" not in names:
            parameter_set["parameters"].append(dict(SERVER))
        if not cmdlet.get("supportsShouldProcess"):
            parameter_set["parameters"] = [p for p in parameter_set["parameters"]
                                           if p["name"] not in ("WhatIf", "Confirm")]
    return sets


# How a parameter takes pipeline input, as Get-Help writes it.
def pipeline_text(value: str) -> str:
    kinds = [kind for kind in ("ByValue", "ByPropertyName") if kind in (value or "")]
    return f"True ({', '.join(kinds)})" if kinds else "False"


# The attributes of a command:parameter element.
def parameter_attributes(parameter: dict) -> str:
    position = parameter.get("position", "Named")
    position = "named" if position in ("Named", "", None) else str(int(position))
    aliases = ", ".join(parameter.get("aliases") or []) or "none"
    required = "true" if parameter.get("mandatory") else "false"
    return (f'required="{required}" variableLength="true" globbing="false" '
            f'pipelineInput="{pipeline_text(parameter.get("pipeline", "False"))}" '
            f'position="{position}" aliases="{escape(aliases)}"')


# The value of a parameter in the parameters section: its type and default.
def type_xml(parameter: dict, indent: str) -> list[str]:
    kind = escape(parameter["type"])
    lines = []
    if parameter["type"] != "SwitchParameter":
        lines.append(f'{indent}<command:parameterValue required="true" variableLength="false">'
                     f'{kind}</command:parameterValue>')
    default = parameter.get("default") or (
        "False" if parameter["type"] == "SwitchParameter" else "None")
    lines += [f"{indent}<dev:type>", f"{indent}  <maml:name>{kind}</maml:name>",
              f"{indent}  <maml:uri />", f"{indent}</dev:type>",
              f"{indent}<dev:defaultValue>{escape(default)}</dev:defaultValue>"]
    return lines


# A parameter in a syntax item: its name, then its accepted values or its type.
def syntax_parameter(parameter: dict) -> list[str]:
    lines = [f"        <command:parameter {parameter_attributes(parameter)}>",
             f"          <maml:name>{parameter['name']}</maml:name>"]
    if parameter.get("acceptedValues"):
        lines.append("          <command:parameterValueGroup>")
        lines += [f'            <command:parameterValue required="false" '
                  f'command:variableLength="false">{escape(value)}</command:parameterValue>'
                  for value in parameter["acceptedValues"]]
        lines.append("          </command:parameterValueGroup>")
    elif parameter["type"] != "SwitchParameter":
        lines.append(f'          <command:parameterValue required="true" variableLength="false">'
                     f'{escape(parameter["type"])}</command:parameterValue>')
    lines.append("        </command:parameter>")
    return lines
