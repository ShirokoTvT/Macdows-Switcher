# Macdows Switcher for macOS

SwiftUI menu-bar app that sets the next boot target and restarts.

## Behavior

- The user chooses Windows or macOS.
- A confirmation dialog must be accepted before anything is written.
- The app writes OpenCore's actual one-shot variable `OCBtNext` under the
  OpenCore vendor GUID through macOS `/usr/sbin/nvram`:
  - Windows: `4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%00%00`
    (Boot0000, Windows Boot Manager)
  - macOS: `4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%80%00`
    (Boot0080, macOS Preboot boot.efi)
- macOS 26 rejects Global `BootNext` writes with `(iokit/common) not
  permitted`; writing OpenCore's private `OCBtNext` was verified manually to
  work on this machine.
- The write, readback verification, and restart happen inside one administrator
  shell; admin authorization is requested per switch.
- If authorization is cancelled or readback does not match, the app does not
  restart and shows an error.
- Canceling the confirmation dialog does not modify NVRAM.
- OpenCore is configured with `RequestBootVarRouting`; the Global `Boot*` view
  is redirected to its private GUID and `OCBt` prefix (`BootNext` → `OCBtNext`).
  The app writes that storage variable directly.
- OpenCore reads and clears `OCBtNext` after using it, so the selection applies
  to one boot only. `BootOrder` is not modified.
- At present the target Boot numbers are fixed to the machine under test:
  Windows `Boot0000`, macOS `Boot0080`.

## Build and install

From Terminal, after copying this folder to a writable local directory:

```bash
cd macos
bash Scripts/build.sh
bash Scripts/install.sh
```

The build uses `xcrun swiftc`, so Xcode command-line tools must be installed
(`xcode-select --install` if they are missing). Quit any running Macdows Switcher
instance from its menu bar before reinstalling.

The app is installed to:

```text
~/Applications/Macdows Switcher.app
```

The LaunchAgent is:

```text
~/Library/LaunchAgents/com.os-switcher.app.plist
```

Login startup and the LaunchAgent are unchanged from the starter package.
The bundle identifier and LaunchAgent label remain `com.os-switcher.app` for
compatibility with the existing login item.

## Read-only probe

Before testing the app, verify that macOS can see the GUID-qualified variables:

```bash
bash Scripts/probe-nvram.sh
```

It reads only; it does not write NVRAM and does not restart.

After that, launch Macdows Switcher and test one selection. The app will ask for
administrator authorization, set and verify `OCBtNext`, then restart.

## Remove login startup and app

```bash
bash Scripts/uninstall.sh
```

## Known limits

- The app is not signed/notarized and is built locally with Xcode command-line
  tools.
- OpenCore currently has `ShowPicker = True`; the OpenCore picker may still
  appear despite BootNext being set.
- The direct `OCBtNext` write was verified manually for macOS → Windows; the
  rebuilt macOS app path still needs verification.
- Persistent default boot (`BootOrder` / OpenCore default) is not implemented.
