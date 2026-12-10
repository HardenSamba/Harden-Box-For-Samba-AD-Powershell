"""Markdown text into the plain paragraphs Get-Help shows."""

from __future__ import annotations

import re

from helpdoc.markdown import chunks

LIST_ITEM = re.compile(r"(\s*)([-*]|\d+\.) (.*)")
# Links, emphasis and escapes, removed in this order.
MARKS = (
    (r"\[([^\]]+)\]\(([^)]*)\)", r"\1"),
    (r"\*\*([^*]+)\*\*", r"\1"),
    (r"(?<![\w*])\*([^*\s][^*]*?)\*(?![\w*])", r"\1"),
    (r"\\([\\`*_{}\[\]()#+\-.!<>|])", r"\1"),
)


# The plain text of one Markdown paragraph: links, emphasis and escapes
# removed, the text of code spans kept as it is.
def inline(text: str) -> str:
    spans = re.findall(r"`([^`]+)`", text)
    numbers = iter(range(len(spans)))
    text = re.sub(r"`[^`]+`", lambda _: f"\x00{next(numbers)}\x00", text)
    for pattern, replacement in MARKS:
        text = re.sub(pattern, replacement, text)
    return re.sub("\x00(\\d+)\x00", lambda match: spans[int(match.group(1))], text)


# One line of a page without its quote mark; a Learn note, "> [!NOTE]",
# becomes "Note:".
def unquote(line: str) -> str:
    line = re.sub(r"^>\s?", "", line)
    return re.sub(r"^\[!([A-Z]+)\]\s*$", lambda match: match.group(1).capitalize() + ":", line)


# A list item with its marker written "-" or as its number, or a line as it is.
def item(line: str) -> str:
    found = LIST_ITEM.match(line)
    if not found:
        return line
    marker = "-" if found.group(2) in "-*" else found.group(2)
    return f"{found.group(1)}{marker} {found.group(3)}"


# Ends the paragraph being gathered, if any, and adds its plain text.
def flush(result: list[str], current: list[str]) -> None:
    if current:
        result.append(inline(" ".join(part.strip() for part in current)))
        current.clear()


# The paragraphs of a Markdown text: one per paragraph or list item, and the
# code of each fence kept as it is.
def paragraphs(markdown: str) -> list[str]:
    lines = [unquote(line) for line in markdown.strip("\n").split("\n")] if markdown.strip() else []
    result: list[str] = []
    current: list[str] = []
    for kind, line in chunks(lines):
        if kind is not None or not line.strip() or re.match(r"\s*([-*]|\d+\.) ", line):
            flush(result, current)
        if kind is not None:
            result.append(line)
        elif line.strip():
            current.append(item(line))
    flush(result, current)
    return result
