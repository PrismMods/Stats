#!/bin/bash
# Build and install into the game: deploy.sh [UMM|ML]
# UMM (the default) is for Unity Mod Manager and Celestine, ML for MelonLoader.
set -e
cd "$(dirname "$0")"
source tools/payload.sh
GAME_DIR="${ADOFAI_ROOT:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice}"
LOADER="${1:-UMM}"
CONFIG="${CONFIG:-Debug}"
PRISMLIB_ROOT="${PRISMLIB_ROOT:-../PrismLib}"
"$PRISMLIB_ROOT/tools/check-vendored.sh" "$PWD"/Stats/Util/{PrismBootstrap,PrismGate,PrismShortcut,PrismModHost}.cs
dotnet build Stats/Stats.csproj -c "$CONFIG" -p:LoaderTarget="$LOADER" -v quiet
if [ "$LOADER" = ML ]; then
    stage_ml "$GAME_DIR" "$CONFIG"
    echo "Installed $GAME_DIR/Mods/Stats.dll"
else
    # MelonLoader's UMM support reads UMMMods/, everything else Mods/.
    MODS="$GAME_DIR/Mods"
    ls "$GAME_DIR"/UMMMods/*/Info.json >/dev/null 2>&1 && MODS="$GAME_DIR/UMMMods"
    stage_umm "$MODS" "$CONFIG"
    echo "Installed $MODS/Stats"
fi
