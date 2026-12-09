"""Reads the help page of one cmdlet."""

from __future__ import annotations

import pathlib
import re

from helpdoc.markdown import chunks, split_sections
from helpdoc.settings import SECTIONS, HelpError


# The front matter of a page as a table, and the text after it; the title must
# be the cmdlet's name.
def front_matter(path: pathlib.Path, text: str) -> tuple[dict[str, str], str]:
    match = re.match(r"---\n(.*?)\n---\n", text, re.S)
    if not match:
        raise HelpError(f"{path.name}: no front matter")
    front = dict(line.split(": ", 1) for line in match.group(1).split("\n") if line.strip())
    title = re.search(r"^# (\S+)\s*$", text, re.M)
    if not title or title.group(1) != path.stem:
        raise HelpError(f"{path.name}: the title must be the cmdlet name")
    return front, text[match.end():]


# One example: its PowerShell code, its output blocks and its text. A fence of
# any other kind stops the generation.
def parse_example(body: str) -> dict:
    parts: dict[str | None, list[str]] = {"powershell": [], "output": [], None: []}
    for kind, text in chunks(body.split("\n")):
        if kind not in parts:
            raise HelpError(f"code block of kind '{kind}' in an example: use powershell or output")
        parts[kind].append(text)
    return {"code": "\n\n".join(parts["powershell"]), "output": parts["output"],
            "text": "\n".join(parts[None]).strip("\n")}


# The text of each parameter, by name without its dash.
def parse_parameters(path: pathlib.Path, section: str) -> dict[str, str]:
    found: dict[str, str] = {}
    for title, body in split_sections(section, "###"):
        if not title.startswith("-"):
            raise HelpError(f"{path.name}: parameter heading '{title}' does not start with '-'")
        found[title[1:]] = body
    return found


# The related links, as text and address; a cmdlet named alone has no address.
def parse_links(path: pathlib.Path, section: str) -> list[tuple[str, str]]:
    links: list[tuple[str, str]] = []
    for line in filter(None, (line.strip() for line in section.split("\n"))):
        link = re.fullmatch(r"- \[([^\]]+)\]\((\S+)\)", line)
        if link:
            links.append((link.group(1), link.group(2)))
        elif re.fullmatch(r"- [A-Za-z]+-[A-Za-z]+", line):
            links.append((line[2:], ""))
        else:
            raise HelpError(f"{path.name}: related link '{line}' is neither '- Cmdlet-Name' "
                            "nor '- [text](url)'")
    return links


# Reads one cmdlet page: its sections, examples, parameter texts and links.
def read_page(path: pathlib.Path) -> dict:
    front, text = front_matter(path, path.read_text(encoding="utf-8").replace("\r", ""))
    sections = dict(split_sections(text, "##"))
    unknown = set(sections) - set(SECTIONS)
    if unknown:
        raise HelpError(f"{path.name}: unknown sections {sorted(unknown)}")
    return {
        "name": path.stem, "source": front.get("source", ""), "online": front.get("online", ""),
        "synopsis": sections.get("SYNOPSIS", ""),
        "description": sections.get("DESCRIPTION", ""),
        "examples": [(title, parse_example(body))
                     for title, body in split_sections(sections.get("EXAMPLES", ""), "###")],
        "parameters": parse_parameters(path, sections.get("PARAMETERS", "")),
        "inputs": split_sections(sections.get("INPUTS", ""), "###"),
        "outputs": split_sections(sections.get("OUTPUTS", ""), "###"),
        "notes": sections.get("NOTES", ""),
        "links": parse_links(path, sections.get("RELATED LINKS", "")),
    }
