#!/bin/sh
#
# Stages the SambaAD module the way the PowerShell Gallery ships it, one folder
# Install-Module copies as it is, from the module tools/build_module.sh built:
#
#   sh tools/build_gallery_module.sh [destination]
#
# The destination's last component must stay SambaAD: PowerShell finds a module
# by its folder name. Files are written readable by everyone whatever the umask.

set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
DEST=${1:-$ROOT/dist/gallery/SambaAD}
BUILT=$ROOT/build/module/SambaAD

[ -f "$BUILT/SambaAD.dll" ] || sh "$ROOT/tools/build_module.sh" "$BUILT"
rm -rf "$DEST"
mkdir -p "$DEST"
cp "$BUILT/SambaAD.psd1" "$BUILT/SambaAD.dll" "$BUILT/LICENSE" "$BUILT/NOTICE" "$DEST/"
mkdir -p "$DEST/en-US"
cp "$BUILT/en-US/SambaAD.dll-Help.xml" "$DEST/en-US/"
find "$DEST" -type d -exec chmod 0755 {} +
find "$DEST" -type f -exec chmod 0644 {} +
echo "$DEST"
