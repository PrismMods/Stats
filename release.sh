#!/bin/bash
# Check and package Stats: Stats-<version>.zip for Unity Mod Manager and Celestine, ML-Stats-<version>.zip
# for MelonLoader. Nothing is published; the steps for that are printed at the end.
#   ./release.sh            the current version
#   ./release.sh <version>  also stamp <version> everywhere, and the update feed (repository.json)
# Ships the latest PUBLISHED PrismLib (lib/update-prismlib.sh): release PrismLib first. To try the
# packaging with whatever is in lib/ now, run with STATS_LOCAL_PRISMLIB=1; never publish those zips.
set -euo pipefail
cd "$(dirname "$0")"
source tools/payload.sh
VERSION="${1:-$(jq -r .Version Info.json)}"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[ab][0-9]+)?$ ]] || { echo "usage: ./release.sh [X.Y.Z[-aN|-bN]]   (got '$VERSION')" >&2; exit 2; }
PRISMLIB_ROOT="${PRISMLIB_ROOT:-../PrismLib}"
LOCAL="${STATS_LOCAL_PRISMLIB:-0}"
[ "$LOCAL" = 0 ] || [ -z "${1:-}" ] || { echo "a version is only stamped with the published PrismLib" >&2; exit 2; }

"$PRISMLIB_ROOT/tools/check-vendored.sh" "$PWD"/Stats/Util/{PrismBootstrap,PrismGate,PrismShortcut,PrismModHost}.cs
if [ "$LOCAL" = 0 ]; then
    lib/update-prismlib.sh
    # Checked before anything is stamped: Stats' pages are PrismLib.UI's Reel, which came after 1.1.3.0.
    # Not grep -q: it stops reading early, monodis then fails, and pipefail takes that for a missing Reel.
    monodis --typedef lib/PrismLib.UI.dll | grep 'Toolkit\.ReelStage' > /dev/null \
        || { echo "The published PrismLib has no Reel yet: release PrismLib first. Nothing was stamped." >&2; exit 1; }
fi

if [ -n "${1:-}" ]; then
    perl -pi -e "s/(Assembly(?:File)?Version\(\")[^\"]*/\${1}${VERSION%%-*}.0/" Stats/Properties/AssemblyInfo.cs
    perl -pi -e "s/(MelonInfo\(typeof\(Stats\.LoaderMl\), \"Stats\", \")[^\"]*/\${1}$VERSION/" Stats/LoaderMl.cs
    jq --arg v "$VERSION" '.Version = $v' Info.json > Info.json.tmp && mv Info.json.tmp Info.json
    jq --arg v "$VERSION" --arg u "https://github.com/PrismMods/Stats/releases/download/v$VERSION/Stats-$VERSION.zip" \
        '.Releases[0].Version = $v | .Releases[0].DownloadUrl = $u' repository.json > repository.json.tmp && mv repository.json.tmp repository.json
    echo "stamped $VERSION"
fi

./test.sh
for T in UMM ML; do
    dotnet build Stats/Stats.csproj -c Release --no-incremental -p:LoaderTarget=$T -v quiet
done

# A zip with the wrong DLL in it would not load at all, and the updater goes by MelonInfo's version.
# A 10-character version is stored behind a length byte that is a newline, which grep would stop at.
UMM=Stats/bin/Release/Stats.dll ML=Stats/bin/ml/Release/Stats.dll
has() { LC_ALL=C tr '\n' '.' < "$1" | LC_ALL=C grep -aE "$2" > /dev/null; }
fail() { echo "FAIL: $*" >&2; exit 1; }
has $UMM UnityModManager && ! has $UMM MelonLoader || fail "$UMM is not the UMM build"
! has $UMM ToggleDemo && ! has $ML ToggleDemo || fail "built with the demo button"
has $ML MelonLoader && ! has $ML UnityModManager || fail "$ML is not the MelonLoader build"
has $ML "Stats.${VERSION//./\\.}.PrismMods" || fail "LoaderMl.cs does not say $VERSION"
for d in $UMM $ML; do ! has $d SelfTest || fail "$d contains the self-test"; done

STAGE=$(mktemp -d)
trap 'rm -rf "$STAGE"' EXIT
stage_umm "$STAGE/umm" Release
stage_ml "$STAGE/ml" Release
ZIP="Stats-$VERSION.zip"
rm -f "$ZIP" "ML-$ZIP"
(cd "$STAGE/umm" && zip -qr "$OLDPWD/$ZIP" Stats)
(cd "$STAGE/ml" && zip -qr "$OLDPWD/ML-$ZIP" Mods)
"$PRISMLIB_ROOT/tools/check-mlzip.sh" "ML-$ZIP" Stats

echo "built $ZIP and ML-$ZIP"
[ "$LOCAL" = 0 ] || { echo "with the PrismLib in lib/, for a test only: do not publish these"; exit 0; }
cat <<TXT
To publish: commit as "release: $VERSION", then
  git tag v$VERSION && git push origin main v$VERSION
  gh release create v$VERSION $ZIP ML-$ZIP --repo PrismMods/Stats --verify-tag --prerelease --title "Stats $VERSION" --notes-file RELEASE_NOTES.md
TXT
