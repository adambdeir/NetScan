namespace NetScan.Services;

/// <summary>
/// Validates and prepares output directories used by NetScan logs and scan reports.
/// File system work is centralized here so UI code can show clean messages without duplicating IO checks.
/// </summary>
public static class DirectoryHelper
{
    #region Public Methods

    /// <summary>
    /// Ensures an output folder exists and verifies that the application can write to it.
    /// </summary>
    public static DirectoryValidationResult EnsureOutputFolder(string outputFolder)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(outputFolder))
            {
                return DirectoryValidationResult.Fail("Output folder is required.");
            }

            Directory.CreateDirectory(outputFolder);

            string testFile = Path.Combine(outputFolder, $"NetScan_WriteTest_{Guid.NewGuid():N}.tmp");
            File.WriteAllText(testFile, "NetScan write test");
            File.Delete(testFile);

            AppLogger.LogInfo($"Validated output folder: {outputFolder}");
            return DirectoryValidationResult.Pass(outputFolder);
        }
        catch (UnauthorizedAccessException ex)
        {
            AppLogger.LogError($"Access denied while validating output folder: {outputFolder}", ex);
            return DirectoryValidationResult.Fail("Access denied. Choose a folder where NetScan can write reports.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to validate output folder: {outputFolder}", ex);
            return DirectoryValidationResult.Fail("Unable to create or write to the selected output folder.");
        }
    }

    #endregion
}

/// <summary>
/// Provides a clean result from directory validation without throwing UI-facing exceptions.
/// </summary>
public sealed class DirectoryValidationResult
{
    #region Constructors

    private DirectoryValidationResult(bool isValid, string folderPath, string message)
    {
        IsValid = isValid;
        FolderPath = folderPath;
        Message = message;
    }

    #endregion

    #region Public Properties

    public bool IsValid { get; }

    public string FolderPath { get; }

    public string Message { get; }

    #endregion

    #region Factory Methods

    /// <summary>
    /// Creates a successful validation result.
    /// </summary>
    public static DirectoryValidationResult Pass(string folderPath)
    {
        return new DirectoryValidationResult(true, folderPath, "Output folder is ready.");
    }

    /// <summary>
    /// Creates a failed validation result with a user-friendly message.
    /// </summary>
    public static DirectoryValidationResult Fail(string message)
    {
        return new DirectoryValidationResult(false, string.Empty, message);
    }

    #endregion
}
