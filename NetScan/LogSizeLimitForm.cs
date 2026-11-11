using NetScan.Services;

namespace NetScan;

/// <summary>
/// What the user decided to do about a log file that has reached its size limit.
/// </summary>
public enum LogSizeLimitChoice
{
    /// <summary>Leave the log exactly as it is and ask again later.</summary>
    KeepForNow,

    /// <summary>Save a copy of the full log somewhere the user picks, then empty the log.</summary>
    SaveCopyAndStartFresh,

    /// <summary>Permanently delete everything in the log and start fresh.</summary>
    DeleteAndStartFresh
}

/// <summary>
/// Asks the user what to do once NetScan.log reaches the size limit set in the INI file.
/// NetScan never trims or deletes the log by itself; this dialog only records the user's choice,
/// and MainForm carries it out. Closing the window counts as "Keep for now".
/// </summary>
public partial class LogSizeLimitForm : Form
{
    #region Constructor

    /// <summary>
    /// Creates the dialog. Layout and event wiring live in LogSizeLimitForm.Designer.cs.
    /// </summary>
    public LogSizeLimitForm()
    {
        InitializeComponent();
    }

    #endregion

    #region Properties

    /// <summary>
    /// The user's decision. Stays KeepForNow unless one of the start-fresh buttons is clicked.
    /// </summary>
    public LogSizeLimitChoice Choice { get; private set; } = LogSizeLimitChoice.KeepForNow;

    #endregion

    #region Public Methods

    /// <summary>
    /// Fills in the message with the log's location, its current size, and the configured limit.
    /// </summary>
    public void ShowLogDetails(string logFilePath, long logSizeBytes, int limitMegabytes)
    {
        lblMessage.Text =
            $"The NetScan log has grown to {FormatMegabytes(logSizeBytes)}, which is over the {limitMegabytes} MB limit set in the INI file.\n\n" +
            $"{logFilePath}\n\n" +
            "NetScan will not remove anything from the log unless you choose to. What would you like to do?\n\n" +
            "Save a Copy, Then Start Fresh: pick where the full log is saved, then the log is emptied.\n" +
            "Delete Everything and Start Fresh: the log is emptied and its contents are gone for good.\n" +
            "Keep It for Now: nothing changes. NetScan asks again after the log grows further, or the next time it starts.";
    }

    #endregion

    #region Event Handlers

    /// <summary>
    /// Records that the user wants a copy saved before the log is emptied.
    /// </summary>
    private void cmdSaveCopy_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Log size dialog: Save a Copy, Then Start Fresh clicked.");
        Choice = LogSizeLimitChoice.SaveCopyAndStartFresh;
        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>
    /// Records that the user wants the log emptied without keeping a copy.
    /// MainForm asks once more for confirmation before anything is deleted.
    /// </summary>
    private void cmdDeleteLog_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Log size dialog: Delete Everything and Start Fresh clicked.");
        Choice = LogSizeLimitChoice.DeleteAndStartFresh;
        DialogResult = DialogResult.OK;
        Close();
    }

    /// <summary>
    /// Leaves the log untouched.
    /// </summary>
    private void cmdKeepLog_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Log size dialog: Keep It for Now clicked.");
        Choice = LogSizeLimitChoice.KeepForNow;
        DialogResult = DialogResult.Cancel;
        Close();
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Formats a byte count as megabytes with one decimal place, for example "12.4 MB".
    /// </summary>
    private static string FormatMegabytes(long bytes)
    {
        return $"{bytes / (1024.0 * 1024.0):0.0} MB";
    }

    #endregion
}
