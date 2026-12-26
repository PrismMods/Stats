# Sourced by deploy.sh and release.sh, run from the repo root: the files each build ships.

# stage_umm <mods root> <config>, stage_ml <game folder> <config>
stage_umm() {
    mkdir -p "$1/Stats"
    cp "Stats/bin/$2/Stats.dll" Info.json lib/PrismLib.UI.dll lib/Facet.0.2.dll "$1/Stats/"
}
# MelonLoader and PrismLib's SyncUi find PrismLib.UI and Facet only in this exact folder, below a
# manifest.json: see Libs in PrismModHost.cs. PrismLib's tools/check-mlzip.sh tests a zip for it.
stage_ml() {
    local files="$1/Mods/StatsFiles"
    mkdir -p "$files/Runtime/versions/UserLibs"
    cp lib/PrismLib.UI.dll lib/Facet.0.2.dll "$files/Runtime/versions/UserLibs/"
    echo '{ "name": "Stats" }' > "$files/manifest.json"
    cp "Stats/bin/ml/$2/Stats.dll" "$1/Mods/"
}
