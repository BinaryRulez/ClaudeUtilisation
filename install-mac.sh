#!/bin/bash
# ClaudeUtilisation for macOS: install or update in one command.
#   curl -fsSL https://github.com/BinaryRulez/ClaudeUtilisation/releases/latest/download/install-mac.sh | bash
# Installs into ~/Applications (no administrator password), replaces a running copy and starts it.
set -euo pipefail
REPO="BinaryRulez/ClaudeUtilisation"
URL="https://github.com/$REPO/releases/latest/download/ClaudeUtilisation-macOS.zip"
DEST_DIR="$HOME/Applications"
APP="$DEST_DIR/ClaudeUtilisation.app"

if [ "$(uname -s)" != "Darwin" ]; then echo "This installer is for macOS. On Windows use install.ps1." >&2; exit 1; fi
major="$(sw_vers -productVersion | cut -d. -f1)"
if [ "$major" -lt 13 ]; then echo "ClaudeUtilisation needs macOS 13 Ventura or later." >&2; exit 1; fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
echo "Downloading ClaudeUtilisation…"
curl -fsSL "$URL" -o "$work/app.zip"
ditto -x -k "$work/app.zip" "$work"
[ -d "$work/ClaudeUtilisation.app" ] || { echo "The download has no ClaudeUtilisation.app." >&2; exit 1; }

# Close the running copy, if any, before replacing it.
if pgrep -qx ClaudeUtilisation; then
  osascript -e 'tell application id "io.github.binaryrulez.ClaudeUtilisation" to quit' >/dev/null 2>&1 || true
  for _ in $(seq 1 20); do pgrep -qx ClaudeUtilisation || break; sleep 0.3; done
  pkill -x ClaudeUtilisation 2>/dev/null || true
fi

mkdir -p "$DEST_DIR"
rm -rf "$APP"
mv "$work/ClaudeUtilisation.app" "$APP"
# Downloaded with curl, so not quarantined; cleared anyway in case the zip came from a browser.
xattr -dr com.apple.quarantine "$APP" 2>/dev/null || true

version="$(defaults read "$APP/Contents/Info.plist" CFBundleShortVersionString 2>/dev/null || echo '?')"
open "$APP"
echo "ClaudeUtilisation $version is installed in $APP and running in the menu bar."
echo "It starts with your session; menu › Quit removes that, menu › Uninstall removes everything."
