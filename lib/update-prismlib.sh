#!/usr/bin/env bash
# Refresh the DLLs Stats builds against and ships, to the latest published PrismLib release:
#   PrismLib.UI.dll  the pages (Toolkit/Reel) and the shared input gate
#   Facet.<n>.dll    the engine PrismLib.UI stands on
# Not PrismLib.dll, which the other Prism mods ship as PrismLib.bundle: nothing in Stats uses it.
set -euo pipefail
cd "$(dirname "$0")"
FEED=$(curl -fsS https://raw.githubusercontent.com/PrismMods/PrismLib/main/prismlib.json)
VER=$(jq -r .version <<<"$FEED")
FACET=$(jq -r '.facet.name // empty' <<<"$FEED")
# The feed's name becomes a path here: only Facet.<major>.<minor>.dll, never one that leaves lib/.
[[ "$FACET" =~ ^Facet\.[0-9]+\.[0-9]+\.dll$ ]] || { echo "feed $VER names Facet '$FACET'; refusing" >&2; exit 1; }

# Both are fetched and checked against the feed before either replaces the old one: this is code
# that ships to players, and a half-updated lib/ would pair one release's PrismLib.UI with
# another's Facet.
trap 'rm -f PrismLib.UI.dll.tmp "$FACET.tmp"' EXIT
fetch() { # url sha256 file
    curl -fsSLo "$3.tmp" "$1"
    if [ "$(shasum -a 256 "$3.tmp" | cut -d' ' -f1)" != "$2" ]; then
        echo "SHA-256 mismatch for $3 (feed $VER); kept the old copies" >&2
        exit 1
    fi
}
fetch "$(jq -r .ui.url <<<"$FEED")" "$(jq -r .ui.sha256 <<<"$FEED")" PrismLib.UI.dll
fetch "$(jq -r .facet.url <<<"$FEED")" "$(jq -r .facet.sha256 <<<"$FEED")" "$FACET"
for f in PrismLib.UI.dll "$FACET"; do mv "$f.tmp" "$f"; done
echo "PrismLib.UI + Facet now $VER"
