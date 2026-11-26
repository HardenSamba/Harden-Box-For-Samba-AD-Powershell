#!/bin/sh
#
# Builds the samba-powershell Debian package from this checkout and leaves it
# in dist/, with nothing left behind in the tree or beside it:
#
#   sh tools/build_deb.sh
#
# It needs no root. The build dependencies are the ones debian/control names;
# when one is missing it says which and how to install them, before anything
# is built. The repository's test suite runs as part of the build, unless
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
# dpkg-buildpackage writes beside the checkout; anything of this version there
# already is not this build's and is left alone rather than swept into dist/.
for stale in ../samba-powershell_"$version"_*; do
    [ ! -e "$stale" ] || fail "$stale is in the way; move it first"
done

dpkg-buildpackage -us -uc -b
mkdir -p dist
mv ../samba-powershell_"$version"_* dist/
dh_clean

deb="dist/samba-powershell_${version}_all.deb"
[ -f "$deb" ] || fail "the build left no $deb"
dpkg-deb --info "$deb"
dpkg-deb --contents "$deb"
echo "build_deb: built $ROOT/$deb"
