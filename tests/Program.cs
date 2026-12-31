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

    var arbitraryHid = new HardwareDevice
    {
        Name = "USB Input Device",
        PnpClass = "HIDClass",
        InstanceId = @"USB\VID_1234&PID_5678"
    };

    Check(DeviceClassifier.IsTouchscreen(touchscreen),
        "Recognizes a standard HID touchscreen", failures);
    Check(!DeviceClassifier.IsTouchscreen(arbitraryHid),
        "Does not classify an arbitrary HID device as a touchscreen", failures);
    Check(DeviceClassifier.IsRelevant(new HardwareDevice { PnpClass = "Sensor", Name = "Accelerometer" }),
        "Includes sensor-class devices in convertible diagnostics", failures);
    Check(DeviceClassifier.IsRelevant(new HardwareDevice { PnpClass = "Keyboard", Name = "Standard Keyboard" }),
        "Includes keyboard devices in convertible diagnostics", failures);
    Check(!DeviceClassifier.IsRelevant(new HardwareDevice { PnpClass = "Net", Name = "Ethernet Adapter" }),
        "Does not include unrelated network devices in the focused inventory", failures);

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
    var match = DriverCatalogMatcher.FindMatches(catalog, touchscreen, 19045, "x64", root).SingleOrDefault();
    Check(match is not null && match.Score == 1000,
        "Matches an exact Hardware ID and checks INF/CAT references", failures);
    Check(DriverInstallPolicy.IsAllowed(touchscreen, match),
        "Allows installation only for a matched touchscreen and its own ID", failures);
    Check(!DriverInstallPolicy.IsAllowed(arbitraryHid, match),
        "Blocks installation on a non-touch HID device", failures);
    Check(!DriverInstallPolicy.IsAllowed(touchscreen, null),
        "Blocks installation when no catalog match exists", failures);

    var forgedWrongId = match! with { MatchedId = @"HID\VID_9999&PID_0001" };
    Check(!DriverInstallPolicy.IsAllowed(touchscreen, forgedWrongId),
        "Blocks a match whose ID is not reported by the selected device", failures);

    var forgedWrongType = match with
    {
        Package = match.Package with { DeviceType = "Graphics" }
    };
    Check(!DriverInstallPolicy.IsAllowed(touchscreen, forgedWrongType),
        "Blocks packages not explicitly classified as touchscreen drivers", failures);

    var unknown = touchscreen with
    {
        Name = "Unknown digitizer",
        HardwareIds = [@"HID\VID_9999&PID_0001"]
    };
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

    File.WriteAllText(Path.Combine(root, "demo", "touch-compatible.inf"),
        "[Version]\r\nCatalogFile=touch.cat\r\n[Models]\r\n%Device%=Install,HID_DEVICE_UP:000D_U:0004\r\n");
    var compatibleOnlyPackage = package with
    {
        InfPath = "demo/touch-compatible.inf",
        SupportedHardwareIds = [],
        SupportedCompatibleIds = ["HID_DEVICE_UP:000D_U:0004"]
    };
    var compatibleMatch = DriverCatalogMatcher.FindMatches(
        new DriverCatalog { Packages = [compatibleOnlyPackage] },
        touchscreen, 19045, "x64", root).SingleOrDefault();
    Check(compatibleMatch is not null && compatibleMatch.Score == 500 &&
          DriverInstallPolicy.IsAllowed(touchscreen, compatibleMatch),
        "Matches and safely validates an explicitly listed compatible ID", failures);

    var wrongCatalogReference = package with { CatalogPath = "demo/other.cat" };
    File.WriteAllText(Path.Combine(root, "demo", "other.cat"), "placeholder");
    Check(DriverCatalogMatcher.FindMatches(
        new DriverCatalog { Packages = [wrongCatalogReference] },
        touchscreen, 19045, "x64", root).Count == 0,
        "Rejects a CAT file not referenced by the INF", failures);

    var missingInf = package with { InfPath = "demo/missing.inf" };
    Check(DriverCatalogMatcher.FindMatches(
        new DriverCatalog { Packages = [missingInf] },
        touchscreen, 19045, "x64", root).Count == 0,
        "Rejects a package with a missing INF file", failures);

    var disabledPackage = package with { Enabled = false };
    Check(DriverCatalogMatcher.FindMatches(
        new DriverCatalog { Packages = [disabledPackage] },
        touchscreen, 19045, "x64", root).Count == 0,
        "Rejects disabled catalog packages", failures);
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
