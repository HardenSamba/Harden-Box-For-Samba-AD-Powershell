#!/bin/sh
#
# Builds the SambaAD module, the binary module over Active Directory Web
# Services, and assembles it into one folder, by default build/module/SambaAD:
#
#   sh tools/build_module.sh [destination]
#
# It needs the .NET 8 SDK (package dotnet-sdk-8.0 from Microsoft's APT
# repository) and, the first time, access to nuget.org for the reference
# assemblies of PowerShell and of its WCF client, which the module compiles
# against and does not ship: the pwsh that loads it provides them. The folder
# it leaves is the whole module: SambaAD.psd1, SambaAD.dll, the help Get-Help
# reads in en-US/SambaAD.dll-Help.xml, LICENSE and NOTICE.

set -eu

ROOT=$(cd "$(dirname "$0")/.." && pwd)
DESTINATION=${1:-$ROOT/build/module/SambaAD}

fail() {
    echo "build_module: $*" >&2
    exit 1
}

command -v dotnet >/dev/null 2>&1 \
    || fail "dotnet is missing; install the package dotnet-sdk-8.0 from Microsoft's repository, see docs/packaging.md"

export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
OUTPUT=$(mktemp -d)
trap 'rm -rf "$OUTPUT"' EXIT
dotnet build "$ROOT/csharp/SambaAD/SambaAD.csproj" -c Release -o "$OUTPUT" --nologo -v quiet \
    || fail "the build failed"

rm -rf "$DESTINATION"
mkdir -p "$DESTINATION"
install -m 0644 "$OUTPUT/SambaAD.dll" "$DESTINATION/SambaAD.dll"
install -m 0644 "$ROOT/csharp/module/SambaAD.psd1" "$DESTINATION/SambaAD.psd1"
install -d -m 0755 "$DESTINATION/en-US"
install -m 0644 "$ROOT/csharp/module/en-US/SambaAD.dll-Help.xml" "$DESTINATION/en-US/SambaAD.dll-Help.xml"
install -m 0644 "$ROOT/LICENSE" "$DESTINATION/LICENSE"
install -m 0644 "$ROOT/NOTICE" "$DESTINATION/NOTICE"
echo "build_module: built $DESTINATION"
