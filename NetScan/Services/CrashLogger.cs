using System.Text;

namespace NetScan.Services;

/// <summary>
/// Captures unhandled exceptions from UI and background threads.
/// Crash logging is intentionally isolated from normal logging so a fatal failure is still recorded
/// even when the normal application flow cannot continue.
/// </summary>
public static class CrashLogger
{
    #region Constants

    public const string CrashLogFilePath = @"C:\Temp\NetScan\CrashLog.txt";

    #endregion

    #region Public Methods

    /// <summary>
    /// Registers process-level exception handlers for both WinForms UI errors and non-UI thread errors.
    /// This method should be called once during application startup.
    /// </summary>
    public static void RegisterGlobalHandlers()
    {
        try
        {
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to register crash handlers.", ex);
        }
    }

    /// <summary>
    /// Writes crash details to the dedicated crash log without throwing additional exceptions.
    /// </summary>
    public static void LogCrash(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(AppLogger.BaseFolder);

            var builder = new StringBuilder();
            builder.AppendLine("============================================================");
            builder.AppendLine($"Crash Date/Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
            AppendException(builder, ex, 0);
            builder.AppendLine();

            File.AppendAllText(CrashLogFilePath, builder.ToString());
        }
        catch
        {
            // Crash logging must never crash the application further.
        }
    }

    #endregion

    #region Event Handlers

    /// <summary>
    /// Handles unhandled WinForms UI thread exceptions.
    /// </summary>
    private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
    {
        LogCrash(e.Exception);
        AppLogger.LogError("Unhandled UI thread exception.", e.Exception);
    }

    /// <summary>
    /// Handles unhandled non-UI exceptions that reach the AppDomain boundary.
    /// </summary>
    private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogCrash(ex);
            AppLogger.LogError("Unhandled AppDomain exception.", ex);
        }
    }

    /// <summary>
    /// Handles unobserved task exceptions so background failures are logged for review.
    /// </summary>
    private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogCrash(e.Exception);
        AppLogger.LogError("Unobserved task exception.", e.Exception);
        e.SetObserved();
    }

    #endregion

    #region Private Helpers

    /// <summary>
    /// Adds exception details and all inner exceptions to the crash log.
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
