namespace Senser.Setup;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Length > 0 &&
            args[0].Equals("--self-check", StringComparison.OrdinalIgnoreCase))
        {
            var reportPath = args.Length > 1
                ? args[1]
                : Path.Combine(Path.GetTempPath(), "Senser-SelfCheck.json");
            return SelfCheck.Run(reportPath);
        }

        if (args.Length > 0 &&
            args[0].Equals("--restore-touch", StringComparison.OrdinalIgnoreCase))
        {
            var result = TouchscreenRecovery.Execute();
            MessageBox.Show(result.Message, result.Success ? "Senser — сенсор восстановлен" : "Senser — восстановление не выполнено",
                MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            return result.Success ? 0 : 1;
        }

        Application.Run(new MainForm());
        return 0;
    }
}
