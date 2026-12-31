namespace Senser.Setup;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var selfCheckIndex = Array.FindIndex(args, arg =>
            arg.Equals("--self-check", StringComparison.OrdinalIgnoreCase));

        if (selfCheckIndex >= 0)
        {
            var reportPath = selfCheckIndex + 1 < args.Length
                ? args[selfCheckIndex + 1]
                : Path.Combine(Path.GetTempPath(), "Senser-SelfCheck.json");
            return SelfCheck.Run(reportPath);
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }
}
