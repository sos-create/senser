namespace Senser.Core;

public static class DriverCatalogMatcher
{
    public static IReadOnlyList<DriverMatch> FindMatches(
        DriverCatalog catalog,
        HardwareDevice device,
        int windowsBuild,
        string architecture,
        string driversRoot)
    {
        if (catalog.SchemaVersion != 1 || !DeviceClassifier.IsTouchscreen(device))
            return [];

        var matches = new List<DriverMatch>();

        foreach (var package in catalog.Packages)
        {
            if (!package.Enabled ||
                !package.DeviceType.Equals("Touchscreen", StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(package.Architecture) &&
                 !package.Architecture.Equals(architecture, StringComparison.OrdinalIgnoreCase)) ||
                windowsBuild < package.MinWindowsBuild ||
                windowsBuild > package.MaxWindowsBuild)
                continue;

            if (!TryResolveInsideRoot(driversRoot, package.InfPath, out var infPath) ||
                !TryResolveInsideRoot(driversRoot, package.CatalogPath, out var catalogPath) ||
                !File.Exists(infPath) || !File.Exists(catalogPath))
                continue;

            string infText;
            try { infText = File.ReadAllText(infPath); }
            catch { continue; }

            // PnPUtil/Windows validates the package signature and integrity at install time.
            if (!infText.Contains(Path.GetFileName(catalogPath), StringComparison.OrdinalIgnoreCase))
                continue;

            var bestScore = 0;
            var bestId = "";

            foreach (var hardwareId in device.HardwareIds)
            {
                foreach (var supportedId in package.SupportedHardwareIds)
                {
                    if (MatchesPattern(supportedId, hardwareId) &&
                        infText.Contains(hardwareId, StringComparison.OrdinalIgnoreCase) &&
                        bestScore < 1000)
                    {
                        bestScore = 1000;
                        bestId = hardwareId;
                    }
                }
            }

            foreach (var compatibleId in device.CompatibleIds)
            {
                foreach (var supportedId in package.SupportedCompatibleIds)
                {
                    if (MatchesPattern(supportedId, compatibleId) &&
                        infText.Contains(compatibleId, StringComparison.OrdinalIgnoreCase) &&
                        bestScore < 500)
                    {
                        bestScore = 500;
                        bestId = compatibleId;
                    }
                }
            }

            if (bestScore > 0)
                matches.Add(new DriverMatch(package, bestScore, bestId, infPath, catalogPath));
        }

        return matches.OrderByDescending(match => match.Score).ToArray();
    }

    private static bool MatchesPattern(string? pattern, string? actual)
    {
        if (string.IsNullOrWhiteSpace(pattern) || string.IsNullOrWhiteSpace(actual))
            return false;

        pattern = pattern.Trim();
        actual = actual.Trim();

        // Only a trailing '*' is supported. Broad/regex matching is deliberately disabled.
        if (pattern.EndsWith('*'))
            return actual.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase);

        return actual.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryResolveInsideRoot(string root, string relativePath, out string fullPath)
    {
        fullPath = "";
        if (string.IsNullOrWhiteSpace(root) ||
            string.IsNullOrWhiteSpace(relativePath) ||
            Path.IsPathRooted(relativePath))
            return false;

        try
        {
            var rootPath = Path.GetFullPath(root)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(Path.Combine(rootPath, relativePath));
            if (!candidate.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
                return false;

            fullPath = candidate;
            return true;
        }
        catch
        {
            return false;
        }
    }
}
