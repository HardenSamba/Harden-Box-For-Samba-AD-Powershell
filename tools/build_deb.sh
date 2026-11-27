#!/bin/sh
#
# Builds the samba-powershell Debian package from this checkout and leaves it
# in dist/:
#
#   sh tools/build_deb.sh
#
# It needs no root. The build runs in a temporary copy of the checkout, so it
# leaves nothing else behind, in the tree or beside it, whether it succeeds or
# fails, and the clean step of a Debian build, which removes work files such as
# *.orig, *.rej and editor backups, never runs on the checkout itself. The
# build dependencies are the ones debian/control names; when one is missing it
# says which and how to install them, before anything is built. The
# repository's test suite runs as part of the build, unless
# DEB_BUILD_OPTIONS=nocheck is set. Install the result with:
#
#   sudo apt install ./dist/samba-powershell_<version>_all.deb

set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
cd "$ROOT"

fail() {
    echo "build_deb: $*" >&2
    exit 1
}

command -v dpkg-buildpackage >/dev/null 2>&1 \
    || fail "dpkg-buildpackage is missing; run: sudo apt install build-essential debhelper dh-python pybuild-plugin-pyproject python3-all python3-setuptools python3-pytest"
missing=$(dpkg-checkbuilddeps 2>&1) \
    || fail "$missing; run: sudo apt build-dep ./"

version=$(dpkg-parsechangelog -S Version)
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
trap 'exit 1' HUP INT TERM

# dpkg-buildpackage writes its results beside the tree it builds, here inside
# the temporary directory. The copy leaves out the repository's history and
# earlier results, which the build does not read.
mkdir "$WORK/samba-powershell"
tar -c --exclude=./.git --exclude=./dist -f - . | tar -x -C "$WORK/samba-powershell" -f -
(cd "$WORK/samba-powershell" && dpkg-buildpackage -us -uc -b)

deb="dist/samba-powershell_${version}_all.deb"
mkdir -p dist
mv "$WORK"/samba-powershell_"$version"_* dist/
[ -f "$deb" ] || fail "the build left no $deb"
dpkg-deb --info "$deb"
dpkg-deb --contents "$deb"
echo "build_deb: built $ROOT/$deb"
