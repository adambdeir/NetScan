namespace NetScan.Services;

/// <summary>
/// Provides small, safe INI-style configuration support for NetScan.
/// The implementation intentionally avoids external packages and COM dependencies so it remains
/// portable in a standard .NET Windows Forms application.
/// </summary>
public static class IniFile
{
    #region Constants

    public const string IniFilePath = @"C:\Temp\NetScan\NetScan.ini";
    private const string DefaultOutputFolderKey = "OutputFolder";

    #endregion

    #region Public Methods

    /// <summary>
    /// Creates the default INI file if it does not exist.
    /// This method exists so operators have a visible configuration file from the first launch.
    /// </summary>
    public static void EnsureDefaultConfiguration()
    {
        try
        {
            Directory.CreateDirectory(AppLogger.BaseFolder);

            if (!File.Exists(IniFilePath))
            {
                var lines = new[]
                {
                    "# NetScan configuration",
                    "# Future scanner settings, API tokens, feature flags, or bridge options can be added here.",
                    $"OutputFolder={AppLogger.BaseFolder}\\"
                };

                File.WriteAllLines(IniFilePath, lines);
                AppLogger.LogInfo($"Created default INI file at {IniFilePath}.");
            }
            else
            {
                AppLogger.LogInfo($"INI file found at {IniFilePath}.");
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to ensure default INI configuration.", ex);
        }
    }

    /// <summary>
    /// Reads the configured output folder and returns a safe default when the INI is missing or invalid.
    /// </summary>
    public static string ReadOutputFolder()
    {
        try
        {
            string? value = ReadValue(DefaultOutputFolderKey);
            return string.IsNullOrWhiteSpace(value) ? $@"{AppLogger.BaseFolder}\" : value;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to read output folder from INI.", ex);
            return $@"{AppLogger.BaseFolder}\";
        }
    }

    /// <summary>
    /// Saves the output folder to the INI file so the next run starts with the operator's last selection.
    /// </summary>
    public static void WriteOutputFolder(string outputFolder)
    {
        try
        {
            WriteValue(DefaultOutputFolderKey, outputFolder);
            AppLogger.LogInfo($"Saved output folder to INI: {outputFolder}");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to save output folder to INI.", ex);
        }
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Reads a key=value pair from the simple INI file while ignoring blank lines and comments.
    /// </summary>
    private static string? ReadValue(string key)
    {
        if (!File.Exists(IniFilePath))
        {
            EnsureDefaultConfiguration();
        }

        foreach (string line in File.ReadAllLines(IniFilePath))
        {
            string trimmed = line.Trim();

            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            int separatorIndex = trimmed.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            string currentKey = trimmed[..separatorIndex].Trim();
            if (string.Equals(currentKey, key, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[(separatorIndex + 1)..].Trim();
            }
        }

        return null;
    }

    /// <summary>
    /// Updates or appends one key=value pair without disturbing unrelated future settings.
    /// </summary>
    private static void WriteValue(string key, string value)
    {
        Directory.CreateDirectory(AppLogger.BaseFolder);

        var lines = File.Exists(IniFilePath)
            ? File.ReadAllLines(IniFilePath).ToList()
            : new List<string>
            {
                "# NetScan configuration",
                "# Future scanner settings, API tokens, feature flags, or bridge options can be added here."
            };

        bool updated = false;
        for (int index = 0; index < lines.Count; index++)
        {
            string trimmed = lines[index].Trim();
            if (trimmed.StartsWith("#", StringComparison.Ordinal) || !trimmed.Contains('='))
            {
                continue;
            }

            string currentKey = trimmed[..trimmed.IndexOf('=')].Trim();
            if (string.Equals(currentKey, key, StringComparison.OrdinalIgnoreCase))
            {
                lines[index] = $"{key}={value}";
                updated = true;
                break;
            }
        }

        if (!updated)
        {
            lines.Add($"{key}={value}");
        }

        File.WriteAllLines(IniFilePath, lines);
    }

    #endregion
}
