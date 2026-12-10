"""The sections of a cmdlet's help, from its details to its notes."""

from __future__ import annotations

from xml.sax.saxutils import escape

from helpdoc.extras import attribution, status_note
from helpdoc.syntax import parameter_attributes, syntax_parameter, type_xml
from helpdoc.text import paragraphs


# Each paragraph of a Markdown text as a maml:para element.
def paras(markdown: str, indent: str) -> list[str]:
    return [f"{indent}<maml:para>{escape(text)}</maml:para>" for text in paragraphs(markdown)]


# The name, verb, noun and synopsis, then the description, which begins with
# what SambaAD does with a cmdlet it does not implement or cannot back.
def details_xml(name: str, page: dict) -> list[str]:
    verb, noun = name.split("-", 1)
    status = status_note(name)
    out = ["    <command:details>", f"      <command:name>{name}</command:name>",
           f"      <command:verb>{verb}</command:verb>",
           f"      <command:noun>{noun}</command:noun>", "      <maml:description>"]
    out += paras(page["synopsis"], "        ")
    out += ["      </maml:description>", "    </command:details>", "    <maml:description>"]
    out += [f"      <maml:para>{escape(status)}</maml:para>"] if status else []
    out += paras(page["description"], "      ")
    out.append("    </maml:description>")
    return out


# One syntax item per parameter set.
def syntax_xml(name: str, sets: list[dict]) -> list[str]:
    out = ["    <command:syntax>"]
    for parameter_set in sets:
        out += ["      <command:syntaxItem>", f"        <maml:name>{name}</maml:name>"]
        for parameter in parameter_set["parameters"]:
            out += syntax_parameter(parameter)
        out.append("      </command:syntaxItem>")
    out.append("    </command:syntax>")
    return out


# Every parameter once, in the order the sets first name it, with its text.
def parameters_xml(first: dict[str, dict], described: dict[str, str]) -> list[str]:
    out = ["    <command:parameters>"]
    for name, parameter in first.items():
        out += [f"      <command:parameter {parameter_attributes(parameter)}>",
                f"        <maml:name>{name}</maml:name>", "        <maml:description>"]
        out += paras(described[name], "          ")
        out.append("        </maml:description>")
        out += type_xml(parameter, "        ")
        out.append("      </command:parameter>")
    out.append("    </command:parameters>")
    return out


# The input and output types, then the notes with the attribution.
def types_and_notes_xml(page: dict) -> list[str]:
    out: list[str] = []
    for tag, item, entries in (("inputTypes", "inputType", page["inputs"]),
                               ("returnValues", "returnValue", page["outputs"])):
        out.append(f"    <command:{tag}>")
        for type_name, body in entries:
            out += [f"      <command:{item}>", "        <dev:type>",
                    f"          <maml:name>{escape(type_name)}</maml:name>", "        </dev:type>",
                    "        <maml:description>"]
            out += paras(body, "          ")
            out += ["        </maml:description>", f"      </command:{item}>"]
        out.append(f"    </command:{tag}>")
    out += ["    <maml:alertSet>", "      <maml:alert>"] + paras(page["notes"], "        ")
    out += [f"        <maml:para>{escape(attribution(page))}</maml:para>", "      </maml:alert>",
            "    </maml:alertSet>"]
    return out
