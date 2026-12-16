# Macdows Switcher 0.3.0 — Windows x64 portable

This package contains the self-contained Windows x64 build. No .NET runtime
installation is required.

## Run

Run `Macdows Switcher.exe`. Use the tray icon to open the chooser. Windows
will request administrator authorization when you switch boot targets.

The optional `Start with Windows` tray item stores the current executable
path in the current user's Run key.

## Requirements

- Windows 10 or Windows 11 x64.
- BCDEdit and UAC.
- An OpenCore dual-boot setup whose firmware boot entries include Windows and
  macOS.

## Safety

The app changes a one-shot firmware boot target and restarts the machine.
It does not modify `BootOrder` and does not provide a recovery mechanism.
Keep a working recovery path available.

The full project documentation, source code, and issue tracker are in the
Macdows Switcher repository. This build is not code-signed.

## License

MIT License. See `LICENSE`.
