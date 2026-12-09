"""The status, attribution, examples and links of a cmdlet's help."""

from __future__ import annotations

from xml.sax.saxutils import escape

import generate
from helpdoc.settings import CMDLETS_DOC, SOURCE_COMMIT, SOURCE_REPOSITORY
from helpdoc.text import paragraphs


# What SambaAD does with a cmdlet it does not implement or cannot back, said
# first in its description; nothing for the others.
def status_note(name: str) -> str:
    if name in generate.OUT_OF_REACH:
        return (f"SambaAD: a Samba domain controller cannot back this cmdlet, because "
                f"{generate.OUT_OF_REACH[name]}. It stops with the terminating error "
                f"SambaAD.Management.ADNotSupportedException and changes nothing.")
    if name not in generate.IMPLEMENTED and name not in generate.PARTIAL:
        return (f"SambaAD: this cmdlet is not implemented yet. It stops with the terminating "
                f"error System.NotImplementedException, \"{name} is not implemented in "
                f"SambaAD yet.\", before it contacts any server.")
    return ""


# The attribution of the page the help adapts, in every cmdlet's notes.
def attribution(page: dict) -> str:
    return (
        f"This help is adapted from Microsoft's documentation of the {page['name']} cmdlet of "
        f"the ActiveDirectory module, {page['online']}, file {page['source']} of the "
        f"{SOURCE_REPOSITORY} repository at commit {SOURCE_COMMIT[:12]}. Copyright (c) "
        f"Microsoft Corporation. The documentation is licensed under the Creative Commons "
        f"Attribution 4.0 International License, https://creativecommons.org/licenses/by/4.0/, "
        f"and its code examples under the MIT License; both are provided as is, without "
        f"warranty. HardenSamba changed it for SambaAD: -Server added to every example, "
        f"examples and text adapted to Samba AD and to this module. The NOTICE file of the "
        f"module gives the full terms."
    )


# The title between dashes, as Get-Help shows Microsoft's examples, centred on
# 64 characters so that it holds on one line of a terminal.
def example_title(title: str) -> str:
    dashes = max(64 - len(title) - 2, 6)
    return f"{'-' * (dashes // 2)} {title} {'-' * (dashes - dashes // 2)}"


# The examples: title, code, then output blocks and text as remarks. An empty
# paragraph puts a blank line before the next example.
def examples_xml(page: dict) -> list[str]:
    out = ["    <command:examples>"]
    for title, example in page["examples"]:
        out += ["      <command:example>",
                f"        <maml:title>{escape(example_title(title))}</maml:title>",
                f"        <dev:code>{escape(example['code'])}</dev:code>",
                "        <dev:remarks>"]
        out += [f"          <maml:para>{escape(block)}</maml:para>"
                for block in example["output"] + paragraphs(example["text"])]
        out += ["          <maml:para></maml:para>", "        </dev:remarks>",
                "      </command:example>"]
    out.append("    </command:examples>")
    return out


# The related links: Microsoft's page first, the page's own, then cmdlets.md.
def links_xml(page: dict) -> list[str]:
    links = [(f"Microsoft's documentation of {page['name']}, which this help adapts:",
              page["online"])]
    links += page["links"]
    links.append(("SambaAD cmdlets, what each does on Samba AD:", CMDLETS_DOC))
    out = ["    <command:relatedLinks>"]
    for text, uri in links:
        out += ["      <maml:navigationLink>",
                f"        <maml:linkText>{escape(text)}</maml:linkText>",
                f"        <maml:uri>{escape(uri)}</maml:uri>",
                "      </maml:navigationLink>"]
    out.append("    </command:relatedLinks>")
    return out
