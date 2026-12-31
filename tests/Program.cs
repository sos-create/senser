using Senser.Core;

var failures = new List<string>();
var root = Path.Combine(Path.GetTempPath(), "Senser-SelfTests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);

try
{
    var touchscreen = new HardwareDevice
    {
        Name = "HID-compliant touch screen",
        PnpClass = "HIDClass",
        InstanceId = @"HID\VID_1234&PID_5678\1",
        HardwareIds = [@"HID\VID_1234&PID_5678"],
        CompatibleIds = ["HID_DEVICE_UP:000D_U:0004"],
        Status = "OK"
    };

    Check(DeviceClassifier.IsTouchscreen(touchscreen), "Recognizes a standard HID touchscreen", failures);
    Check(!DeviceClassifier.IsTouchscreen(new HardwareDevice
    {
        Name = "USB Input Device",
        PnpClass = "HIDClass",
        InstanceId = @"USB\VID_1234&PID_5678"
    }), "Does not classify an arbitrary HID device as a touchscreen", failures);

    Directory.CreateDirectory(Path.Combine(root, "demo"));
    File.WriteAllText(Path.Combine(root, "demo", "touch.inf"),
        "[Version]\r\nCatalogFile=touch.cat\r\n[Models]\r\n%Device%=Install,HID\\VID_1234&PID_5678\r\n");
    File.WriteAllText(Path.Combine(root, "demo", "touch.cat"), "test catalog placeholder");

    var package = new DriverPackage
    {
        Id = "demo-touch",
        Name = "Demo touchscreen package",
        Version = "1.0",
        Architecture = "x64",
        MinWindowsBuild = 10240,
        MaxWindowsBuild = 19045,
        InfPath = "demo/touch.inf",
        CatalogPath = "demo/touch.cat",
        SupportedHardwareIds = [@"HID\VID_1234&PID_5678"]
    };

    var catalog = new DriverCatalog { Packages = [package] };
    var match = DriverCatalogMatcher.FindMatches(catalog, touchscreen, 19045, "x64", root);
    Check(match.Count == 1 && match[0].Score == 1000,
        "Matches an exact Hardware ID and validates the INF/CAT references", failures);

    var unknown = touchscreen with { Name = "Unknown digitizer", HardwareIds = [@"HID\VID_9999&PID_0001"] };
    Check(DriverCatalogMatcher.FindMatches(catalog, unknown, 19045, "x64", root).Count == 0,
        "Rejects a different Hardware ID", failures);

    var traversal = package with { InfPath = "../outside.inf" };
    var traversalCatalog = new DriverCatalog { Packages = [traversal] };
    Check(DriverCatalogMatcher.FindMatches(traversalCatalog, touchscreen, 19045, "x64", root).Count == 0,
        "Rejects paths that escape the drivers folder", failures);

    Check(DriverCatalogMatcher.FindMatches(catalog, touchscreen, 19045, "x86", root).Count == 0,
        "Rejects architecture mismatch", failures);

    Check(DriverCatalogMatcher.FindMatches(catalog, touchscreen, 19046, "x64", root).Count == 0,
        "Rejects Windows builds outside the declared range", failures);
}
finally
{
    try { Directory.Delete(root, recursive: true); } catch { }
}

if (failures.Count == 0)
{
    Console.WriteLine("All Senser Core self-tests passed.");
    return;
}

foreach (var failure in failures)
    Console.Error.WriteLine("FAIL: " + failure);
Environment.ExitCode = 1;

static void Check(bool condition, string description, List<string> failures)
{
    if (condition)
        Console.WriteLine("PASS: " + description);
    else
        failures.Add(description);
}
