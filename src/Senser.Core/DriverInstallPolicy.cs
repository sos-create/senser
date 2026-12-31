namespace Senser.Core;

public static class DriverInstallPolicy
{
    // Installation is allowed only for a detected touchscreen and a catalog match
    // whose concrete matched ID is actually reported by that same device.
    public static bool IsAllowed(HardwareDevice device, DriverMatch? match)
    {
        if (match is null ||
            !DeviceClassifier.IsTouchscreen(device) ||
            !match.Package.DeviceType.Equals("Touchscreen", StringComparison.OrdinalIgnoreCase))
            return false;

        var actualIds = device.HardwareIds.Concat(device.CompatibleIds);
        if (!actualIds.Any(id => id.Equals(match.MatchedId, StringComparison.OrdinalIgnoreCase)))
            return false;

        var supportedPatterns = match.Score >= 1000
            ? match.Package.SupportedHardwareIds
            : match.Package.SupportedCompatibleIds;

        return supportedPatterns.Any(pattern => MatchesPattern(pattern, match.MatchedId));
    }

    private static bool MatchesPattern(string? pattern, string actual)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            return false;

        pattern = pattern.Trim();
        return pattern.EndsWith('*')
            ? actual.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase)
            : actual.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }
}
