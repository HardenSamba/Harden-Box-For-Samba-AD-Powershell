"""Writes the help of the module, the MAML file Get-Help reads.

Usage: python3 csharp/codegen/helpgen.py (generate.py runs it too)

Reads csharp/help/en-US/<cmdlet>.md, one page per cmdlet, and
csharp/help/en-US/common-parameters.md, and writes
csharp/module/en-US/SambaAD.dll-Help.xml. The pages hold the text: synopsis,
description, examples, parameter descriptions, inputs, outputs, notes and
related links, adapted from Microsoft's documentation of the ActiveDirectory
module (see NOTICE). The syntax and every parameter's type, mandatory flag,
position, pipeline binding, aliases and accepted values come from
csharp/codegen/cmdlets.json, with -Server as generate.py adds it, so the help
describes the cmdlets the module exports. A page must describe every parameter
of its cmdlet and no other; a parameter it leaves out takes its text from
common-parameters.md, and a parameter found in neither stops the generation.
The work is done by the modules of helpdoc/.
"""

from __future__ import annotations

import pathlib
import re
import sys

# The modules it imports write no bytecode cache, which would leave the tree
# changed after a run: CI compares it with what is committed.
sys.dont_write_bytecode = True
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))

import generate  # noqa: E402
from helpdoc.command import command_xml  # noqa: E402
from helpdoc.markdown import split_sections  # noqa: E402
from helpdoc.pages import read_page  # noqa: E402
from helpdoc.settings import OUTPUT, SOURCES, HelpError  # noqa: E402

HEADER = ['<?xml version="1.0" encoding="utf-8"?>',
          "<!-- Written by csharp/codegen/helpgen.py from csharp/help/en-US; "
          "edit those instead. -->",
          '<helpItems schema="maml" xmlns="http://msh">']


# The page of each cmdlet, by name; a page without a cmdlet, or a cmdlet
# without a page, stops the generation.
def cmdlet_pages(cmdlets: list[dict]) -> dict[str, pathlib.Path]:
    pages = {path.stem: path for path in SOURCES.glob("*.md")
             if re.fullmatch(r"[A-Z][a-z]+-AD\w+", path.stem)}
    names = {cmdlet["name"] for cmdlet in cmdlets}
    if set(pages) != names:
        raise HelpError(f"pages without a cmdlet: {sorted(set(pages) - names)}; "
                        f"cmdlets without a page: {sorted(names - set(pages))}")
    return pages


# Writes the MAML file for the cmdlets of the inventory.
def main() -> int:
    cmdlets = sorted(generate.load(), key=lambda cmdlet: cmdlet["name"])
    common_text = (SOURCES / "common-parameters.md").read_text(encoding="utf-8")
    common = {title[1:]: body
              for title, body in split_sections(common_text.replace("\r", ""), "###")}
    pages = cmdlet_pages(cmdlets)
    body = HEADER + [command_xml(cmdlet, read_page(pages[cmdlet["name"]]), common)
                     for cmdlet in cmdlets]
    body.append("</helpItems>")
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text("\n".join(body) + "\n", encoding="utf-8")
    print(f"help for {len(cmdlets)} cmdlets")
    return 0


# Writes the help and returns the exit status: 1, with the reason, when a page
# or a cmdlet stops the generation.
def run() -> int:
    try:
        return main()
    except HelpError as error:
        print(f"helpgen: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(run())
