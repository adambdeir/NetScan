namespace NetScan;

static class Program
{
    #region Application Entry Point

    /// <summary>
    /// Application entry point.
    /// This method exists so all process-level startup work is performed in one safe location:
    /// WinForms initialization, crash logging registration, INI bootstrap, and launch of MainForm.
    /// </summary>
    [STAThread]
    static void Main()
    {
        try
        {
            ApplicationConfiguration.Initialize();

            Services.CrashLogger.RegisterGlobalHandlers();
            Services.AppLogger.LogInfo("Application start.");
            Services.IniFile.EnsureDefaultConfiguration();
            Services.BundledFilesInstaller.InstallOuiDatabase();

            Application.Run(new MainForm());

            Services.AppLogger.LogInfo("Application exit.");
        }
        catch (Exception ex)
        {
            // This final guard exists only for startup failures that happen before WinForms handlers are active.
            Services.CrashLogger.LogCrash(ex);
            Services.AppLogger.LogError("Fatal startup error.", ex);
            MessageBox.Show(
                "NetScan encountered a startup error. Details were written to the NetScan crash log.",
                "NetScan Startup Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    #endregion
}