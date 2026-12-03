#!/bin/sh
#
# Builds and lints the package in a debian:stable container, from the checkout
# mounted at the working directory, with tools/build_deb.sh, which leaves the
# package in dist/. CI runs it as:
#
#   docker run --rm -v "$PWD:/src" -w /src debian:stable sh tests/package/ci_build.sh
#
# The build dependencies come from debian/control itself, so one missing there
# fails the build; the .NET SDK and PowerShell come from Microsoft's repository,
# added first as docs/packaging.md documents. lintian fails on any warning but
# the one docs/packaging.md justifies by name. The module folder is also left
# in build/module/SambaAD, for the installation tests that follow.

set -eu
export DEBIAN_FRONTEND=noninteractive

apt-get update
apt-get install -y --no-install-recommends ca-certificates curl lintian
. /etc/os-release
curl -fsSLo /tmp/packages-microsoft-prod.deb \
    "https://packages.microsoft.com/config/debian/${VERSION_ID}/packages-microsoft-prod.deb"
dpkg -i /tmp/packages-microsoft-prod.deb
apt-get update
apt-get build-dep -y --no-install-recommends ./
rm -rf dist
sh tools/build_deb.sh
sh tools/build_module.sh
lintian --fail-on error,warning --display-info \
    --suppress-tags initial-upload-closes-no-bugs dist/samba-powershell_*.deb
