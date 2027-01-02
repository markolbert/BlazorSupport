namespace J4JSoftware.BlazorSupport;

public static class LinuxPathValidator
{
    private const string ForbiddenWebRootPrefix = "/var/www";

    public static void EnsureSafeLinuxPath(
        string? path,
        string settingName,
        string? contentRootPath = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                $"'{settingName}' must be configured to an absolute path outside '{ForbiddenWebRootPrefix}' on Linux.");
        }

        var normalized = NormalizeUnixPath(path);

        if (!normalized.StartsWith('/'))
        {
            throw new InvalidOperationException(
                $"'{settingName}' ('{path}') must be an absolute path on Linux so persistent files are not stored inside the app folder.");
        }

        if (IsEqualOrUnder(normalized, ForbiddenWebRootPrefix))
        {
            throw new InvalidOperationException(
                $"'{settingName}' ('{path}') must not be inside '{ForbiddenWebRootPrefix}'. Use a dedicated directory such as '/var/keys/...' or '/var/lib/...'.");
        }

        if (!string.IsNullOrWhiteSpace(contentRootPath))
        {
            var normalizedContentRoot = NormalizeUnixPath(contentRootPath);
            if (IsEqualOrUnder(normalized, normalizedContentRoot))
            {
                throw new InvalidOperationException(
                    $"'{settingName}' ('{path}') must be outside the application content root ('{contentRootPath}') on Linux.");
            }
        }
    }

    private static string NormalizeUnixPath(string rawPath)
    {
        var replaced = rawPath.Trim().Replace('\\', '/');
        while (replaced.Contains("//", StringComparison.Ordinal))
        {
            replaced = replaced.Replace("//", "/", StringComparison.Ordinal);
        }

        return replaced.Length > 1 ? replaced.TrimEnd('/') : replaced;
    }

    private static bool IsEqualOrUnder(string path, string basePath) =>
        string.Equals(path, basePath, StringComparison.OrdinalIgnoreCase)
        || path.StartsWith(basePath + "/", StringComparison.OrdinalIgnoreCase);
}

