---
name: check-standard
description: >
  Audit this module against the HardenSamba coding standard and the module
  contract, using modulekit. Use before committing, after changing code, or
  when asked to lint, to check the norms, the conventions or the standards.
---

# Check the standard

Two checks, both of which must pass before a commit.

## 1. The contract

    modulekit validate .

Verifies the manifest, the declared write surface, the repository layout, the
name consistency between the manifest and the Debian source package, and the
absence of forbidden provenance markers.

## 2. The coding standard

    modulekit lint csharp/codegen

Verifies, on the Python build tools that remain since the module became C#,
contract section 8: one class and five functions per file, twenty line
functions, two levels of nesting, one hundred character lines, and a header
comment above every class and function.

## If modulekit is not installed

    # modulekit remains at commit 38518f4 of the repository formerly named
    # hardensamba-modulekit; its main branch now holds another module.
    git clone https://github.com/HardenSamba/Harden-Box-For-Samba-AD-Sysvol-Replication /tmp/mk
    git -C /tmp/mk checkout --quiet 38518f4332f589700ff21bf0a2b7d97b769e7557
    PYTHONPATH=/tmp/mk/src python -m modulekit.cli validate .
    PYTHONPATH=/tmp/mk/src python -m modulekit.cli lint csharp/codegen

## Reading the output

`modulekit lint` prints one line per violation, with the file, the line and the
rule. A violation is not a suggestion: the standard is normative. Continuous
integration does not check it, so this local run is the only thing that catches
a violation before review.

Vendored third-party code is exempt. Pass it with `--exclude` rather than
disabling the check.
