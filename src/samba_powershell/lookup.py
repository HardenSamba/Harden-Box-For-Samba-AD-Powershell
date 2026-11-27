"""Finding, by a search of the domain, the one object an identity means."""

from __future__ import annotations

import re
from collections.abc import Mapping, Sequence

from samba_powershell.attributes import find
from samba_powershell.client_error import is_missing
from samba_powershell.client_protocol import DirectoryClient
from samba_powershell.errors import BackendError
from samba_powershell.guards import not_found
from samba_powershell.ldap_escape import escape_value
from samba_powershell.object_classes import ClassSpec

SID_REFERENCE = re.compile(r"<SID=(S-1-[0-9]+(?:-[0-9]+)+)>", re.IGNORECASE | re.ASCII)


# The distinguished name of the one object of the domain a filter matches. None
# is not found, and two are refused rather than picked from, since the result
# would then depend on the directory's ordering.
def single_match(directory: DirectoryClient, ldap_filter: str, identity: str,
                 ambiguity: str) -> str:
    base = directory.naming_context("defaultNamingContext")
    found = directory.search(base, "Subtree", ldap_filter, ("distinguishedName",), 2)
    if not found:
        raise not_found(identity)
    if len(found) > 1:
        raise BackendError(f"{ambiguity} under '{base}'.",
                           "SambaAD.IdentityNotUnique", "InvalidResult", identity)
    if isinstance(dn := find(found[0], "distinguishedName"), str):
        return dn
    raise BackendError(f"The directory answered the search for '{identity}' without a "
                       "distinguished name.", "SambaAD.ProtocolError", "ProtocolError", identity)


# The distinguished name of the one object an account name belongs to, found
# the way Windows resolves -Identity: a sAMAccountName search of the domain.
def account_reference(identity: str, spec: ClassSpec, directory: DirectoryClient) -> str:
    return single_match(
        directory, account_filter(identity, spec), identity,
        f"The account name '{identity}' matches more than one object of class "
        f"'{spec.object_class}'")


# The filter an account name implies for this cmdlet's class. A computer's
# sAMAccountName ends in '$', which Windows lets the caller leave out.
def account_filter(identity: str, spec: ClassSpec) -> str:
    value = escape_value(identity)
    names = f"(sAMAccountName={value})"
    if spec.account_suffix and not identity.endswith(spec.account_suffix):
        names = f"(|{names}(sAMAccountName={value}{escape_value(spec.account_suffix)}))"
    refused = "".join(f"(!(objectClass={escape_value(name)}))" for name in spec.excluded)
    return f"(&(objectClass={escape_value(spec.object_class)}){refused}{names})"


# Reads the object a reference names, and returns the reference that answered
# with what it holds. A forest can hold one well-known SID on two objects, and
# Samba then answers <SID=...> as naming none: the domain's own object is the
# one meant, and a search of the domain finds it.
def read_by_reference(directory: DirectoryClient, reference: str, fetch: Sequence[str],
                      identity: str) -> tuple[str, Mapping[str, object]]:
    try:
        return reference, directory.get_by_dn(reference, fetch)
    except Exception as error:
        held = SID_REFERENCE.fullmatch(reference)
        if held is None or not is_missing(error):
            raise
    domain_dn = single_match(directory, f"(objectSid={held.group(1).upper()})", identity,
                             f"The SID '{identity}' is held by more than one object")
    return domain_dn, directory.get_by_dn(domain_dn, fetch)
