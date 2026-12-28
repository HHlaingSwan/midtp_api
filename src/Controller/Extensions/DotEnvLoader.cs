namespace Idtp.Controller.Extensions;

internal static class DotEnvLoader
{
    /// <summary>
    /// Loads key=value pairs from the nearest local .env file (walking up from
    /// the working directory up to 3 levels) without overwriting existing OS or
    /// container environment variables.
    /// </summary>
    public static void Load()
    {
        var envPath = FindDotEnvFile(Directory.GetCurrentDirectory());
        if (envPath is null)
        {
            return;
        }

        foreach (var rawLine in File.ReadAllLines(envPath))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line[7..].Trim();
            }

            var eqIndex = line.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            var key = line[..eqIndex].Trim();
            if (key.Length == 0 || Environment.GetEnvironmentVariable(key) is not null)
            {
                continue;
            }

            var value = line[(eqIndex + 1)..].Trim();
            if (value.Length >= 2 &&
                ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            {
                value = value[1..^1];
            }

            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindDotEnvFile(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        for (var depth = 0; depth <= 3 && dir is not null; depth++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
