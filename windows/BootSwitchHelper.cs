using System.Security.Principal;
using System.Text.Json;

namespace OSSwitcher.Windows;

internal sealed class BootApplyResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? Target { get; set; }
    public string? TargetBcdId { get; set; }
    public string? BootNextBefore { get; set; }
    public string? BootNextAfter { get; set; }
    public bool BootOrderUnchanged { get; set; }
}

internal sealed class BootProbeResult
{
    public bool Success { get; set; }
    public string? Error { get; set; }
    public string? WindowsBcdId { get; set; }
    public string? MacOSBcdId { get; set; }
    public string? BootNext { get; set; }
    public IReadOnlyList<string> DisplayOrder { get; set; } = Array.Empty<string>();
}

internal static class BootSwitchHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static int Run(string[] args)
    {
        if (args.Length == 0)
        {
            return 2;
        }

        try
        {
            return args[0] switch
            {
                "--probe-boot-targets" when args.Length == 2 =>
                    RunProbe(args[1]),
                "--apply-boot-target" when args.Length == 3 =>
                    RunApply(args[1], args[2]),
                "--clear-boot-next" when args.Length == 2 =>
                    RunClear(args[1]),
                _ => 2
            };
        }
        catch (Exception ex)
        {
            var resultPath = args.Length >= 2 ? args[^1] : null;
            if (!string.IsNullOrWhiteSpace(resultPath))
            {
                TryWrite(resultPath, new BootApplyResult
                {
                    Success = false,
                    Error = ex.Message
                });
            }

            return 1;
        }
    }

    private static int RunProbe(string resultPath)
    {
        var result = new BootProbeResult();
        try
        {
            if (!IsAdministrator())
            {
                throw new InvalidOperationException("需要管理员权限读取 BCD 固件启动项。");
            }

            var info = BcdEditBootManager.Query();
            result.Success = true;
            result.WindowsBcdId = info.WindowsBcdId;
            result.MacOSBcdId = info.MacOSBcdId;
            result.BootNext = info.BootNext;
            result.DisplayOrder = info.DisplayOrder;
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
        }

        TryWrite(resultPath, result);
        return result.Success ? 0 : 1;
    }

    private static int RunApply(string targetText, string resultPath)
    {
        var result = new BootApplyResult
        {
            Target = targetText
        };

        try
        {
            if (!IsAdministrator())
            {
                throw new InvalidOperationException("需要管理员权限修改 BCD 固件启动项。");
            }

            if (!TryParseTarget(targetText, out var target))
            {
                throw new ArgumentException("目标系统参数无效。");
            }

            var before = BcdEditBootManager.Query();
            var targetId = before.GetTargetId(target);
            if (targetId is null)
            {
                throw new InvalidOperationException(
                    target == BootTarget.MacOS
                        ? "在当前固件启动顺序中未找到可用的 macOS 启动项。"
                        : "在当前固件启动顺序中未找到 Windows Boot Manager。");
            }

            result.Target = target.ToString();
            result.TargetBcdId = targetId;
            result.BootNextBefore = before.BootNext;

            var setResult = BcdEditBootManager.SetBootNext(targetId);
            if (!setResult.Success)
            {
                throw new InvalidOperationException(
                    $"设置一次性启动目标失败，退出码 {setResult.ExitCode}。" +
                    Detail(setResult));
            }

            var after = BcdEditBootManager.Query();
            result.BootNextAfter = after.BootNext;
            result.BootOrderUnchanged = SameOrder(before.DisplayOrder, after.DisplayOrder);

            var targetStillPresent = targetId.Equals(
                after.GetTargetId(target),
                StringComparison.OrdinalIgnoreCase);

            if (!targetId.Equals(after.BootNext, StringComparison.OrdinalIgnoreCase) ||
                !result.BootOrderUnchanged ||
                !targetStillPresent)
            {
                Rollback(before.BootNext);
                throw new InvalidOperationException(
                    "设置后回读校验失败，已尝试恢复原 BootNext。");
            }

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
        }

        TryWrite(resultPath, result);
        return result.Success ? 0 : 1;
    }

    private static int RunClear(string resultPath)
    {
        var result = new BootApplyResult
        {
            Target = "clear"
        };

        try
        {
            if (!IsAdministrator())
            {
                throw new InvalidOperationException("需要管理员权限修改 BCD 固件启动项。");
            }

            var before = BcdEditBootManager.Query();
            result.BootNextBefore = before.BootNext;

            if (before.BootNext is not null)
            {
                var clearResult = BcdEditBootManager.ClearBootNext();
                if (!clearResult.Success)
                {
                    throw new InvalidOperationException(
                        $"清除一次性启动目标失败，退出码 {clearResult.ExitCode}。" +
                        Detail(clearResult));
                }
            }

            var after = BcdEditBootManager.Query();
            result.BootNextAfter = after.BootNext;
            result.BootOrderUnchanged = SameOrder(before.DisplayOrder, after.DisplayOrder);

            if (after.BootNext is not null || !result.BootOrderUnchanged)
            {
                throw new InvalidOperationException("清除后回读校验失败。");
            }

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Error = ex.Message;
        }

        TryWrite(resultPath, result);
        return result.Success ? 0 : 1;
    }

    private static void Rollback(string? previousBootNext)
    {
        try
        {
            if (previousBootNext is null)
            {
                BcdEditBootManager.ClearBootNext();
            }
            else
            {
                BcdEditBootManager.SetBootNext(previousBootNext);
            }
        }
        catch
        {
            // The caller reports the verification failure.
        }
    }

    private static bool SameOrder(
        IReadOnlyList<string> left,
        IReadOnlyList<string> right)
    {
        return left.Count == right.Count &&
               left.SequenceEqual(right, StringComparer.OrdinalIgnoreCase);
    }

    private static bool TryParseTarget(string value, out BootTarget target)
    {
        if (value.Equals("windows", StringComparison.OrdinalIgnoreCase))
        {
            target = BootTarget.Windows;
            return true;
        }

        if (value.Equals("macos", StringComparison.OrdinalIgnoreCase))
        {
            target = BootTarget.MacOS;
            return true;
        }

        target = default;
        return false;
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static string Detail(BcdCommandResult result)
    {
        return string.Join(" ",
            new[] { result.Output, result.Error }
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text.Trim()));
    }

    private static void TryWrite<T>(string path, T value)
    {
        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(value, JsonOptions));
        }
        catch
        {
            // The parent process reports the missing result.
        }
    }
}
