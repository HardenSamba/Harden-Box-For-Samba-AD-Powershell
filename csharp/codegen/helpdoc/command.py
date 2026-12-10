"""The help of one cmdlet, a command element of the MAML file."""

from __future__ import annotations

from helpdoc.extras import examples_xml, links_xml
from helpdoc.sections import details_xml, parameters_xml, syntax_xml, types_and_notes_xml
from helpdoc.settings import NAMESPACES, HelpError
from helpdoc.syntax import surface


# Every parameter of the sets once, in the order they first name it.
def first_named(sets: list[dict]) -> dict[str, dict]:
    first: dict[str, dict] = {}
    for parameter_set in sets:
        for parameter in parameter_set["parameters"]:
            first.setdefault(parameter["name"], parameter)
    return first


# The text of each parameter: the page's, or the common one for a parameter the
# page leaves out. A parameter the cmdlet lacks, or one no text describes,
# stops the generation.
def described(name: str, first: dict[str, dict], page: dict, common: dict[str, str]) -> dict:
    texts = dict(page["parameters"])
    extra = set(texts) - set(first)
    if extra:
        raise HelpError(f"{name}: the page describes parameters the cmdlet lacks: {sorted(extra)}")
    missing = [parameter for parameter in first if parameter not in texts]
    unknown = [parameter for parameter in missing if parameter not in common]
    if unknown:
        raise HelpError(f"{name}: no description of -{unknown[0]}")
    texts.update({parameter: common[parameter] for parameter in missing})
    return texts


# Stops the generation for a page without synopsis, description or example, or
# with an example without code.
def check_page(name: str, page: dict) -> None:
    for section in ("synopsis", "description"):
        if not page[section].strip():
            raise HelpError(f"{name}: no {section}")
    if not page["examples"]:
        raise HelpError(f"{name}: no example")
    for title, example in page["examples"]:
        if not example["code"].strip():
            raise HelpError(f"{name}: example '{title}' has no code")


# The command element of one cmdlet, from its inventory entry and its page.
def command_xml(cmdlet: dict, page: dict, common: dict[str, str]) -> str:
    name = cmdlet["name"]
    sets = surface(cmdlet)
    first = first_named(sets)
    texts = described(name, first, page, common)
    check_page(name, page)
    out = [f"  <command:command {NAMESPACES}>"]
    out += details_xml(name, page) + syntax_xml(name, sets) + parameters_xml(first, texts)
    out += types_and_notes_xml(page) + examples_xml(page) + links_xml(page)
    out.append("  </command:command>")
    return "\n".join(out)
