"""Paths and constants of the help generator, and the error that stops it."""

from __future__ import annotations

import pathlib

CODEGEN = pathlib.Path(__file__).resolve().parent.parent
SOURCES = CODEGEN.parent / "help" / "en-US"
OUTPUT = CODEGEN.parent / "module" / "en-US" / "SambaAD.dll-Help.xml"

SECTIONS = ("SYNOPSIS", "DESCRIPTION", "EXAMPLES", "PARAMETERS", "INPUTS", "OUTPUTS", "NOTES",
            "RELATED LINKS")
NAMESPACES = (
    'xmlns:maml="http://schemas.microsoft.com/maml/2004/10" '
    'xmlns:command="http://schemas.microsoft.com/maml/dev/command/2004/10" '
    'xmlns:dev="http://schemas.microsoft.com/maml/dev/2004/10" '
    'xmlns:MSHelp="http://msdn.microsoft.com/mshelp"'
)
SOURCE_REPOSITORY = "MicrosoftDocs/windows-powershell-docs"
SOURCE_COMMIT = "b65dade8add7bdb163c6606fea059da74fb577d0"
CMDLETS_DOC = ("https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Powershell"
               "/blob/main/docs/cmdlets.md")
# -Server as generate.py adds it to a parameter set that lacks it.
SERVER = {"name": "Server", "type": "String", "mandatory": False, "position": "Named",
          "pipeline": "False"}


# A page or a cmdlet the help cannot be written for; the message says which.
class HelpError(Exception):
    pass
