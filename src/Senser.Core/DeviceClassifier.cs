namespace Senser.Core;

public static class DeviceClassifier
{
    private static readonly string[] TouchNameMarkers =
    [
        "touchscreen", "touch screen", "digitizer", "сенсорный экран", "сенсорная панель"
    ];

    public static bool IsTouchscreen(HardwareDevice device)
    {
        var name = device.Name ?? "";
        if (TouchNameMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase)))
            return true;

        return device.CompatibleIds.Any(id =>
                   id.Contains("HID_DEVICE_UP:000D_U:0004", StringComparison.OrdinalIgnoreCase) ||
                   id.Contains("HID_DEVICE_UP:000D&U:0004", StringComparison.OrdinalIgnoreCase)) ||
               device.HardwareIds.Any(id =>
                   id.Contains("DIGITIZER", StringComparison.OrdinalIgnoreCase) &&
                   id.Contains("TOUCH", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsRelevant(HardwareDevice device)
    {
        if (IsTouchscreen(device))
            return true;

        var pnpClass = device.PnpClass ?? "";
        if (new[] { "HIDClass", "Sensor", "Keyboard", "Mouse", "System", "USB", "ACPI" }
            .Any(value => pnpClass.Equals(value, StringComparison.OrdinalIgnoreCase)))
            return true;

        var text = string.Join(" ", device.Name, device.InstanceId, device.Service);
        return new[]
        {
            "touch", "digitizer", "sensor", "accelerometer", "gyroscope", "orientation",
            "inclinometer", "gpio", "slate", "tablet", "hinge", "hall", "keyboard",
            "touchpad", "trackpad", "acpi", "i2c"
        }.Any(marker => text.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }
}
