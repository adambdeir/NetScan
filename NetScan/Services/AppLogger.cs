using System.Text;

namespace NetScan.Services;

/// <summary>
/// Provides safe append-only application logging for NetScan.
/// All methods swallow logging failures by design because diagnostics should never crash the UI.
/// </summary>
public static class AppLogger
{
    #region Constants

    public const string ApplicationName = "NetScan";
    public const string BaseFolder = @"C:\Temp\NetScan";
    public const string LogFilePath = @"C:\Temp\NetScan\NetScan.log";

    #endregion

    #region Public Logging Methods

    /// <summary>
    /// Logs an informational application event such as startup, shutdown, button clicks, or normal progress.
    /// </summary>
    public static void LogInfo(string message)
    {
        WriteLogEntry("INFO", message, null);
    }

    /// <summary>
    /// Logs a warning when the application can continue but the operator should know about a risk.
    /// </summary>
    public static void LogWarning(string message)
    {
        WriteLogEntry("WARN", message, null);
    }

    /// <summary>
    /// Logs an error and optional exception details, including inner exceptions, for later troubleshooting.
    /// </summary>
    public static void LogError(string message, Exception? ex = null)
    {
        WriteLogEntry("ERROR", message, ex);
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Writes one timestamped log line and optional exception block to disk.
    /// The method intentionally catches all exceptions so logging never becomes a new failure source.
    /// </summary>
    private static void WriteLogEntry(string level, string message, Exception? ex)
    {
        try
        {
            Directory.CreateDirectory(BaseFolder);

            var builder = new StringBuilder();
            builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
            builder.Append(" [");
            builder.Append(level);
            builder.Append("] ");
            builder.AppendLine(message);

            if (ex != null)
            {
                AppendException(builder, ex, 0);
            }

            File.AppendAllText(LogFilePath, builder.ToString());
        }
        catch
        {
            // Logging must never crash the application.
        }
    }

    /// <summary>
    /// Recursively appends exception details so inner exception chains are preserved in the log.
    /// </summary>
    private static void AppendException(StringBuilder builder, Exception ex, int depth)
    {
        builder.AppendLine($"Exception Level {depth}: {ex.GetType().FullName}");
        builder.AppendLine($"Message: {ex.Message}");
        builder.AppendLine($"StackTrace: {ex.StackTrace}");

        if (ex.InnerException != null)
        {
            AppendException(builder, ex.InnerException, depth + 1);
        }
    }

    #endregion
}
