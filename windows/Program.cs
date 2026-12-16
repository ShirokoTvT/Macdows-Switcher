namespace OSSwitcher.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0 &&
            args[0].StartsWith("--", StringComparison.Ordinal))
        {
            return BootSwitchHelper.Run(args);
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new SwitcherContext());
        return 0;
    }
}
