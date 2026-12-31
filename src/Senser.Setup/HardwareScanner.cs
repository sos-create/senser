using System.Management;
using Senser.Core;

namespace Senser.Setup;

internal static class HardwareScanner
{
    public static HardwareSnapshot Scan()
    {
        var snapshot = new HardwareSnapshot
        {
            Manufacturer = ReadSingleValue("SELECT Manufacturer FROM Win32_ComputerSystem", "Manufacturer"),
            Model = ReadSingleValue("SELECT Model FROM Win32_ComputerSystem", "Model"),
            WindowsCaption = ReadSingleValue("SELECT Caption FROM Win32_OperatingSystem", "Caption"),
            WindowsVersion = ReadSingleValue("SELECT Version FROM Win32_OperatingSystem", "Version"),
            WindowsBuild = ParseInt(ReadSingleValue("SELECT BuildNumber FROM Win32_OperatingSystem", "BuildNumber")),
            Architecture = Environment.Is64BitOperatingSystem ? "x64" : "x86"
        };

        var driverMap = ReadInstalledDrivers();
        var devices = new List<HardwareDevice>();

        using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity");
        using var results = searcher.Get();

        foreach (ManagementObject item in results)
        {
            using (item)
            {
                var instanceId = ReadString(item, "DeviceID");
                if (string.IsNullOrWhiteSpace(instanceId))
                    continue;

                driverMap.TryGetValue(instanceId, out var driver);
                var device = new HardwareDevice
                {
                    Name = ReadString(item, "Name"),
                    PnpClass = ReadString(item, "PNPClass"),
                    Status = ReadString(item, "Status"),
                    InstanceId = instanceId,
                    Service = ReadString(item, "Service"),
                    ConfigManagerErrorCode = ReadInt(item, "ConfigManagerErrorCode"),
                    HardwareIds = ReadStringArray(item, "HardwareID"),
                    CompatibleIds = ReadStringArray(item, "CompatibleID"),
                    DriverProvider = driver?.Provider ?? "",
                    DriverVersion = driver?.Version ?? "",
                    InfName = driver?.InfName ?? ""
                };

                if (DeviceClassifier.IsRelevant(device))
                    devices.Add(device);
            }
        }

        return new HardwareSnapshot
        {
            CollectedAt = DateTimeOffset.Now,
            Manufacturer = snapshot.Manufacturer,
            Model = snapshot.Model,
            WindowsCaption = snapshot.WindowsCaption,
            WindowsVersion = snapshot.WindowsVersion,
            WindowsBuild = snapshot.WindowsBuild,
            Architecture = snapshot.Architecture,
            Devices = devices.OrderByDescending(DeviceClassifier.IsTouchscreen)
                .ThenBy(device => device.PnpClass)
                .ThenBy(device => device.Name)
                .ToList()
        };
    }

    private static Dictionary<string, DriverInfo> ReadInstalledDrivers()
    {
        var output = new Dictionary<string, DriverInfo>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, DriverProviderName, DriverVersion, InfName FROM Win32_PnPSignedDriver");
            using var results = searcher.Get();
            foreach (ManagementObject item in results)
            {
                using (item)
                {
                    var id = ReadString(item, "DeviceID");
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        output[id] = new DriverInfo(
                            ReadString(item, "DriverProviderName"),
                            ReadString(item, "DriverVersion"),
                            ReadString(item, "InfName"));
                    }
                }
            }
        }
        catch
        {
            // Device inventory remains useful even if signed-driver metadata is unavailable.
        }

        return output;
    }

    private static string ReadSingleValue(string query, string property)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            foreach (ManagementObject item in results)
            {
                using (item)
                    return ReadString(item, property);
            }
        }
        catch
        {
            // Return an empty value; the UI will still report enumerated devices.
        }

        return "";
    }

    private static string ReadString(ManagementBaseObject item, string property)
    {
        try { return item[property]?.ToString() ?? ""; }
        catch { return ""; }
    }

    private static int ReadInt(ManagementBaseObject item, string property)
    {
        try { return Convert.ToInt32(item[property] ?? 0); }
        catch { return 0; }
    }

    private static int ParseInt(string value) =>
        int.TryParse(value, out var result) ? result : 0;

    private static List<string> ReadStringArray(ManagementBaseObject item, string property)
    {
        try
        {
            if (item[property] is not Array values)
                return [];

            return values.Cast<object>()
                .Select(value => value?.ToString() ?? "")
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private sealed record DriverInfo(string Provider, string Version, string InfName);
}
