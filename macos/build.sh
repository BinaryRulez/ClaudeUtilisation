#!/bin/bash
# Builds ClaudeUtilisation.app (universal: Apple Silicon + Intel) and ClaudeUtilisation-macOS.zip.
# Usage: macos/build.sh VERSION OUTPUT_DIR
set -euo pipefail
VERSION="${1:?version}"
OUT="${2:?output dir}"
HERE="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "$OUT"
OUT="$(cd "$OUT" && pwd)"

cd "$HERE"
swift build -c release --arch arm64 --arch x86_64
BIN="$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)/ClaudeUtilisation"

APP="$OUT/ClaudeUtilisation.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/ClaudeUtilisation"
sed "s/__VERSION__/$VERSION/g" Resources/Info.plist > "$APP/Contents/Info.plist"

# App icon: the five-column icon itself, rendered by the app's self-test at every size.
ICONSET="$(mktemp -d)/AppIcon.iconset"
mkdir -p "$ICONSET"
SAMPLES="$(mktemp -d)"
"$APP/Contents/MacOS/ClaudeUtilisation" --self-test "$SAMPLES" >/dev/null || true
if [ -f "$SAMPLES/icon-sample-36.png" ]; then
  for s in 16 32 128 256 512; do
    sips -z $s $s "$SAMPLES/icon-sample-36.png" --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
    d=$((s * 2))
    sips -z $d $d "$SAMPLES/icon-sample-36.png" --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
  done
  iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"
fi

# Ad-hoc signature: required to run on Apple Silicon. The app is not notarized.
codesign --force --deep --sign - "$APP"
codesign --verify --verbose "$APP"

rm -f "$OUT/ClaudeUtilisation-macOS.zip"
ditto -c -k --keepParent "$APP" "$OUT/ClaudeUtilisation-macOS.zip"
lipo -info "$APP/Contents/MacOS/ClaudeUtilisation"
echo "Built $APP ($VERSION)"
