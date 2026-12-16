# Macdows Switcher

Macdows Switcher is a small Windows tray app and macOS menu-bar app for
choosing the next boot target on an OpenCore-based Windows/macOS dual-boot
machine.

Version: **0.3.0**

## Features

- Choose Windows or macOS, confirm, set a one-shot next boot target, verify it,
  and restart.
- Windows: resolves the firmware boot entries dynamically through BCDEdit and
  uses a UAC-elevated helper.
- macOS: writes OpenCore's private `OCBtNext` variable directly through
  `nvram`; macOS 26 does not allow writing the protected Global `BootNext`.
- Does not change `BootOrder` or delete `Boot####` entries.
- Optional "Start with Windows" login item on Windows.
- The macOS build installs a LaunchAgent for login startup.
- No telemetry, network calls, or auto-update mechanism.

## How it works

### Windows

1. The tray app starts a UAC-elevated helper.
2. The helper sets the one-shot target with:

   ```text
   bcdedit /set {fwbootmgr} bootsequence <target>
   ```

3. The helper reads the value back, verifies it, and reports the result.
4. The app enables `SeShutdownPrivilege` in its own token and calls
   `ExitWindowsEx` to reboot.

Windows resolves the Windows and macOS targets from the current firmware boot
entries, so it does not hard-code `Boot####` numbers.

### macOS

1. The menu-bar app asks for administrator authorization.
2. It writes and reads back OpenCore's private variable:

   ```text
   Windows: 4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%00%00
   macOS:   4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%80%00
   ```

3. Only if the readback matches, it restarts.

The macOS app currently uses fixed targets: Windows `Boot0000` and macOS
`Boot0080`. If your OpenCore boot entries use different numbers, edit the
values in `macos/Sources/MacdowsSwitcherApp.swift` and rebuild.

OpenCore must be configured with `RequestBootVarRouting = True`. The macOS app
writes the OpenCore storage variable directly; it does not write the protected
Global `BootNext` variable.

OpenCore consumes and clears the one-shot variable after use, so the selection
applies to one boot only. `BootOrder` is never modified.

## Requirements

- An OpenCore-based dual-boot machine with known Windows/macOS boot entries.
- Windows 10/11 x64 for the Windows build.
- Windows BCDEdit and UAC for switching.
- macOS 13 or later and Xcode Command Line Tools to build the macOS app.
- Administrator authorization for every switch.

The macOS app is not code-signed or notarized. Build it locally from source.

## Project layout

```text
windows/    Windows tray app source and build files
macos/      macOS SwiftUI source, resources, and build/install scripts
```

Platform details:

- [Windows README](windows/README.md)
- [macOS README](macos/README.md)

## Release packages

- `Macdows-Switcher-0.3.0-source.zip`: clean source for both platforms.
- `Macdows-Switcher-0.3.0-Windows-x64.zip`: self-contained Windows portable
  build. The macOS app is built locally on macOS from the source.

## Build

### Windows

From the `windows` directory with the .NET 8 SDK installed:

```powershell
dotnet build .\MacdowsSwitcher.Windows.csproj -c Release
dotnet publish .\MacdowsSwitcher.Windows.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -o .\publish
```

### macOS

From the `macos` directory with Xcode Command Line Tools installed:

```bash
bash Scripts/build.sh
bash Scripts/install.sh
```

The app is installed to:

```text
~/Applications/Macdows Switcher.app
```

## Safety and limitations

This kind of utility changes firmware boot variables and requests a restart.
Use it at your own risk.

- The macOS implementation is specific to OpenCore's private `OCBtNext`
  variable and fixed `Boot0000`/`Boot0080` targets.
- The macOS app is unsigned locally built software; Gatekeeper may require
  explicit approval.
- The OpenCore picker may still appear even when a one-shot target is set.
- Persistent default boot (`BootOrder` or an OpenCore default entry) is not
  supported.
- The macOS bundle identifier and LaunchAgent label remain
  `com.os-switcher.app` for compatibility with existing installations. The
  visible app name and executable are `Macdows Switcher`.
- macOS Wi-Fi/AP sharing is not part of this project and is not supported by
  the Intel AX201/ForbiddenItlwm combination used for development.
- There is no automatic recovery from a misconfigured boot entry. Keep a
  working OpenCore USB drive or another recovery path available.
- This project is not affiliated with OpenCore, Microsoft, or Apple.

## License

MIT License. See [LICENSE](LICENSE).

The macOS and Windows app icons are included with the project by the project
author and are distributed under the same license.
