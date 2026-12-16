using Microsoft.Win32;

namespace OSSwitcher.Windows;

internal static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Macdows Switcher";
    private const string LegacyValueName = "OS Switcher";

    public static bool IsEnabled()
    {
        var processPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(processPath))
        {
            return false;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        var value = key?.GetValue(ValueName) as string;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var registeredPath = value.Trim().Trim('"');
        return string.Equals(
            registeredPath,
            processPath,
            StringComparison.OrdinalIgnoreCase);
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (key is null)
        {
            throw new InvalidOperationException("无法打开 Windows 启动项注册表。");
        }

        if (!enabled)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
            return;
        }

        var processPath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(processPath))
        {
            throw new InvalidOperationException("无法确定 Macdows Switcher 可执行文件路径。");
        }

        key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        key.SetValue(ValueName, $"\"{processPath}\"", RegistryValueKind.String);
    }
}
