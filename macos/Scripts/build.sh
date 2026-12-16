#!/bin/bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
APP="$ROOT/build/Macdows Switcher.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$ROOT/Resources/Info.plist" "$APP/Contents/Info.plist"
cp "$ROOT/Resources/OS-Switcher-Icon.icns" "$APP/Contents/Resources/"
xcrun swiftc -parse-as-library -swift-version 5 \
  -framework SwiftUI -framework AppKit -framework Foundation \
  "$ROOT/Sources/MacdowsSwitcherApp.swift" \
  -o "$APP/Contents/MacOS/Macdows Switcher"
chmod +x "$APP/Contents/MacOS/Macdows Switcher"
echo "Built: $APP"
