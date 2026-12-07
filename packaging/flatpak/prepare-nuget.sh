#!/usr/bin/env bash
# Restore all NuGet packages into ./nuget-packages so the flatpak build can
# run fully offline: the directory is mounted into the flatpak-builder sandbox
# as the only NuGet source. Incremental - re-running only fetches what is new.
#
# The restore must be RID-specific (-r linux-x64): a self-contained publish
# pulls Microsoft.NETCore.App.Runtime.linux-x64 and
# Microsoft.AspNetCore.App.Runtime.linux-x64 from NuGet - the official SDK
# tarball bundles only the ref packs and the apphost pack, never the runtime
# packs. A plain RID-less restore fills the feed without them and the
# sandboxed restore fails NU1101.
#
# The host SDK must match the SDK module pinned in the manifest (its version
# selects the runtime pack versions); build-flatpak.sh checks this.
set -euo pipefail
cd "$(dirname "$0")/../.."

FEED="$(cd packaging/flatpak && pwd)/nuget-packages"
dotnet restore VRCDollyManager/VRCDollyManager.csproj \
    -r linux-x64 --use-current-runtime \
    -p:NuGetAudit=false \
    --packages "$FEED"
echo "Feed ready: $FEED ($(du -sh "$FEED" | cut -f1))"
