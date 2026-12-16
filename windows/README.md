# Macdows Switcher for Windows

Windows tray app that sets a one-shot next boot target and restarts.

## Behavior

- The tray menu can open the chooser or toggle "Start with Windows".
- The chooser offers Windows 11 and macOS, and asks for confirmation before
  writing anything.
- A UAC-elevated helper sets the next target with:

  ```text
  bcdedit /set {fwbootmgr} bootsequence <target>
  ```

- The helper reads the value back and verifies it before reporting success.
- The app enables `SeShutdownPrivilege` and requests a restart only after the
  target was set successfully.
- Cancelling the chooser or the UAC prompt does not write a boot target and
  does not restart.
- Windows and macOS targets are resolved from the current firmware boot
  entries; `BootOrder` and `Boot####` entries are not modified.

OpenCore should have `RequestBootVarRouting = True`. The Windows app uses
BCDEdit, so the OpenCore variable mapping remains OpenCore's responsibility.

## Requirements

- Windows 10 or Windows 11 x64.
- BCDEdit and UAC.
- .NET 8 SDK only when building from source.
- An OpenCore dual-boot setup with Windows and macOS boot entries.

## Build

From this directory:

```powershell
dotnet build .\MacdowsSwitcher.Windows.csproj -c Release
dotnet publish .\MacdowsSwitcher.Windows.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -o .\publish
```

The published app is self-contained and does not require a separate .NET
runtime.

## Use

Run `Macdows Switcher.exe`. Use the tray icon to open the chooser.

The optional `Start with Windows` item writes:

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

The entry stores the current executable path, so moving the portable app to a
different folder requires starting it from the new folder and toggling the
option again if needed.

## Safety and limitations

- This tool changes the one-shot firmware boot target and requests a restart.
- It does not change the persistent boot order.
- It does not provide a recovery mechanism if a boot target is misconfigured.
- It is intended for the OpenCore configuration described in the repository
  README.
- The app is not code-signed.

## License

MIT License. See the repository [LICENSE](../LICENSE).
