#!/bin/bash
set -euo pipefail
AGENT="$HOME/Library/LaunchAgents/com.os-switcher.app.plist"
APP="$HOME/Applications/Macdows Switcher.app"
OLD_APP="$HOME/Applications/OS Switcher.app"
launchctl bootout "gui/$(id -u)" "$AGENT" 2>/dev/null || true
rm -f "$AGENT"
rm -rf "$APP" "$OLD_APP"
echo "Macdows Switcher macOS app and login LaunchAgent removed."
