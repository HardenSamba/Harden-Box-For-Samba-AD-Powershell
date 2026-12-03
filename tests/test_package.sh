#!/bin/sh
#
# Installs, exercises and removes samba-powershell the documented ways, as
# root, on a disposable Debian system that has PowerShell and python3-yaml
# installed and no samba-powershell, from a checkout where tools/build_module.sh
# has built the module:
#
#   sh tests/test_package.sh deb dist/samba-powershell_<version>_all.deb
#   sh tests/test_package.sh coexist dist/samba-powershell_<version>_all.deb
#   sh tests/test_package.sh standalone
#
# deb installs the package and standalone runs Install-SambaAD.ps1 for every
# user. Each checks, as root and as the unprivileged user nobody, that the
# cmdlets complete and resolve in a fresh pwsh with no Import-Module and that
# the module is listed where it belongs; that every path the installation
# added, maintainer scripts included, is declared in MODULE.yaml; and that
# removal adds nothing the system did not have before. coexist installs the
# package over a standalone module and checks the hand-over: what was there is
# left and reported, its own removal says how to link the packaged module, and
# the system ends as it began. Installations run under umask 077, the
# strictest a hardened system uses.

set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
LINK=/usr/local/share/powershell/Modules/SambaAD
TARGET=/usr/share/samba-powershell/Modules/SambaAD
WORK=$(mktemp -d)
chmod 0755 "$WORK"
trap 'rm -rf "$WORK"' EXIT
unset SAMBA_AD_SERVER || true
export DEBIAN_FRONTEND=noninteractive

fail() {
    echo "test_package: $*" >&2
    exit 1
}

# Every path under the trees an installation may write, less the package
# manager's own state and the logs and caches any command leaves.
snapshot() {
    find /usr /etc /opt /srv /var \( -path /var/lib/dpkg -o -path /var/lib/apt \
        -o -path /var/cache -o -path /var/log -o -path /var/tmp -o -path /var/backups \
        -o -name __pycache__ \) -prune -o -print 2>/dev/null | LC_ALL=C sort
}

# The paths added since the snapshot taken into the named file.
added_since() {
    snapshot | LC_ALL=C comm -13 "$1" -
}

# The id the first refusal of a read with no server carries: the module stops
# before contacting anything.
expected_error() {
    echo ActiveDirectoryCmdlet:SambaAD.ServerRequired
}

# Runs the module check in a fresh pwsh as root, then as the user nobody, who
# can only read what the installation made readable to everyone.
check_module() {
    pwsh -NoProfile -NonInteractive -File "$ROOT/tests/package/check_module.ps1" \
        -ModuleBase "$1" -ExpectedErrorId "$(expected_error)"
    home=$(mktemp -d "$WORK/nobody.XXXXXX")
    cp "$ROOT/tests/package/check_module.ps1" "$home/"
    chown -R nobody "$home"
    runuser -u nobody -- env HOME="$home" pwsh -NoProfile -NonInteractive \
        -File "$home/check_module.ps1" -ModuleBase "$1" -ExpectedErrorId "$(expected_error)" \
        || fail "the unprivileged user nobody cannot use the module at $1"
}

check_declared() {
    python3 -c 'import yaml' 2>/dev/null || fail "python3-yaml is required"
    python3 "$ROOT/tests/package_paths.py" "$ROOT/MODULE.yaml" \
        || fail "a path above was written but MODULE.yaml does not declare it"
}

assert_restored() {
    left=$(added_since "$1")
    [ -z "$left" ] || fail "removal left behind: $left"
    named=$(find /usr /etc \( -name '*samba-powershell*' -o -name '*samba_powershell*' \
        -o -name 'samba-ad-backend*' -o -name SambaAD \) -print 2>/dev/null)
    [ -z "$named" ] || fail "removal left behind: $named"
}

check_relationships() {
    depends=$(dpkg-deb -f "$1" Depends)
    echo "$depends" | grep -Eq '(^|, )powershell \(>= 7\.4\)($|,)' \
        || fail "Depends lacks powershell (>= 7.4): $depends"
    echo "$depends" | grep -q libgssapi-krb5-2 || fail "Depends lacks libgssapi-krb5-2: $depends"
    if echo "$depends" | grep -Eq 'python3|samba-adws'; then
        fail "Depends names a package the module does not need on this machine: $depends"
    fi
}

install_deb() {
    (umask 077 && apt-get install -y --no-install-recommends "$1") >"$WORK/apt.log" 2>&1 \
        || { cat "$WORK/apt.log"; fail "apt-get could not install $1"; }
}

