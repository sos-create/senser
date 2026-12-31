namespace Senser.Core;

public sealed record HardwareDevice
{
    public string Name { get; init; } = "";
    public string PnpClass { get; init; } = "";
    public string Status { get; init; } = "";
    public string InstanceId { get; init; } = "";
    public string Service { get; init; } = "";
    public string DriverProvider { get; init; } = "";
    public string DriverVersion { get; init; } = "";
    public string InfName { get; init; } = "";
    public int ConfigManagerErrorCode { get; init; }
    public List<string> HardwareIds { get; init; } = [];
    public List<string> CompatibleIds { get; init; } = [];
}

public sealed class HardwareSnapshot
{
    public DateTimeOffset CollectedAt { get; init; } = DateTimeOffset.Now;
    public string Manufacturer { get; init; } = "";
    public string Model { get; init; } = "";
    public string WindowsCaption { get; init; } = "";
    public string WindowsVersion { get; init; } = "";
    public int WindowsBuild { get; init; }
    public string Architecture { get; init; } = "";
    public List<HardwareDevice> Devices { get; init; } = [];
}
