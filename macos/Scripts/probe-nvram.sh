#!/bin/bash
# Read-only diagnostic for the OS Switcher boot variables.
# Does not write NVRAM and does not restart.
set -u

GUID="8BE4DF61-93CA-11D2-AA0D-00E098032B8C"
NVRAM="/usr/sbin/nvram"

echo "--- BootOrder ---"
"$NVRAM" "$GUID:BootOrder" 2>&1 || true

echo "--- BootNext ---"
"$NVRAM" "$GUID:BootNext" 2>&1 || true

echo "--- OpenCore private OCBtOrder (diagnostic) ---"
"$NVRAM" "4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtOrder" 2>&1 || true

echo "--- OpenCore private OCBtNext (diagnostic) ---"
"$NVRAM" "4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext" 2>&1 || true
