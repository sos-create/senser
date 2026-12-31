namespace Senser.Core;

public sealed record TouchscreenDeviceAction(string InstanceId, string Command);

public static class TouchscreenRecoveryPlanner
{
    private const string SileadControllerPrefix = @"ACPI\MSSL1680\";

    public static IReadOnlyList<TouchscreenDeviceAction> CreatePlan(
        IReadOnlyCollection<HardwareDevice> devices)
    {
        var sileadController = devices.FirstOrDefault(device =>
            device.InstanceId.StartsWith(SileadControllerPrefix, StringComparison.OrdinalIgnoreCase));

        var candidates = new List<HardwareDevice>();
        if (sileadController is not null)
        {
            candidates.Add(sileadController);

            var childCollections = devices.Where(device =>
            {
                if (ReferenceEquals(device, sileadController) ||
                    !DeviceClassifier.IsTouchscreen(device))
                    return false;

                return device.InstanceId.Contains("MSSL1680", StringComparison.OrdinalIgnoreCase) ||
                       device.HardwareIds.Any(id =>
                           id.Contains("MSSL1680", StringComparison.OrdinalIgnoreCase));
            });

            candidates.AddRange(childCollections);
        }
        else
        {
            candidates.AddRange(devices.Where(DeviceClassifier.IsTouchscreen));
        }

        candidates = candidates
            .GroupBy(device => device.InstanceId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToList();

        if (candidates.Count == 0)
            return [];

        var disabled = candidates.Where(device => device.ConfigManagerErrorCode == 22).ToArray();
        if (disabled.Length > 0)
        {
            return disabled
                .Select(device => new TouchscreenDeviceAction(device.InstanceId, "enable-device"))
                .ToArray();
        }

        // Do not attempt to "enable" devices with unrelated PnP failures such as
        // Code 28 (no driver) or Code 10 (device cannot start).
        if (candidates.Any(device => device.ConfigManagerErrorCode != 0))
            return [];

        // All nodes already appear enabled. Restart the I2C controller once; Windows
        // will re-enumerate its HID collection. For non-Silead devices restart the
        // detected touchscreen node itself.
        var restartTarget = sileadController ?? candidates[0];
        return
        [
            new TouchscreenDeviceAction(restartTarget.InstanceId, "restart-device")
        ];
    }
}
