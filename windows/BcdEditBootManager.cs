using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace OSSwitcher.Windows;

internal sealed class FirmwareBootEntry
{
    public string Identifier { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}

internal sealed class FirmwareBootInfo
{
    public string? WindowsBcdId { get; init; }
    public string? MacOSBcdId { get; init; }
    public string? BootNext { get; init; }
    public IReadOnlyList<string> DisplayOrder { get; init; } = Array.Empty<string>();
    public IReadOnlyList<FirmwareBootEntry> Entries { get; init; } = Array.Empty<FirmwareBootEntry>();

    public string? GetTargetId(BootTarget target)
    {
        return target switch
        {
            BootTarget.Windows => WindowsBcdId,
            BootTarget.MacOS => MacOSBcdId,
            _ => null
        };
    }
}

internal sealed class BcdCommandResult
{
    public int ExitCode { get; init; }
    public string Output { get; init; } = string.Empty;
    public string Error { get; init; } = string.Empty;

    public bool Success => ExitCode == 0;
}

internal static class BcdEditBootManager
{
    private static readonly Regex IdRegex =
        new(@"\{[^{}\r\n]+\}", RegexOptions.Compiled);

    private static readonly Regex PathRegex =
        new(@"(?im)^\s*path\s+(.+?)\s*$", RegexOptions.Compiled);

    private static readonly Regex PathFallbackRegex =
        new(@"(?im)^\s*(\\.+\.efi)\s*$", RegexOptions.Compiled);

    private static readonly Regex DescriptionRegex =
        new(@"(?im)^\s*description\s+(.+?)\s*$", RegexOptions.Compiled);

    private static readonly Regex DisplayOrderRegex =
        new(@"(?ims)^\s*displayorder\s+(.*?)(?=^\s*(?:bootsequence|timeout)\b|\z)",
            RegexOptions.Compiled);

    private static readonly Regex BootSequenceRegex =
        new(@"(?im)^\s*bootsequence\s+(\{[^{}\r\n]+\})", RegexOptions.Compiled);

    public static FirmwareBootInfo Query()
    {
        var result = Run("/enum", "firmware");
        if (!result.Success)
        {
            throw new InvalidOperationException(
                $"bcdedit /enum firmware 失败，退出码 {result.ExitCode}。" +
                BuildErrorDetail(result));
        }

        return Parse(result.Output);
    }

    internal static FirmwareBootInfo Parse(string output)
    {
        var normalized = output.Replace("\r\n", "\n").Replace('\r', '\n');
        var blocks = Regex.Split(normalized, @"\n[ \t]*\n");

        var entries = new List<FirmwareBootEntry>();
        var displayOrder = new List<string>();
        string? bootNext = null;

        foreach (var block in blocks)
        {
            var idMatch = IdRegex.Match(block);
            if (!idMatch.Success)
            {
                continue;
            }

            var identifier = idMatch.Value;
            var pathMatch = PathRegex.Match(block);
            if (!pathMatch.Success)
            {
                pathMatch = PathFallbackRegex.Match(block);
            }

            var descriptionMatch = DescriptionRegex.Match(block);
            entries.Add(new FirmwareBootEntry
            {
                Identifier = identifier,
                Path = pathMatch.Success ? pathMatch.Groups[1].Value.Trim() : string.Empty,
                Description = descriptionMatch.Success
                    ? descriptionMatch.Groups[1].Value.Trim()
                    : string.Empty
            });

            if (identifier.Equals("{fwbootmgr}", StringComparison.OrdinalIgnoreCase))
            {
                var orderMatch = DisplayOrderRegex.Match(block);
                if (orderMatch.Success)
                {
                    displayOrder = IdRegex
                        .Matches(orderMatch.Groups[1].Value)
                        .Select(match => match.Value)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }

                var nextMatch = BootSequenceRegex.Match(block);
                if (nextMatch.Success)
                {
                    bootNext = nextMatch.Groups[1].Value;
                }
            }
        }

        var byId = entries.ToDictionary(
            entry => entry.Identifier,
            StringComparer.OrdinalIgnoreCase);

        string? windowsId = null;
        string? macOSId = null;

        foreach (var id in displayOrder)
        {
            if (!byId.TryGetValue(id, out var entry) ||
                string.IsNullOrWhiteSpace(entry.Path))
            {
                continue;
            }

            var path = entry.Path.Replace('/', '\\');

            if (windowsId is null &&
                path.EndsWith(
                    "\\EFI\\Microsoft\\Boot\\bootmgfw.efi",
                    StringComparison.OrdinalIgnoreCase))
            {
                windowsId = id;
            }

            if (macOSId is null &&
                path.IndexOf(
                    "\\System\\Library\\CoreServices\\boot.efi",
                    StringComparison.OrdinalIgnoreCase) >= 0)
            {
                macOSId = id;
            }
        }

        return new FirmwareBootInfo
        {
            WindowsBcdId = windowsId,
            MacOSBcdId = macOSId,
            BootNext = bootNext,
            DisplayOrder = displayOrder,
            Entries = entries
        };
    }

    public static BcdCommandResult SetBootNext(string targetId)
    {
        if (!IdRegex.IsMatch(targetId) || targetId.Contains('\n') || targetId.Contains('\r'))
        {
            throw new ArgumentException("目标 BCD 标识符格式无效。", nameof(targetId));
        }

        return Run("/set", "{fwbootmgr}", "bootsequence", targetId);
    }

    public static BcdCommandResult ClearBootNext()
    {
        return Run("/deletevalue", "{fwbootmgr}", "bootsequence");
    }

    private static string BuildErrorDetail(BcdCommandResult result)
    {
        var detail = string.Join(" ",
            new[] { result.Output, result.Error }
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text.Trim()));
        return detail.Length == 0 ? string.Empty : " " + detail;
    }

    private static BcdCommandResult Run(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "bcdedit.exe"),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.Latin1,
            StandardErrorEncoding = Encoding.Latin1
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            using var process = new Process { StartInfo = startInfo };
            if (!process.Start())
            {
                return new BcdCommandResult
                {
                    ExitCode = -1,
                    Error = "无法启动 bcdedit.exe。"
                };
            }

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();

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

                return new BcdCommandResult
                {
                    ExitCode = -2,
                    Error = "bcdedit.exe 超时。"
                };
            }

            return new BcdCommandResult
            {
                ExitCode = process.ExitCode,
                Output = outputTask.GetAwaiter().GetResult(),
                Error = errorTask.GetAwaiter().GetResult()
            };
        }
        catch (Exception ex)
        {
            return new BcdCommandResult
            {
                ExitCode = -3,
                Error = ex.Message
            };
        }
    }
}
