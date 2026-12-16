#!/bin/bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
APP_SRC="$ROOT/build/Macdows Switcher.app"
APP_DST="$HOME/Applications/Macdows Switcher.app"
OLD_APP="$HOME/Applications/OS Switcher.app"
AGENT="$HOME/Library/LaunchAgents/com.os-switcher.app.plist"

if [[ ! -d "$APP_SRC" ]]; then
  echo "App not built. Run Scripts/build.sh first."
  exit 1
fi

mkdir -p "$HOME/Applications" "$HOME/Library/LaunchAgents"
launchctl bootout "gui/$(id -u)" "$AGENT" 2>/dev/null || true
rm -rf "$APP_DST" "$OLD_APP"
ditto "$APP_SRC" "$APP_DST"

sed "s|__APP_PATH__|$APP_DST|g" \
  "$ROOT/Resources/com.os-switcher.app.plist.template" > "$AGENT"
/usr/libexec/PlistBuddy -c "Print" "$AGENT" >/dev/null

launchctl bootstrap "gui/$(id -u)" "$AGENT"
launchctl enable "gui/$(id -u)/com.os-switcher.app"

echo "Installed: $APP_DST"
echo "LaunchAgent: $AGENT"
echo "It will start automatically at your next login; launching it now."
open "$APP_DST"