deb_mode() {
    deb=$(readlink -f "$1")
    check_relationships "$deb"
    snapshot >"$WORK/before"
    install_deb "$deb"
    { dpkg -L samba-powershell; added_since "$WORK/before"; } | check_declared
    [ "$(readlink "$LINK")" = "$TARGET" ] || fail "postinst did not link $LINK to $TARGET"
    check_module "$LINK"
    if pwsh -NoProfile -NonInteractive -File "$ROOT/Install-SambaAD.ps1" >"$WORK/standalone.log" 2>&1; then
        fail "Install-SambaAD.ps1 ran over the package's link"
    fi
    [ "$(readlink "$LINK")" = "$TARGET" ] || fail "Install-SambaAD.ps1 touched the package's link"
    apt-get remove -y samba-powershell >"$WORK/apt.log" 2>&1
    if [ -L "$LINK" ] || [ -e "$LINK" ]; then
        fail "apt-get remove left $LINK"
    fi
    apt-get purge -y samba-powershell >"$WORK/apt.log" 2>&1
    assert_restored "$WORK/before"
    echo "test_package: the package installs, works, declares its writes and removes clean"
}

coexist_mode() {
    snapshot >"$WORK/before"
    coexist_standalone "$(readlink -f "$1")"
}

# The same hand-over from a standalone module: postinst leaves the folder and
# names the installer that removes it, and that removal names dpkg-reconfigure.
coexist_standalone() {
    installer="$ROOT/Install-SambaAD.ps1"
    (umask 077 && pwsh -NoProfile -NonInteractive -File "$installer") >/dev/null
    install_deb "$1"
    [ -f "$LINK/SambaAD.dll" ] && [ ! -L "$LINK" ] \
        || fail "postinst replaced the standalone module at $LINK"
    grep -q 'Install-SambaAD.ps1 -Uninstall' "$WORK/apt.log" \
        || fail "postinst did not say how to remove the standalone module it left"
    pwsh -NoProfile -NonInteractive -File "$installer" -Uninstall >"$WORK/standalone.log"
    grep -q 'dpkg-reconfigure' "$WORK/standalone.log" \
        || fail "Install-SambaAD.ps1 -Uninstall did not say how to link the packaged module"
    dpkg-reconfigure samba-powershell
    [ "$(readlink "$LINK")" = "$TARGET" ] || fail "dpkg-reconfigure did not link $LINK"
    check_module "$LINK"
    apt-get purge -y samba-powershell >"$WORK/apt.log" 2>&1
    assert_restored "$WORK/before"
    echo "test_package: the package installs over a standalone module and hands over clean"
}

# Install-SambaAD.ps1 for every user: the standalone module where every pwsh
# looks, with no package.
standalone_mode() {
    installer="$ROOT/Install-SambaAD.ps1"
    snapshot >"$WORK/before"
    (umask 077 && pwsh -NoProfile -NonInteractive -File "$installer")
    (umask 077 && pwsh -NoProfile -NonInteractive -File "$installer")
    added_since "$WORK/before" | check_declared
    [ -f "$LINK/SambaAD.dll" ] && [ ! -L "$LINK" ] \
        || fail "Install-SambaAD.ps1 did not install a standalone module directory"
    check_module "$LINK"
    home=$(mktemp -d "$WORK/nobody.XXXXXX")
    cp "$installer" "$home/"
    chown -R nobody "$home"
    if runuser -u nobody -- env HOME="$home" pwsh -NoProfile -NonInteractive \
            -File "$home/Install-SambaAD.ps1" -Uninstall >"$WORK/nobody.log" 2>&1; then
        fail "Install-SambaAD.ps1 -Uninstall ran as an unprivileged user"
    fi
    grep -q 'needs an administrator' "$WORK/nobody.log" \
        || fail "Install-SambaAD.ps1 -Uninstall as nobody failed otherwise: $(cat "$WORK/nobody.log")"
    check_module "$LINK"
    pwsh -NoProfile -NonInteractive -File "$installer" -Uninstall
    assert_restored "$WORK/before"
    echo "test_package: Install-SambaAD.ps1 installs for every user, works, declares its writes and uninstalls clean"
}

[ "$(id -u)" -eq 0 ] || fail "run as root on a disposable system"

case "${1:-}" in
    deb|coexist)
        [ -n "${2:-}" ] || fail "usage: sh tests/test_package.sh $1 FILE.deb"
        "${1}_mode" "$2"
        ;;
    standalone)
        standalone_mode
        ;;
    *)
        fail "usage: sh tests/test_package.sh deb|coexist FILE.deb | standalone"
        ;;
esac
