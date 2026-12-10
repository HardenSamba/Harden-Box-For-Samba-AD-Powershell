"""The structure of the Markdown pages: headings and code fences."""

from __future__ import annotations

import re

FENCE = re.compile(r"```(\w*)\s*")


# Whether each line lies inside a code fence, the fence lines included from
# the opening one.
def fence_states(lines: list[str]) -> list[bool]:
    states: list[bool] = []
    inside = False
    for line in lines:
        inside ^= line.startswith("```")
        states.append(inside)
    return states


# Splits text on the headings of one level, those outside code fences, and
# returns each title with the text under it, in order.
def split_sections(text: str, marker: str) -> list[tuple[str, str]]:
    lines = text.split("\n")
    fenced = fence_states(lines)
    prefix = marker + " "
    starts = [i for i, line in enumerate(lines) if line.startswith(prefix) and not fenced[i]]
    ends = starts[1:] + [len(lines)]
    return [(lines[start][len(prefix):].strip(), "\n".join(lines[start + 1:end]).strip("\n"))
            for start, end in zip(starts, ends)]


# Cuts lines into code fences, each as its kind and its code, and plain lines,
# each as None and the line.
def chunks(lines: list[str]) -> list[tuple[str | None, str]]:
    found: list[tuple[str | None, str]] = []
    index = 0
    while index < len(lines):
        fence = FENCE.fullmatch(lines[index])
        if not fence:
            found.append((None, lines[index]))
            index += 1
            continue
        end = index + 1
        while end < len(lines) and not lines[end].startswith("```"):
            end += 1
        found.append((fence.group(1), "\n".join(lines[index + 1:end])))
        index = end + 1
    return found
