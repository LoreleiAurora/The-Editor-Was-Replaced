#!/bin/bash
# Assemble the Thunderstore package zip: dist/TheEditorWasReplaced.zip.
# Requires: manifest.json, CHANGELOG.md, README.md, assets/icon.png at the
# repo root; builds the DLL first and verifies versions agree.
set -euo pipefail
cd "$(dirname "$0")/.."

CONFIG="${CONFIG:-Release}"
STAGING="dist/staging"
ZIP="dist/The_Editor_Was_Replaced.zip"

dotnet build -c "$CONFIG" --nologo
DLL="bin/$CONFIG/net46/TheEditorWasReplaced.dll"
[ -f "$DLL" ] || { echo "FAIL: $DLL not built" >&2; exit 1; }

# manifest and plugin must claim the same version
PLUGIN_VERSION=$(grep -oE '"[0-9]+\.[0-9]+\.[0-9]+"' src/Core/PluginInfo.cs | head -1 | tr -d '"')
MANIFEST_VERSION=$(python3 -c "import json; print(json.load(open('manifest.json'))['version_number'])")
[ "$PLUGIN_VERSION" = "$MANIFEST_VERSION" ] || {
  echo "FAIL: manifest version $MANIFEST_VERSION != PluginInfo version $PLUGIN_VERSION" >&2
  exit 1
}
python3 tools/make-icon.py assets/icon.png >/dev/null

rm -rf dist
mkdir -p "$STAGING/plugins"
cp manifest.json README.md CHANGELOG.md "$STAGING/"
cp assets/icon.png "$STAGING/icon.png"
cp "$DLL" "$STAGING/plugins/"

# files must sit at the root of the zip, so zip from inside staging
(
  cd "$STAGING"
  zip -q -r "../$(basename "$ZIP")" .
)
rm -rf "$STAGING"
echo "[OK] Package ready: $ZIP"
