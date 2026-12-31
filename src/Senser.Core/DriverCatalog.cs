namespace Senser.Core;

public sealed class DriverCatalog
{
    public int SchemaVersion { get; set; } = 1;
    public List<DriverPackage> Packages { get; set; } = [];
}

public sealed record DriverPackage
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Provider { get; set; } = "";
    public string Version { get; set; } = "";
    public string DeviceType { get; set; } = "Touchscreen";
    public string Architecture { get; set; } = "x64";
    public int MinWindowsBuild { get; set; } = 10240;
    public int MaxWindowsBuild { get; set; } = 19045;
    public string InfPath { get; set; } = "";
    public string CatalogPath { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public List<string> SupportedHardwareIds { get; set; } = [];
    public List<string> SupportedCompatibleIds { get; set; } = [];
    public string Notes { get; set; } = "";
}

public sealed record DriverMatch(
    DriverPackage Package,
    int Score,
    string MatchedId,
    string InfPath,
    string CatalogPath);
