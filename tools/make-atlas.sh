#!/bin/sh
# Rebuilds assets/icons-atlas.png: montages the icon PNGs (tile order must
# match the start of DocsIcons._names) and fills the two cells after the
# montage with the drawn Run/Stop icons (normalize-atlas.py).
set -e
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
cd "$SCRIPT_DIR/../assets"
magick montage \
  plus.png caret-down.png caret-up.png xmark.png rotate.png search.png \
  trash.png chevron-right.png folder.png terminal.png \
  -tile 3x4 -geometry 256x256+0+0 -background none \
  -define png:compression-filter=0 -define png:color-type=6 \
  icons-atlas.png
python3 "$SCRIPT_DIR/normalize-atlas.py" "$SCRIPT_DIR/../assets/icons-atlas.png" 10
echo "built assets/icons-atlas.png ($(sips -g pixelWidth -g pixelHeight icons-atlas.png | tr '\n' ' '))"
