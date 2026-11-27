"""How an -Identity value becomes the reference a read reaches the wire with."""

from __future__ import annotations

from samba_powershell.client_protocol import DirectoryClient
from samba_powershell.errors import BackendError
from samba_powershell.identity import (
    CONTROL_CHARACTER,
    DISTINGUISHED_NAME,
    ESCAPED_NUL,
    EXTENDED_REFERENCE,
    bare_guid,
    classify_identity,
    is_valid_dn,
)
from samba_powershell.lookup import account_reference
from samba_powershell.object_classes import ClassSpec


# The reference one identity reaches the wire with: a SID or GUID as the <SID=>
# or <GUID=> form the directory resolves itself, a distinguished name as it is
# once well formed, and an account name through a search.
def wire_reference(identity: str, spec: ClassSpec, directory: DirectoryClient) -> str:
    reference = local_reference(identity, spec)
    if reference is None:
        return account_reference(identity, spec, directory)
    return reference


# The reference of an identity that needs no directory to become one, or None
# for an account name, which only a search resolves. What it refuses needs no
# directory either, so a malformed identity is reported as such whether or not
# the controller can be reached.
def local_reference(identity: str, spec: ClassSpec) -> str | None:
    refuse_control(identity)
    if EXTENDED_REFERENCE.fullmatch(identity):
        return identity
    kind = classify_identity(identity)
    if kind == "objectSid":
        return f"<SID={identity.upper()}>"
    if kind == "objectGUID":
        return f"<GUID={bare_guid(identity)}>"
    if kind == "distinguishedName":
        return checked_dn(identity)
    if spec.account_names:
        return None
    raise BackendError(f"'{identity}' is neither a distinguished name, a GUID nor a SID, "
                       "which is what Get-ADObject takes; use Get-ADUser, Get-ADComputer "
                       "or Get-ADGroup for an account name.",
                       "SambaAD.IdentityNotResolvable", "InvalidArgument", identity)


# Refuses an identity holding a control character, or a distinguished name
# holding a NUL written as the pair \00: none of the forms can, and the
# directory compares only up to a NUL, so a suffix would be silently dropped.
def refuse_control(identity: str) -> None:
    escaped = DISTINGUISHED_NAME.match(identity) and ESCAPED_NUL.search(identity)
    if CONTROL_CHARACTER.search(identity) or escaped:
        raise BackendError(
            f"Identity {identity!r} contains a control character, which no account name, "
            "GUID, SID or distinguished name holds.",
            "SambaAD.InvalidIdentity", "InvalidArgument", identity)


# Refuses a malformed distinguished name before it travels, naming the value.
def checked_dn(identity: str) -> str:
    if is_valid_dn(identity):
        return identity
    raise BackendError(
        f"'{identity}' is not a valid distinguished name: every component needs an "
        "attribute, an equals sign and a value, as in CN=Jane Doe,CN=Users,DC=example,DC=com.",
        "SambaAD.InvalidIdentity",
        "InvalidArgument",
        identity,
    )
