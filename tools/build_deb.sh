#!/bin/sh
#
# Builds the samba-powershell Debian package from this checkout and leaves it
# in dist/:
#
#   sh tools/build_deb.sh
#
# It needs no root. The build runs in a temporary copy of the checkout, made
# under dist/ so that it is on the checkout's own file system whatever the
# system's temporary directory allows. It leaves nothing else behind, in the
# tree or beside it, whether it succeeds or fails, and the clean step of a
# Debian build, which removes work files such as *.orig, *.rej and editor
# backups, never runs on the checkout itself. The build dependencies are the
# ones debian/control names; when one is missing it says which and how to
# install them, before anything is built. The repository's test suite runs as
# part of the build, unless DEB_BUILD_OPTIONS=nocheck is set. The Debian tools
# cannot build under a path that holds a space. Install the result with:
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
mkdir -p dist
WORK=$(mktemp -d "$ROOT/dist/.build.XXXXXX")
trap 'rm -rf "$WORK"; rmdir "$ROOT/dist" 2>/dev/null || true' EXIT
trap 'exit 1' HUP INT TERM

# dpkg-buildpackage writes its results beside the tree it builds, here inside
# the temporary directory. The copy leaves out the repository's history and
# dist/, which the build does not read; it goes through a file, so that a
# source the copy could not read stops the build instead of dropping out of it.
mkdir "$WORK/samba-powershell"
tar -c --exclude=./.git --exclude=./dist --exclude=./build -f "$WORK/source.tar" .
tar -x -C "$WORK/samba-powershell" -f "$WORK/source.tar"
rm -f "$WORK/source.tar"
(cd "$WORK/samba-powershell" && dpkg-buildpackage -us -uc -b)

deb="dist/samba-powershell_${version}_all.deb"
mv "$WORK"/samba-powershell_"$version"_* dist/
[ -f "$deb" ] || fail "the build left no $deb"
dpkg-deb --info "$deb"
dpkg-deb --contents "$deb"
echo "build_deb: built $ROOT/$deb"
