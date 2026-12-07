#!/usr/bin/env bash
# Build and (optionally) install the Dolly Manager Flatpak.
#
# Prerequisites: flatpak, flatpak-builder, and the flathub remote:
#   flatpak remote-add --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo
#
# Everything is cached aggressively so repeated builds re-download nothing:
#   ./nuget-packages/   offline NuGet feed (prepare-nuget.sh, incremental)
#   ./.flatpak-builder/ download cache (dotnet SDK tarball, ...) + compiled
#                       module cache (keyed by module config hash; unchanged
#                       modules are reused between runs)
#
# Usage:
#   ./build-flatpak.sh            # build (artifacts in ./repo)
#   ./build-flatpak.sh --install  # build and install for the current user
#   ./build-flatpak.sh --no-cache # ignore the module cache (full rebuild)
set -euo pipefail
cd "$(dirname "$0")"

APP_ID=io.github.devnullIsaac.VRCDollyManager
MANIFEST="${APP_ID}.json"

# The manifest pins the .NET SDK used inside the build sandbox. The offline
# NuGet feed is produced by the *host* SDK, and the SDK supplies the apphost
# and runtime pack versions - so a host SDK of a different band fills the feed
# with versions the manifest's SDK will not ask for, and the offline restore
# fails (NU1102). Keep the two on the same version.
WANT_SDK=$(sed -n 's|.*dotnet/Sdk/\([0-9.]*\)/.*|\1|p' "$MANIFEST" | head -1)
HAVE_SDK=$(dotnet --version)
if [[ -n "$WANT_SDK" && "$HAVE_SDK" != "$WANT_SDK" && "${VDM_SKIP_SDK_CHECK:-}" != "1" ]]; then
    cat >&2 <<EOF
Host .NET SDK is $HAVE_SDK, but $MANIFEST pins $WANT_SDK.
Install $WANT_SDK (https://dotnet.microsoft.com/download/dotnet) or bump the
manifest's SDK module URL + sha256 to $HAVE_SDK, then rebuild.
Set VDM_SKIP_SDK_CHECK=1 to build anyway (the offline feed may be incomplete).
EOF
    exit 1
fi

# Offline NuGet feed: restore on the host, exposed to the build sandbox as a local source.
if [[ ! -d nuget-packages || -z "$(ls -A nuget-packages 2>/dev/null)" ]]; then
    echo "No ./nuget-packages feed found; running prepare-nuget.sh ..."
    ./prepare-nuget.sh
fi

# --force-clean only erases the .build export dir; the .flatpak-builder
# download/module cache survives, so it costs nothing.
ARGS=(--force-clean --repo=repo --jobs=4)
for arg in "$@"; do
    case "$arg" in
        --install) ARGS+=(--install --user install-dir) ;;
        --no-cache) ARGS+=(--disable-cache) ;;
        *) echo "Unknown option: $arg" >&2; exit 1 ;;
    esac
done

flatpak-builder "${ARGS[@]}" .build "$MANIFEST"

echo
echo "Built. Bundle exported to ./repo under ${APP_ID}."
echo "Install with:  flatpak install --user ./repo ${APP_ID}"
echo "Run with:      flatpak run ${APP_ID}"
