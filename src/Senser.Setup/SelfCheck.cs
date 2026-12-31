using System.Diagnostics;
using System.Text.Json;
using Senser.Core;

namespace Senser.Setup;

internal static class SelfCheck
{
    public static int Run(string reportPath)
    {
        var checks = new List<CheckResult>();
        string os = "";
        string model = "";
        var deviceCount = 0;

        void Add(string name, bool passed, string details)
        {
            checks.Add(new CheckResult(name, passed, details));
        }

        Add("Windows platform", OperatingSystem.IsWindows(),
            Environment.OSVersion.VersionString);
        Add("64-bit operating system", Environment.Is64BitOperatingSystem,
            Environment.Is64BitOperatingSystem ? "x64" : "x86");

        try
        {
            var snapshot = HardwareScanner.Scan();
            os = snapshot.WindowsCaption + " " + snapshot.WindowsVersion;
            model = snapshot.Manufacturer + " " + snapshot.Model;
            deviceCount = snapshot.Devices.Count;

            Add("WMI operating-system query",
                !string.IsNullOrWhiteSpace(snapshot.WindowsCaption) && snapshot.WindowsBuild > 0,
                os + "; build " + snapshot.WindowsBuild);
            Add("WMI Plug and Play enumeration",
                deviceCount > 0,
                "Relevant PnP devices enumerated: " + deviceCount);
        }
        catch (Exception ex)
        {
            Add("WMI hardware scan", false, ex.GetType().Name + ": " + ex.Message);
        }

        try
        {
            var catalogPath = Path.Combine(AppContext.BaseDirectory, "drivers", "catalog.json");
            if (!File.Exists(catalogPath))
            {
                Add("Driver catalog deployment", false, "Missing: " + catalogPath);
            }
            else
            {
                var catalog = JsonSerializer.Deserialize<DriverCatalog>(
                    File.ReadAllText(catalogPath),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                var packageCount = catalog?.Packages?.Count ?? 0;
                var valid = catalog is not null &&
                            catalog.SchemaVersion == 1 &&
                            catalog.Packages is not null;
                Add("Driver catalog deployment and JSON parsing", valid,
                    valid ? "Schema 1; packages: " + packageCount : "Invalid catalog schema");
            }
        }
        catch (Exception ex)
        {
            Add("Driver catalog deployment and JSON parsing", false,
                ex.GetType().Name + ": " + ex.Message);
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo("pnputil.exe", "/?")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });

            if (process is null)
            {
                Add("PnPUtil availability", false, "Process could not be started.");
            }
            else
            {
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(15000))
                {
                    process.Kill(entireProcessTree: true);
                    Add("PnPUtil availability", false, "pnputil.exe timed out.");
                }
                else
                {
                    var help = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
                    Add("PnPUtil availability", help.Contains("/add-driver", StringComparison.OrdinalIgnoreCase),
                        "Exit code: " + process.ExitCode + "; help output length: " + help.Length);
                }
            }
        }
        catch (Exception ex)
        {
            Add("PnPUtil availability", false, ex.GetType().Name + ": " + ex.Message);
        }

        var passed = checks.All(check => check.Passed);
        var report = new SelfCheckReport(
            DateTimeOffset.Now,
            passed ? "PASS" : "FAIL",
            os,
            model,
            deviceCount,
            checks);

        try
        {
            var fullPath = Path.GetFullPath(reportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, JsonSerializer.Serialize(report,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            return 2;
        }

        return passed ? 0 : 1;
    }

    private sealed record CheckResult(string Name, bool Passed, string Details);
    private sealed record SelfCheckReport(
        DateTimeOffset CreatedAt,
        string Result,
        string OperatingSystem,
        string Computer,
        int RelevantPnpDeviceCount,
        List<CheckResult> Checks);
}
