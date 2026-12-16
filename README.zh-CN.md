# Macdows Switcher

Macdows Switcher 是一个用于 OpenCore 双系统机器的 Windows 托盘应用和 macOS
菜单栏应用，用来选择下一次启动进入 Windows 还是 macOS。

当前版本：**0.3.0**

## 功能

- 选择 Windows 或 macOS，确认后写入一次性启动目标，回读验证成功再重启。
- Windows：通过 BCDEdit 动态识别启动项，使用 UAC 提权辅助进程。
- macOS：通过 `nvram` 直接写 OpenCore 私有变量 `OCBtNext`，绕过 macOS 26
  对受保护 Global `BootNext` 的写入限制。
- 不修改 `BootOrder`，不删除现有 `Boot####` 启动项。
- Windows 端提供 `Start with Windows` 选项。
- macOS 端安装 LaunchAgent 实现登录自启动。
- 不联网、不收集遥测。

## 工作方式

### Windows

1. 托盘程序启动 UAC 提权辅助进程。
2. 使用 `bcdedit /set {fwbootmgr} bootsequence <目标>` 设置一次性启动项。
3. 回读并验证结果。
4. 在当前进程启用 `SeShutdownPrivilege`，调用 `ExitWindowsEx` 重启。

### macOS

1. 菜单栏应用请求管理员授权。
2. 写入并回读 OpenCore 私有变量：

   ```text
   Windows: 4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%00%00
   macOS:   4D1FDA02-38C7-4A6A-9CC6-4BCCA8B30102:OCBtNext=%80%00
   ```

3. 只有回读匹配才重启。

macOS 目前固定使用 Windows `Boot0000` 和 macOS `Boot0080`。如果启动项编号
不同，需要修改 `macos/Sources/MacdowsSwitcherApp.swift` 后重新构建。

OpenCore 必须设置 `RequestBootVarRouting = True`。macOS 应用直接写 OpenCore
存储变量，不写受保护的 Global `BootNext`。

## 构建

### Windows

在 `windows` 目录、安装 .NET 8 SDK 后：

```powershell
dotnet build .\MacdowsSwitcher.Windows.csproj -c Release
dotnet publish .\MacdowsSwitcher.Windows.csproj -c Release -r win-x64 `
  --self-contained true -p:PublishSingleFile=true -o .\publish
```

### macOS

在 `macos` 目录、安装 Xcode Command Line Tools 后：

```bash
bash Scripts/build.sh
bash Scripts/install.sh
```

安装位置：

```text
~/Applications/Macdows Switcher.app
```

## 注意

- 本工具会修改固件启动变量并立即重启，使用风险自负。
- macOS 端基于 OpenCore 私有变量，且当前目标编号固定。
- macOS 端为本地未签名构建。
- 打开 OpenCore 选择器时可能仍会显示，即使已设置一次性启动项。
- 不支持持久默认启动项（不修改 `BootOrder`）。
- macOS 的 bundle identifier 和 LaunchAgent label 为兼容已有安装，保留
  `com.os-switcher.app`；显示名称和可执行文件名为 `Macdows Switcher`。
- 请保留可用的 OpenCore U 盘或其他恢复方式。
- 本项目与 OpenCore、Microsoft、Apple 无关联。

## 许可证

MIT License，详见 [LICENSE](LICENSE)。
