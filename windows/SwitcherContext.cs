using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace OSSwitcher.Windows;

internal sealed class SwitcherContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly Icon? _ownedTrayIcon;
    private ToolStripMenuItem _autoStartItem = null!;

    public SwitcherContext()
    {
        var processPath = Environment.ProcessPath;
        _ownedTrayIcon = !string.IsNullOrWhiteSpace(processPath)
            ? Icon.ExtractAssociatedIcon(processPath)
            : null;

        _trayIcon = new NotifyIcon
        {
            Icon = _ownedTrayIcon ?? SystemIcons.Shield,
            Text = "Macdows Switcher",
            Visible = true,
            ContextMenuStrip = BuildMenu()
        };
    }

    private ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open Macdows Switcher", null, (_, _) => ShowChooser());
        menu.Items.Add(new ToolStripSeparator());

        _autoStartItem = new ToolStripMenuItem("Start with Windows")
        {
            Checked = StartupManager.IsEnabled(),
            CheckOnClick = true
        };
        _autoStartItem.Click += (_, _) =>
        {
            try
            {
                StartupManager.SetEnabled(_autoStartItem.Checked);
            }
            catch (Exception ex)
            {
                _autoStartItem.Checked = StartupManager.IsEnabled();
                MessageBox.Show(
                    $"更新 Windows 启动项失败：{ex.Message}",
                    "Macdows Switcher",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        };
        menu.Items.Add(_autoStartItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        return menu;
    }

    private void ShowChooser()
    {
        using var dialog = new ChooserForm();
        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        var target = dialog.Action == ChooserAction.BootMacOS
            ? BootTarget.MacOS
            : BootTarget.Windows;

        if (!NativeMethods.EnableShutdownPrivilege(out var shutdownError))
        {
            MessageBox.Show(
                $"无法启用系统重启权限，错误代码：{shutdownError}",
                "Macdows Switcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        var apply = ApplyBootTarget(target);
        if (!apply.Success)
        {
            MessageBox.Show(
                $"设置下一次启动目标失败：{apply.Error ?? "未知错误"}",
                "Macdows Switcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        var started = NativeMethods.ExitWindowsEx(
            NativeMethods.EwxReboot,
            NativeMethods.ShtdnReasonMajorApplication |
            NativeMethods.ShtdnReasonMinorOther);

        if (!started)
        {
            MessageBox.Show(
                $"Windows 重启请求失败，错误代码：{Marshal.GetLastWin32Error()}。\n" +
                $"下一次启动目标已设置为 {apply.TargetBcdId}，请手动重启或清除该设置。",
                "Macdows Switcher",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static BootApplyResult ApplyBootTarget(BootTarget target)
    {
        var resultPath = Path.Combine(
            Path.GetTempPath(),
            $"OSSwitcher-{Guid.NewGuid():N}.json");

        try
        {
            var processPath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(processPath))
            {
                return new BootApplyResult
                {
                    Success = false,
                    Error = "无法确定 Macdows Switcher 可执行文件路径。"
                };
            }

            var targetArgument = target == BootTarget.MacOS ? "macos" : "windows";
            var startInfo = new ProcessStartInfo
            {
                FileName = processPath,
                Verb = "runas",
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Arguments = $"--apply-boot-target {targetArgument} \"{resultPath}\""
            };

            try
            {
                using var process = Process.Start(startInfo);
                if (process is null)
                {
                    return new BootApplyResult
                    {
                        Success = false,
                        Error = "无法启动提权辅助进程。"
                    };
                }

                if (!process.WaitForExit(30_000))
                {
                    try
                    {
                        process.Kill(entireProcessTree: true);
                    }
                    catch
                    {
                        // Best effort only.
                    }

                    return new BootApplyResult
                    {
                        Success = false,
                        Error = "提权辅助进程超时。"
                    };
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
            {
                return new BootApplyResult
                {
                    Success = false,
                    Error = "已取消管理员授权。"
                };
            }

            if (!File.Exists(resultPath))
            {
                return new BootApplyResult
                {
                    Success = false,
                    Error = "提权辅助进程没有返回结果。"
                };
            }

            var result = JsonSerializer.Deserialize<BootApplyResult>(
                File.ReadAllText(resultPath));

            return result ?? new BootApplyResult
            {
                Success = false,
                Error = "无法解析提权辅助进程的结果。"
            };
        }
        catch (Exception ex)
        {
            return new BootApplyResult
            {
                Success = false,
                Error = ex.Message
            };
        }
        finally
        {
            try
            {
                if (File.Exists(resultPath))
                {
                    File.Delete(resultPath);
                }
            }
            catch
            {
                // Best effort only.
            }
        }
    }

    protected override void ExitThreadCore()
    {
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _ownedTrayIcon?.Dispose();
        base.ExitThreadCore();
    }
}

internal static class NativeMethods
{
    public const uint EwxReboot = 0x00000002;
    public const uint ShtdnReasonMajorApplication = 0x00040000;
    public const uint ShtdnReasonMinorOther = 0x00000000;

    private const uint TokenAdjustPrivileges = 0x0020;
    private const uint TokenQuery = 0x0008;
    private const uint SePrivilegeEnabled = 0x00000002;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(
        IntPtr processHandle,
        uint desiredAccess,
        out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LookupPrivilegeValue(
        string? systemName,
        string name,
        out LUID luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AdjustTokenPrivileges(
        IntPtr tokenHandle,
        [MarshalAs(UnmanagedType.Bool)] bool disableAllPrivileges,
        ref TOKEN_PRIVILEGES newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TOKEN_PRIVILEGES
    {
        public uint PrivilegeCount;
        public LUID Luid;
        public uint Attributes;
    }

    public static bool EnableShutdownPrivilege(out int error)
    {
        error = 0;

        if (!OpenProcessToken(
                GetCurrentProcess(),
                TokenAdjustPrivileges | TokenQuery,
                out var token))
        {
            error = Marshal.GetLastWin32Error();
            return false;
        }

        try
        {
            if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out var luid))
            {
                error = Marshal.GetLastWin32Error();
                return false;
            }

            var privileges = new TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = SePrivilegeEnabled
            };

            var success = AdjustTokenPrivileges(
                token,
                false,
                ref privileges,
                (uint)Marshal.SizeOf(typeof(TOKEN_PRIVILEGES)),
                IntPtr.Zero,
                IntPtr.Zero);

            error = Marshal.GetLastWin32Error();
            return success && error == 0;
        }
        finally
        {
            CloseHandle(token);
        }
    }
}
