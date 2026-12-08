using System.Diagnostics;
using System.Net;
using NetScan.Controls;
using NetScan.Models;
using NetScan.Services;

namespace NetScan;

/// <summary>
/// Main WinForms UI for NetScan.
/// This code-behind file contains behavior only. Designer-created layout, control properties, and
/// event wiring stay in MainForm.Designer.cs to preserve the standard WinForms split pattern.
/// </summary>
public partial class MainForm : Form
{
    #region Fields

    private readonly INetworkScanner scanner = new NativeNetworkScannerBridge();
    private readonly DeviceNameResolver deviceNameResolver = new();
    private readonly AssetHistoryStore assetHistoryStore = new();
    private readonly List<DeviceScanResult> currentScanResults = new();
    private readonly List<Task> postProcessingTasks = new();
    private CancellationTokenSource? scanCancellationTokenSource;
    private CancellationTokenSource enrichmentCancellationTokenSource = new();
    private ScanRunContext? currentScanRunContext;
    private ScanJsonlWriter? jsonlWriter;
    private DateTime lastThroughputLogUtc = DateTime.MinValue;
    private bool scanIsRunning;
    private bool rebuildingResultsGrid;
    private readonly HashSet<string> expandedIpAddresses = new(StringComparer.OrdinalIgnoreCase);
    private int logSizeLimitMegabytes = IniFile.DefaultLogSizeLimitMegabytes;
    private long logSizeReminderThresholdBytes;
    private bool logSizePromptOpen;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates MainForm and initializes designer controls only.
    /// Runtime setup is intentionally handled by MainForm_Load.
    /// </summary>
    public MainForm()
    {
        InitializeComponent();
    }

    #endregion

    #region Form Events

    /// <summary>
    /// Performs startup tasks that depend on initialized controls: defaults, folders, logging, and admin warning.
    /// </summary>
    private void MainForm_Load(object sender, EventArgs e)
    {
        try
        {
            AppLogger.LogInfo("MainForm load started.");
            ApplyProductIdentity();
            UpdateOnlineOnlyToggleText();
            UpdateDeepProbeSubOptionState();
            UpdateRangeModeState();
            UpdateRecordCounts();
            ApplyLocalNetworkDefaults();
            txtOutputFolder.Text = IniFile.ReadOutputFolder();

            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(txtOutputFolder.Text);
            if (!directoryResult.IsValid)
            {
                lblStatus.Text = directoryResult.Message;
                AppendProgressMessage(directoryResult.Message);
            }

            CheckAdministratorStatus();
            LoadEngineSettings();
            LoadLogSizeLimit();
            LoadHelpGuide();
            ApplyScanLayout();
            AppendProgressMessage("NetScan UI initialized. Ready to start ICMP/ping and port audit checks.");
            AppLogger.LogInfo("MainForm load completed.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("MainForm load failed.", ex);
            MessageBox.Show("NetScan could not complete startup initialization. Details were written to the log.", "Startup Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Puts the Mastermind Corp name and the compiled version on the window, the header, and the Help tab.
    /// The version text is the informational version stamped from BuildVersion.txt at compile time.
    /// </summary>
    private void ApplyProductIdentity()
    {
        Text = ProductIdentity.WindowTitle;
        lblAppTitle.Text = "NetScan";
        lblAppSubtitle.Text = $"{ProductIdentity.Company}  •  Version {ProductIdentity.Version}";
        lblHelpProduct.Text = "NetScan";
        lblHelpCompanyVersion.Text = $"{ProductIdentity.Company}  •  Version {ProductIdentity.Version}";
        lblHelpDescription.Text = ProductIdentity.Summary;
        lnkCompanyWebsite.Text = ProductIdentity.CompanyUrl;
        LoadCompanyLogo();
        LoadWindowIcon();
        AppLogger.LogInfo($"Product identity applied. {ProductIdentity.WindowTitle}");
    }

    /// <summary>
    /// Loads the Mastermind Corp wordmark from the embedded resource so the Help tab still shows it
    /// when the application is published as a single file.
    /// </summary>
    private void LoadCompanyLogo()
    {
        using Stream? stream = typeof(MainForm).Assembly.GetManifestResourceStream("NetScan.Assets.MastermindCorp.png");
        if (stream == null)
        {
            AppLogger.LogInfo("Company logo resource was not embedded. The Help tab will show the product text without the wordmark.");
            return;
        }

        using Image source = Image.FromStream(stream);
        picCompanyLogo.Image = new Bitmap(source);
    }

    /// <summary>
    /// Uses the icon embedded in the executable for the window and taskbar.
    /// </summary>
    private void LoadWindowIcon()
    {
        string executablePath = Application.ExecutablePath;
        if (!File.Exists(executablePath))
        {
            return;
        }

        Icon? windowIcon = Icon.ExtractAssociatedIcon(executablePath);
        if (windowIcon != null)
        {
            Icon = windowIcon;
        }
    }

    /// <summary>
    /// Opens the Mastermind Corp site from the Help tab.
    /// </summary>
    private void lnkCompanyWebsite_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
    {
        try
        {
            AppLogger.LogInfo($"Help website link clicked. {ProductIdentity.CompanyUrl}");
            Process.Start(new ProcessStartInfo
            {
                FileName = ProductIdentity.CompanyUrl,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Could not open the Mastermind Corp website.", ex);
            MessageBox.Show(
                "NetScan could not open the Mastermind Corp website. Details were written to the log.",
                "Help",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Runs the scan layout once more after the window first appears, when every panel has its
    /// final on-screen size. The pass during Load can run before the window reaches that size.
    /// </summary>
    private void MainForm_Shown(object sender, EventArgs e)
    {
        try
        {
            ApplyScanLayout();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to apply the scan layout after the window was shown.", ex);
        }

        // Check the log once now that the window is visible, so the question has a parent window.
        tmrLogSizeCheck.Start();
        CheckLogSizeLimit();
    }

    /// <summary>
    /// Checks the log size once a minute while NetScan is open.
    /// </summary>
    private void tmrLogSizeCheck_Tick(object sender, EventArgs e)
    {
        CheckLogSizeLimit();
    }

    /// <summary>
    /// Sizes the header and settings to their content after the window is resized, and gives the
    /// leftover height to the results grid. Docking those panels was stretching an empty band
    /// inside the settings card and clipping the company line in the header.
    /// </summary>
    private void MainForm_Resize(object sender, EventArgs e)
    {
        try
        {
            ApplyScanLayout();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to resize the scan layout.", ex);
        }
    }

    /// <summary>
    /// Measures the header, settings card, and status strip, then locks those rows to that height
    /// so the percent row — the results grid — receives everything that remains.
    /// </summary>
    private void ApplyScanLayout()
    {
        if (layoutMain.RowStyles.Count < 4 || layoutMain.ClientSize.Width <= 0)
        {
            return;
        }

        int width = layoutMain.ClientSize.Width;
        // Measure the inner content, not the panel's current height. The panel height is what
        // was stretched, so including it would keep the empty band in place.
        int headerHeight = MeasureContentHeight(layoutHeader, width - pnlHeader.Padding.Horizontal) + pnlHeader.Padding.Vertical + pnlHeader.Margin.Vertical;
        // The scan target card and the option cards share one row. The buttons are spread first
        // because their widths decide whether they wrap, which changes the target card's height.
        // Widths come from the 40/60 column split of layoutMain's width, not from the child panels,
        // because the children can still hold stale sizes when this runs during load or a resize.
        int cardsWidth = width - layoutCard.Margin.Horizontal;
        int targetColumnWidth = (int)(cardsWidth * (layoutCard.ColumnStyles[0].Width / 100F));
        int optionsColumnWidth = cardsWidth - targetColumnWidth;
        int targetInnerWidth = targetColumnWidth - layoutTargetColumn.Margin.Horizontal;
        int scanActionsWidth = targetInnerWidth / 2;
        int resultActionsWidth = targetInnerWidth - scanActionsWidth;
        int optionsWidth = optionsColumnWidth - layoutScanOptions.Margin.Horizontal - layoutScanOptions.Padding.Horizontal;

        ArrangeActionButtons(layoutScanButtons, scanActionsWidth - cardScanActions.Margin.Horizontal - cardScanActions.Padding.Horizontal);
        ArrangeActionButtons(layoutResultButtons, resultActionsWidth - cardResultActions.Margin.Horizontal - cardResultActions.Padding.Horizontal);
        layoutMain.PerformLayout();
        layoutCard.PerformLayout();
        layoutTargetColumn.PerformLayout();
        layoutScanTarget.PerformLayout();

        int inputsHeight = MeasureTableHeight(layoutScanTarget) + cardScanTarget.Padding.Vertical;
        int actionsHeight = Math.Max(
            cardScanActions.GetPreferredSize(new Size(scanActionsWidth - cardScanActions.Margin.Horizontal, 0)).Height,
            cardResultActions.GetPreferredSize(new Size(resultActionsWidth - cardResultActions.Margin.Horizontal, 0)).Height);

        (int inputsRowHeight, int actionsRowHeight) = ArrangeOptionCards(optionsWidth, inputsHeight, actionsHeight);
        layoutTargetColumn.RowStyles[0].SizeType = SizeType.Absolute;
        layoutTargetColumn.RowStyles[0].Height = inputsRowHeight + cardScanTarget.Margin.Vertical;
        layoutTargetColumn.RowStyles[1].SizeType = SizeType.Absolute;
        layoutTargetColumn.RowStyles[1].Height = actionsRowHeight;
        int settingsHeight = inputsRowHeight + cardScanTarget.Margin.Vertical + actionsRowHeight + layoutCard.Margin.Vertical;
        int statusHeight = MeasureContentHeight(layoutStatus, width) + layoutStatus.Margin.Vertical;

        // A two-line header (product name plus company and version) needs more than one text line.
        headerHeight = Math.Max(headerHeight, 48);
        settingsHeight = Math.Max(settingsHeight, 120);
        statusHeight = Math.Max(statusHeight, 44);

        layoutMain.RowStyles[0].SizeType = SizeType.Absolute;
        layoutMain.RowStyles[0].Height = headerHeight;
        layoutMain.RowStyles[1].SizeType = SizeType.Absolute;
        layoutMain.RowStyles[1].Height = settingsHeight;
        layoutMain.RowStyles[2].SizeType = SizeType.Absolute;
        layoutMain.RowStyles[2].Height = statusHeight;

        ApplyResultsSplitLayout();
    }

    /// <summary>
    /// Returns the height the control needs when laid out at the given width.
    /// The current control height is ignored because docking can leave it taller than its contents.
    /// </summary>
    private static int MeasureContentHeight(Control control, int width)
    {
        Size preferred = control.GetPreferredSize(new Size(Math.Max(width, 100), 0));
        return Math.Max(preferred.Height, 1);
    }

    /// <summary>
    /// Returns the height a table of auto-sized rows needs at its current column widths.
    /// Each child is measured at the width of its own cell, so wrapping lanes report their real
    /// line count. TableLayoutPanel.GetPreferredSize measures flow panels too narrow and over-reports.
    /// </summary>
    private static int MeasureTableHeight(TableLayoutPanel table)
    {
        int[] columnWidths = table.GetColumnWidths();
        int[] rowHeights = new int[Math.Max(table.RowCount, 1)];

        foreach (Control child in table.Controls)
        {
            TableLayoutPanelCellPosition position = table.GetPositionFromControl(child);
            if (position.Row < 0 || position.Row >= rowHeights.Length || position.Column < 0)
            {
                continue;
            }

            int lastColumn = Math.Min(columnWidths.Length, position.Column + table.GetColumnSpan(child));
            int cellWidth = 0;
            for (int column = position.Column; column < lastColumn; column++)
            {
                cellWidth += columnWidths[column];
            }

            int childHeight = child is TableLayoutPanel nestedTable
                ? MeasureTableHeight(nestedTable)
                : child.GetPreferredSize(new Size(Math.Max(cellWidth - child.Margin.Horizontal, 1), 0)).Height;
            rowHeights[position.Row] = Math.Max(rowHeights[position.Row], childHeight + child.Margin.Vertical);
        }

        return rowHeights.Sum() + table.Padding.Vertical;
    }

    /// <summary>
    /// Widens the buttons in one action card so the row ends flush with the card's right edge.
    /// Each button keeps at least its natural width and shares the leftover space equally. When the
    /// card is too narrow even for natural widths, the row wraps rather than clipping text.
    /// </summary>
    private void ArrangeActionButtons(FlowLayoutPanel buttonFlow, int availableWidth)
    {
        const int minimumButtonWidth = 84;
        const int textPadding = 24;

        // The caption label shares the flow panel; only the buttons are resized.
        List<ButtonBase> buttons = buttonFlow.Controls.OfType<ButtonBase>().ToList();
        if (buttons.Count == 0 || availableWidth <= 0)
        {
            return;
        }

        // The Online Only toggle switches between "On" and "Off", so it is measured with the longer label.
        int[] naturalWidths = buttons
            .Select(button => Math.Max(
                minimumButtonWidth,
                TextRenderer.MeasureText(button == chkOnlineOnly ? "Online Only: Off" : button.Text, button.Font).Width
                    + button.Padding.Horizontal + textPadding))
            .ToArray();
        int usableWidth = availableWidth - buttonFlow.Padding.Horizontal;

        // Group the buttons into the lines the flow panel will produce at natural widths.
        List<List<int>> lines = new List<List<int>>();
        int lineWidth = 0;
        for (int index = 0; index < buttons.Count; index++)
        {
            int buttonWidth = naturalWidths[index] + buttons[index].Margin.Horizontal;
            if (lines.Count == 0 || lineWidth + buttonWidth > usableWidth)
            {
                lines.Add(new List<int>());
                lineWidth = 0;
            }

            lines[^1].Add(index);
            lineWidth += buttonWidth;
        }

        // Each line shares its leftover space equally; the last button on the line absorbs the
        // rounding remainder so every line ends exactly at the card edge.
        foreach (List<int> line in lines)
        {
            int extraWidth = Math.Max(0, usableWidth - line.Sum(index => naturalWidths[index] + buttons[index].Margin.Horizontal));
            int share = extraWidth / line.Count;
            int remainder = extraWidth - (share * line.Count);
            for (int position = 0; position < line.Count; position++)
            {
                int index = line[position];
                buttons[index].Width = naturalWidths[index] + share + (position == line.Count - 1 ? remainder : 0);
            }
        }
    }

    /// <summary>
    /// Sizes the five option cards and returns the heights for the two rows of left-hand cards.
    /// Cards go left to right and start a new line when the next one does not fit (Identify always
    /// starts its own line). The last card on each line is widened to reach the right edge, and every
    /// card on a line gets the line's tallest height, so edges line up like a grid.
    /// With two option lines, each line shares its height with the left card beside it (addresses
    /// beside the first line, buttons beside the second), so the gaps on both sides line up too.
    /// Otherwise whichever side is shorter grows so both sides end together.
    /// </summary>
    private (int InputsRowHeight, int ActionsRowHeight) ArrangeOptionCards(int availableWidth, int inputsHeight, int actionsHeight)
    {
        const int targetsBoxWidth = 80;

        if (availableWidth <= 0)
        {
            return (inputsHeight, actionsHeight);
        }

        // Start from the natural Targets width; a previous pass may have widened the boxes.
        txtAdditionalTargets.Width = targetsBoxWidth;
        txtExclusions.Width = targetsBoxWidth;

        // Same order as layoutScanOptions, so the simulated lines match where the flow panel puts them.
        CardPanel[] cards = { cardMode, cardShards, cardSpeed, cardTargets, cardIdentify };
        var lines = new List<List<CardPanel>>();
        var natural = new Dictionary<CardPanel, Size>();
        int lineWidth = 0;

        foreach (CardPanel card in cards)
        {
            Size size = card.GetPreferredSize(new Size(availableWidth - card.Margin.Horizontal, 0));
            natural[card] = size;
            int outerWidth = size.Width + card.Margin.Horizontal;
            bool forceNewLine = card == cardIdentify;

            if (lines.Count == 0 || forceNewLine || lineWidth + outerWidth > availableWidth)
            {
                lines.Add(new List<CardPanel>());
                lineWidth = 0;
            }

            lines[^1].Add(card);
            lineWidth += outerWidth;        }

        var lineHeights = new List<int>();
        foreach (List<CardPanel> line in lines)
        {
            int usedWidth = line.Sum(card => natural[card].Width + card.Margin.Horizontal);
            int extraWidth = Math.Max(0, availableWidth - usedWidth);
            CardPanel lastCard = line[^1];

            if (lastCard == cardTargets && extraWidth > 0)
            {
                txtAdditionalTargets.Width = targetsBoxWidth + extraWidth;
                txtExclusions.Width = targetsBoxWidth + extraWidth;
            }

            int lineHeight = 0;
            foreach (CardPanel card in line)
            {
                int width = natural[card].Width + (card == lastCard ? extraWidth : 0);
                int height = card == lastCard
                    ? card.GetPreferredSize(new Size(width, 0)).Height
                    : natural[card].Height;
                card.Width = width;
                lineHeight = Math.Max(lineHeight, height);
            }

            lineHeights.Add(lineHeight);
        }

        int inputsRowHeight = inputsHeight;
        int actionsRowHeight = actionsHeight;
        int leftGap = cardScanTarget.Margin.Bottom;

        if (lines.Count == 2)
        {
            lineHeights[0] = inputsRowHeight = Math.Max(inputsHeight, lineHeights[0]);
            lineHeights[1] = actionsRowHeight = Math.Max(actionsHeight, lineHeights[1]);
        }
        else
        {
            // Every line but the last keeps its bottom margin as the gap to the next line.
            int rightHeight = lineHeights.Sum() + lines.Take(lines.Count - 1).Sum(line => line[0].Margin.Bottom);
            int leftHeight = inputsHeight + leftGap + actionsHeight;
            if (rightHeight > leftHeight)
            {
                inputsRowHeight += rightHeight - leftHeight;
            }
            else
            {
                lineHeights[^1] += leftHeight - rightHeight;
            }
        }

        for (int index = 0; index < lines.Count; index++)
        {
            foreach (CardPanel card in lines[index])
            {
                card.Height = lineHeights[index];
            }
        }

        return (inputsRowHeight, actionsRowHeight);
    }

    /// <summary>
    /// Gives the scan results grid everything except a three-line activity log beneath it.
    /// Computed at runtime (rather than a fixed designer value) so it stays valid across window
    /// sizes and DPI settings instead of risking an invalid SplitterDistance.
    /// </summary>
    private void ApplyResultsSplitLayout()
    {
        const int visibleLogLines = 3;
        // Room for the horizontal scroll bar keeps the third line visible when a long line scrolls sideways.
        int desiredLogHeight = (lstDisplayProgress.ItemHeight * visibleLogLines) + SystemInformation.HorizontalScrollBarHeight + 4;

        int availableHeight = splitResults.Height;
        if (availableHeight <= 0)
        {
            return;
        }

        int maxDistance = availableHeight - splitResults.Panel2MinSize - splitResults.SplitterWidth;
        int minDistance = splitResults.Panel1MinSize;
        if (maxDistance <= minDistance)
        {
            return;
        }

        int targetDistance = availableHeight - desiredLogHeight;
        splitResults.SplitterDistance = Math.Clamp(targetDistance, minDistance, maxDistance);
    }

    /// <summary>
    /// Handles closing while a scan is running so the operator can avoid an accidental cancellation.
    /// </summary>
    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        try
        {
            if (!scanIsRunning)
            {
                tmrLogSizeCheck.Stop();
                return;
            }

            DialogResult closeResult = MessageBox.Show("A scan is currently running. Cancel the scan and close NetScan?", "Scan Running", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (closeResult != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }

            scanCancellationTokenSource?.Cancel();
            enrichmentCancellationTokenSource.Cancel();
            AppLogger.LogWarning("Application closing while scan is running. Cancellation requested.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Error while closing MainForm.", ex);
        }
    }

    #endregion

    #region Button Events

    /// <summary>
    /// Opens a folder picker so the operator can choose where CSV reports are written.
    /// </summary>
    private void cmdBrowseOutputFolder_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Browse Output Folder button clicked.");

        try
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select the NetScan report output folder",
                SelectedPath = string.IsNullOrWhiteSpace(txtOutputFolder.Text) ? AppLogger.BaseFolder : txtOutputFolder.Text,
                ShowNewFolderButton = true
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                txtOutputFolder.Text = dialog.SelectedPath;
                IniFile.WriteOutputFolder(dialog.SelectedPath);
                AppendProgressMessage($"Output folder selected: {dialog.SelectedPath}");
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed while browsing for output folder.", ex);
            MessageBox.Show("NetScan could not open the folder browser.", "Browse Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Validates input, starts the scanner asynchronously, updates UI through Progress, and writes a CSV report.
    /// </summary>
    private async void cmdStartScan_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Start Scan button clicked.");

        if (scanIsRunning)
        {
            return;
        }

        try
        {
            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(txtOutputFolder.Text);
            if (!directoryResult.IsValid)
            {
                ShowValidationMessage(directoryResult.Message);
                return;
            }

            ScanRequest? request = BuildValidatedScanRequest(directoryResult.FolderPath);
            if (request == null)
            {
                return;
            }

            if (!ConfirmClearExistingResultsIfNeeded())
            {
                return;
            }

            PrepareUiForScanStart(request);

            using var cancellationTokenSource = new CancellationTokenSource();
            scanCancellationTokenSource = cancellationTokenSource;
            var progress = new Progress<ScanProgressUpdate>(HandleScanProgressUpdate);

            await scanner.ScanAsync(request, progress, cancellationTokenSource.Token);

            if (!cancellationTokenSource.IsCancellationRequested)
            {
                await WaitForPostProcessingAsync();

                // Done before the report so the CSV, Excel, and PDF all show the corrected status.
                List<DeviceScanResult> firewallReplies = FirewallReplyDetector.Apply(currentScanResults);
                string firewallLine = string.Empty;
                if (firewallReplies.Count > 0)
                {
                    assetHistoryStore.CorrectToOffline(firewallReplies);
                    RefreshResultsGrid();
                    firewallLine = $"\n\n{firewallReplies.Count} addresses were answered only by a firewall or router, not a device, and are marked \"Firewall Reply\".";
                    AppendProgressMessage($"{firewallReplies.Count} addresses marked Firewall Reply: only TCP answered, with an identical port pattern and no ARP, ping, or name.");
                }

                string reportPath = ScanReportWriter.WriteCsvReport(request.OutputFolder, currentScanResults);
                string streamPath = jsonlWriter?.Path ?? string.Empty;
                lblStatus.Text = $"Scan completed. Report saved: {reportPath}";
                UpdateRecordCounts();
                AppendProgressMessage($"Report saved: {reportPath}");
                if (!string.IsNullOrWhiteSpace(streamPath))
                {
                    AppendProgressMessage($"JSONL stream saved: {streamPath}");
                }

                AppLogger.LogInfo($"Scan completed. ReportPath={reportPath}, JsonlPath={streamPath}, Records={currentScanResults.Count}");
                string streamLine = string.IsNullOrWhiteSpace(streamPath) ? string.Empty : $"\n\nJSONL stream:\n{streamPath}";
                MessageBox.Show($"Scan completed successfully.\n\nReport saved to:\n{reportPath}{streamLine}{firewallLine}", "Scan Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (OperationCanceledException)
        {
            lblStatus.Text = "Scan cancelled.";
            AppendProgressMessage("Scan cancelled by operator.");
            AppLogger.LogWarning("Scan cancelled by operator.");
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Scan failed. See log for details.";
            AppendProgressMessage("Scan failed. Details were written to the log.");
            AppLogger.LogError("Scan execution failed.", ex);
            MessageBox.Show("NetScan encountered an error while running the scan. Details were written to the log.", "Scan Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            CloseJsonlWriter();
            ResetUiAfterScan();
        }
    }

    /// <summary>
    /// Requests cancellation through the active CancellationTokenSource.
    /// </summary>
    private void cmdCancelScan_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Cancel Scan button clicked.");

        try
        {
            if (!scanIsRunning)
            {
                return;
            }

            scanCancellationTokenSource?.Cancel();
            lblStatus.Text = "Cancellation requested...";
            AppendProgressMessage("Cancellation requested. Waiting for scanner to stop safely.");
            AppLogger.LogWarning("Scan cancellation requested.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to cancel scan.", ex);
            MessageBox.Show("NetScan could not cancel the scan cleanly. Details were written to the log.", "Cancel Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Clears result rows and progress messages after confirmation.
    /// </summary>
    private void cmdClearResults_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Clear Results button clicked.");

        try
        {
            DialogResult result = MessageBox.Show("Clear all scan results and progress messages?", "Clear Results", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }

            ClearResults();
            lblStatus.Text = "Results cleared.";
            AppendProgressMessage("Results cleared.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to clear results.", ex);
            MessageBox.Show("NetScan could not clear results. Details were written to the log.", "Clear Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Opens the selected output folder using the Windows shell.
    /// </summary>
    private void cmdOpenOutputFolder_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Open Output Folder button clicked.");

        try
        {
            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(txtOutputFolder.Text);
            if (!directoryResult.IsValid)
            {
                ShowValidationMessage(directoryResult.Message);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = directoryResult.FolderPath,
                UseShellExecute = true
            });

            AppendProgressMessage($"Opened output folder: {directoryResult.FolderPath}");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to open output folder.", ex);
            MessageBox.Show("NetScan could not open the output folder. Details were written to the log.", "Open Folder Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Exports the current scan results to a real .xlsx workbook (managed ClosedXML, no Excel COM).
    /// The operator may choose the destination via a save dialog; it defaults to the output folder.
    /// </summary>
    private void cmdExportExcel_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Export to Excel button clicked.");

        try
        {
            if (currentScanResults.Count == 0)
            {
                ShowValidationMessage("There are no scan results to export yet. Run a scan first.");
                return;
            }

            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(txtOutputFolder.Text);
            string initialFolder = directoryResult.IsValid ? directoryResult.FolderPath : AppLogger.BaseFolder;

            using var dialog = new SaveFileDialog
            {
                Title = "Export NetScan Results to Excel",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                AddExtension = true,
                InitialDirectory = initialFolder,
                FileName = $"NetScan_Report_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string targetFolder = Path.GetDirectoryName(dialog.FileName) ?? initialFolder;
            string reportPath = ScanExcelReportWriter.WriteExcelReport(targetFolder, dialog.FileName, currentScanResults);

            lblStatus.Text = $"Excel export complete: {reportPath}";
            AppendProgressMessage($"Exported {currentScanResults.Count} records to Excel: {reportPath}");
            AppLogger.LogInfo($"Excel export complete. Path={reportPath}, Records={currentScanResults.Count}");

            DialogResult openResult = MessageBox.Show(
                $"Excel report exported successfully.\n\nSaved to:\n{reportPath}\n\nOpen it now?",
                "Export Complete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (openResult == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = reportPath,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            lblStatus.Text = "Excel export failed. See log for details.";
            AppLogger.LogError("Failed to export results to Excel.", ex);
            MessageBox.Show("NetScan could not export the results to Excel. Details were written to the log.", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Exports the current scan results to a printable landscape PDF table.
    /// The PDF carries the at-a-glance columns; Export to Excel keeps every column.
    /// </summary>
    private void cmdExportPdf_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Export to PDF button clicked.");

        try
        {
            if (currentScanResults.Count == 0)
            {
                ShowValidationMessage("There are no scan results to export yet. Run a scan first.");
                return;
            }

            DirectoryValidationResult directoryResult = DirectoryHelper.EnsureOutputFolder(txtOutputFolder.Text);
            string initialFolder = directoryResult.IsValid ? directoryResult.FolderPath : AppLogger.BaseFolder;

            using var dialog = new SaveFileDialog
            {
                Title = "Export NetScan Results to PDF",
                Filter = "PDF Document (*.pdf)|*.pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                InitialDirectory = initialFolder,
                FileName = $"NetScan_Report_{DateTime.Now:yyyyMMdd_HHmmss}.pdf"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string reportPath = ScanPdfReportWriter.WritePdfReport(dialog.FileName, currentScanResults, DescribeScanScope());

            lblStatus.Text = $"PDF export complete: {reportPath}";
            AppendProgressMessage($"Exported {currentScanResults.Count} records to PDF: {reportPath}");
            AppLogger.LogInfo($"PDF export complete. Path={reportPath}, Records={currentScanResults.Count}");

            DialogResult openResult = MessageBox.Show(
                $"PDF report exported successfully.\n\nSaved to:\n{reportPath}\n\nOpen it now?",
                "Export Complete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information);

            if (openResult == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = reportPath,
                    UseShellExecute = true
                });
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to export results to PDF.", ex);
            MessageBox.Show("NetScan could not export the results to PDF. Details were written to the log.", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Describes what was scanned for the PDF title block: the IP range when Use IP Range is on,
    /// otherwise the subnet and mask, plus any extra targets and exclusions.
    /// </summary>
    private string DescribeScanScope()
    {
        string scope = chkUseRange.Checked
            ? $"{txtRangeStart.Text.Trim()} - {txtRangeEnd.Text.Trim()}"
            : $"{txtSubnet.Text.Trim()} {cboSubnetMask.Text.Split(' ')[0]}";

        if (!string.IsNullOrWhiteSpace(txtAdditionalTargets.Text))
        {
            scope += $"  + {txtAdditionalTargets.Text.Trim()}";
        }

        if (!string.IsNullOrWhiteSpace(txtExclusions.Text))
        {
            scope += $"  excluding {txtExclusions.Text.Trim()}";
        }

        return scope;
    }

    /// <summary>
    /// Opens the full NetScan log file in the default text viewer. The strip under the grid only
    /// shows the latest three lines; the file has the complete history.
    /// </summary>
    private void cmdOpenLogFile_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Open Log File button clicked.");

        try
        {
            if (!File.Exists(AppLogger.LogFilePath))
            {
                MessageBox.Show($"The log file has not been created yet.\n\nExpected location:\n{AppLogger.LogFilePath}", "Open Log File", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = AppLogger.LogFilePath,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to open the log file.", ex);
            MessageBox.Show("NetScan could not open the log file. Details were written to the log.", "Open Log File", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    #endregion

    #region Log Size Limit

    /// <summary>
    /// Reads the log size limit from the INI file. The first reminder fires as soon as the log reaches it.
    /// </summary>
    private void LoadLogSizeLimit()
    {
        logSizeLimitMegabytes = IniFile.ReadLogSizeLimitMegabytes();
        logSizeReminderThresholdBytes = LogSizeLimitBytes;
    }

    /// <summary>
    /// The configured limit converted to bytes.
    /// </summary>
    private long LogSizeLimitBytes => logSizeLimitMegabytes * 1024L * 1024L;

    /// <summary>
    /// Asks the user what to do once the log file passes its size limit.
    /// NetScan never trims, rotates, or deletes the log by itself; nothing changes until the user picks.
    /// The question waits while a scan is running so it does not interrupt the scan, and it is never
    /// shown twice at once. If the user keeps the log, NetScan asks again once the log has grown by
    /// another quarter of the limit, or at the next start.
    /// </summary>
    private void CheckLogSizeLimit()
    {
        if (logSizePromptOpen || scanIsRunning || IsDisposed || !Visible)
        {
            return;
        }

        try
        {
            long logSizeBytes = AppLogger.GetLogFileSize();
            if (logSizeBytes < LogSizeLimitBytes || logSizeBytes < logSizeReminderThresholdBytes)
            {
                return;
            }

            logSizePromptOpen = true;
            AppLogger.LogWarning($"Log file reached its size limit. Size={logSizeBytes} bytes, Limit={logSizeLimitMegabytes} MB. Asking the user what to do.");

            bool resolved = false;
            while (!resolved)
            {
                LogSizeLimitChoice choice;
                using (LogSizeLimitForm dialog = new LogSizeLimitForm())
                {
                    dialog.ShowLogDetails(AppLogger.LogFilePath, logSizeBytes, logSizeLimitMegabytes);
                    dialog.ShowDialog(this);
                    choice = dialog.Choice;
                }

                switch (choice)
                {
                    case LogSizeLimitChoice.SaveCopyAndStartFresh:
                        resolved = SaveLogCopyAndStartFresh(logSizeBytes);
                        break;
                    case LogSizeLimitChoice.DeleteAndStartFresh:
                        resolved = DeleteLogAndStartFresh(logSizeBytes);
                        break;
                    default:
                        logSizeReminderThresholdBytes = logSizeBytes + (LogSizeLimitBytes / 4);
                        AppLogger.LogInfo($"User kept the log as it is. NetScan will ask again at {logSizeReminderThresholdBytes} bytes or at the next start.");
                        resolved = true;
                        break;
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to check the log file size.", ex);
        }
        finally
        {
            logSizePromptOpen = false;
        }
    }

    /// <summary>
    /// Lets the user pick where to save a copy of the full log, then empties the log.
    /// Returns false when the user backs out of the save dialog or the copy fails, so the
    /// question is shown again; the log is only emptied after the copy succeeds.
    /// </summary>
    private bool SaveLogCopyAndStartFresh(long logSizeBytes)
    {
        string copyPath;
        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Title = "Save a Copy of the NetScan Log";
            dialog.Filter = "Log files (*.log)|*.log|Text files (*.txt)|*.txt|All files (*.*)|*.*";
            dialog.InitialDirectory = AppLogger.BaseFolder;
            dialog.FileName = $"NetScan_{DateTime.Now:yyyyMMdd_HHmmss}.log";
            dialog.OverwritePrompt = true;

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                AppLogger.LogInfo("User cancelled choosing where to save the log copy. Asking again.");
                return false;
            }

            copyPath = dialog.FileName;
        }

        if (string.Equals(Path.GetFullPath(copyPath), Path.GetFullPath(AppLogger.LogFilePath), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Please choose a different file name. The copy cannot replace the log file itself.", "Save a Copy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        try
        {
            AppLogger.LogInfo($"Saving a copy of the log to {copyPath}.");
            AppLogger.SaveCopyOfLog(copyPath);
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Failed to save a copy of the log to {copyPath}.", ex);
            MessageBox.Show("NetScan could not save the copy, so the log was left as it is. Please try another location.", "Save a Copy", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }

        if (!StartLogFresh($"Previous log ({logSizeBytes} bytes) was saved to {copyPath} by the user."))
        {
            return true;
        }

        AppendProgressMessage($"Log saved to {copyPath} and started fresh.");
        MessageBox.Show($"A copy of the log was saved to:\n{copyPath}\n\nThe log has been started fresh.", "Save a Copy", MessageBoxButtons.OK, MessageBoxIcon.Information);
        return true;
    }

    /// <summary>
    /// Confirms once more, then empties the log without keeping a copy.
    /// Returns false when the user says no, so the original question is shown again.
    /// </summary>
    private bool DeleteLogAndStartFresh(long logSizeBytes)
    {
        DialogResult confirm = MessageBox.Show(
            "Everything in the NetScan log will be permanently deleted. This cannot be undone.\n\nDelete the log and start fresh?",
            "Delete Log",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirm != DialogResult.Yes)
        {
            AppLogger.LogInfo("User declined to confirm deleting the log. Asking again.");
            return false;
        }

        if (StartLogFresh($"Previous log ({logSizeBytes} bytes) was deleted by the user."))
        {
            AppendProgressMessage("Log deleted and started fresh.");
        }

        return true;
    }

    /// <summary>
    /// Empties the log and writes a first line saying why, so the new log explains its own start.
    /// Returns false and tells the user when the log could not be emptied (for example, another
    /// program has it locked).
    /// </summary>
    private bool StartLogFresh(string reason)
    {
        try
        {
            AppLogger.ClearLog();
            logSizeReminderThresholdBytes = LogSizeLimitBytes;
            AppLogger.LogInfo($"Log started fresh. {reason}");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to start the log fresh.", ex);
            MessageBox.Show("NetScan could not empty the log file. It may be open in another program. Close it and NetScan will ask again later.", "Log Size Limit", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    #endregion

    #region Button Events (continued)

    /// <summary>
    /// Toggles whether the results grid shows only online/reachable devices or the full scanned range.
    /// All scan records stay in memory so the operator can switch views without rescanning.
    /// </summary>
    private void chkOnlineOnly_CheckedChanged(object sender, EventArgs e)
    {
        AppLogger.LogInfo($"Online Only toggle changed. Checked={chkOnlineOnly.Checked}");

        try
        {
            UpdateOnlineOnlyToggleText();
            RefreshResultsGrid();
            UpdateRecordCounts();
            AppendProgressMessage(chkOnlineOnly.Checked
                ? "Online Only filter enabled. Showing reachable devices only."
                : "Online Only filter disabled. Showing all scanned addresses.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to apply Online Only filter.", ex);
            MessageBox.Show("NetScan could not update the Online Only filter. Details were written to the log.", "Filter Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Enables or disables the individual Deep Probe sub-options when the master toggle changes.
    /// When Deep Probe is off, the scanner falls back to ARP/ICMP/TCP plus a basic reverse DNS only.
    /// </summary>
    private void chkDeepProbe_CheckedChanged(object sender, EventArgs e)
    {
        AppLogger.LogInfo($"Deep Probe toggle changed. Checked={chkDeepProbe.Checked}");

        try
        {
            UpdateDeepProbeSubOptionState();
            AppendProgressMessage(chkDeepProbe.Checked
                ? "Deep Probe enabled. Enhanced unauthenticated device identification will run for online devices."
                : "Deep Probe disabled. Only ARP, ICMP, TCP, and basic reverse DNS will run.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to apply Deep Probe toggle.", ex);
        }
    }

    /// <summary>
    /// Switches between CIDR subnet mode and explicit IP-range mode, enabling only the relevant inputs.
    /// </summary>
    private void chkUseRange_CheckedChanged(object sender, EventArgs e)
    {
        AppLogger.LogInfo($"Use IP Range toggle changed. Checked={chkUseRange.Checked}");

        try
        {
            UpdateRangeModeState();
            AppendProgressMessage(chkUseRange.Checked
                ? "IP range mode enabled. Enter a start and end IPv4 address (for example 172.16.1.0 to 172.16.11.255)."
                : "CIDR subnet mode enabled. Enter a subnet address and choose a CIDR mask.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to apply IP range toggle.", ex);
        }
    }

    #endregion

    #region Scan Helpers

    /// <summary>
    /// Validates the current target (CIDR or IP range mode) and builds a scan request, or returns
    /// null after showing a validation message. Keeps cmdStartScan_Click readable.
    /// </summary>
    private ScanRequest? BuildValidatedScanRequest(string outputFolder)
    {
        if (chkUseRange.Checked)
        {
            RangeValidationResult rangeResult = SubnetValidationHelper.ValidateRange(txtRangeStart.Text, txtRangeEnd.Text);
            if (!rangeResult.IsValid)
            {
                ShowValidationMessage(rangeResult.Message);
                return null;
            }

            return BuildRangeScanRequest(rangeResult, outputFolder);
        }

        SubnetValidationResult subnetResult = SubnetValidationHelper.Validate(txtSubnet.Text, cboSubnetMask.Text);
        if (!subnetResult.IsValid)
        {
            ShowValidationMessage(subnetResult.Message);
            return null;
        }

        return BuildScanRequest(subnetResult, outputFolder);
    }

    /// <summary>
    /// Builds a CIDR-mode scan request including the Deep Probe options selected in the UI.
    /// </summary>
    private ScanRequest? BuildScanRequest(SubnetValidationResult subnetResult, string outputFolder)
    {
        var request = new ScanRequest
        {
            SubnetAddress = subnetResult.SubnetAddress,
            Cidr = subnetResult.Cidr,
            UseIpRange = false,
            OutputFolder = outputFolder,
            RequestedAt = DateTime.Now,
            IncludeIcmp = true,
            PortsToScan = PortListHelper.GetPortsToScan()
        };

        ApplyDeepProbeOptions(request);
        return ApplyEngineOptions(request) ? request : null;
    }

    /// <summary>
    /// Builds an explicit IP-range scan request (e.g. 172.16.1.0-172.16.11.255) including Deep Probe
    /// options. SubnetAddress is also set to the start IP so log/UI messages have a sensible anchor.
    /// </summary>
    private ScanRequest? BuildRangeScanRequest(RangeValidationResult rangeResult, string outputFolder)
    {
        var request = new ScanRequest
        {
            UseIpRange = true,
            RangeStartIp = rangeResult.StartAddress,
            RangeEndIp = rangeResult.EndAddress,
            SubnetAddress = rangeResult.StartAddress,
            OutputFolder = outputFolder,
            RequestedAt = DateTime.Now,
            IncludeIcmp = true,
            PortsToScan = PortListHelper.GetPortsToScan()
        };

        ApplyDeepProbeOptions(request);
        return ApplyEngineOptions(request) ? request : null;
    }

    /// <summary>
    /// Copies pacing, shard, exclusion, and SYN settings from the UI onto the scan request.
    /// Returns false after showing a validation message when a text field is too long for the native buffer.
    /// </summary>
    private bool ApplyEngineOptions(ScanRequest request)
    {
        string additional = txtAdditionalTargets.Text.Trim();
        string exclusions = txtExclusions.Text.Trim();
        if (additional.Length > 511 || exclusions.Length > 511)
        {
            ShowValidationMessage("Also include and Exclude must each be 511 characters or fewer. Separate CIDRs, IPs, or ranges with commas.");
            return false;
        }

        request.MaxGlobalProbesPerSecond = (int)nudGlobalRate.Value;
        request.MaxPer24ProbesPerSecond = (int)nudPer24Rate.Value;
        request.MaxInFlightHosts = (int)nudInFlight.Value;
        request.ConnectRetries = (int)nudRetries.Value;
        request.RandomizeOrder = chkRandomizeOrder.Checked;
        request.RandomSeed = (int)nudSeed.Value;
        request.ShardCount = (int)nudShardCount.Value;
        request.ShardIndex = (int)nudShardIndex.Value;
        request.UseSynScan = chkSynScan.Checked;
        request.AdditionalTargets = additional;
        request.Exclusions = exclusions;
        SaveEngineSettings();
        return true;
    }

    /// <summary>
    /// Loads the last engine settings from the INI file. Missing keys keep the designer defaults.
    /// </summary>
    private void LoadEngineSettings()
    {
        try
        {
            nudGlobalRate.Value = IniFile.ReadInt("GlobalProbesPerSecond", (int)nudGlobalRate.Value, (int)nudGlobalRate.Minimum, (int)nudGlobalRate.Maximum);
            nudPer24Rate.Value = IniFile.ReadInt("Per24ProbesPerSecond", (int)nudPer24Rate.Value, (int)nudPer24Rate.Minimum, (int)nudPer24Rate.Maximum);
            nudInFlight.Value = IniFile.ReadInt("MaxInFlightHosts", (int)nudInFlight.Value, (int)nudInFlight.Minimum, (int)nudInFlight.Maximum);
            nudRetries.Value = IniFile.ReadInt("ConnectRetries", (int)nudRetries.Value, (int)nudRetries.Minimum, (int)nudRetries.Maximum);
            nudShardCount.Value = IniFile.ReadInt("ShardCount", (int)nudShardCount.Value, (int)nudShardCount.Minimum, (int)nudShardCount.Maximum);
            nudShardIndex.Maximum = nudShardCount.Value - 1;
            nudShardIndex.Value = IniFile.ReadInt("ShardIndex", 0, 0, (int)nudShardIndex.Maximum);
            nudSeed.Value = IniFile.ReadInt("RandomSeed", 0, 0, (int)nudSeed.Maximum);
            chkRandomizeOrder.Checked = IniFile.ReadInt("RandomizeOrder", 1, 0, 1) == 1;
            chkSynScan.Checked = IniFile.ReadInt("UseSynScan", 0, 0, 1) == 1;
            txtAdditionalTargets.Text = IniFile.ReadString("AdditionalTargets", string.Empty);
            txtExclusions.Text = IniFile.ReadString("Exclusions", string.Empty);
            AppLogger.LogInfo("Loaded scan engine settings from INI.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to load scan engine settings.", ex);
        }
    }

    /// <summary>
    /// Persists engine settings so the next launch starts with the same pacing and shard selection.
    /// </summary>
    private void SaveEngineSettings()
    {
        try
        {
            IniFile.WriteInt("GlobalProbesPerSecond", (int)nudGlobalRate.Value);
            IniFile.WriteInt("Per24ProbesPerSecond", (int)nudPer24Rate.Value);
            IniFile.WriteInt("MaxInFlightHosts", (int)nudInFlight.Value);
            IniFile.WriteInt("ConnectRetries", (int)nudRetries.Value);
            IniFile.WriteInt("ShardCount", (int)nudShardCount.Value);
            IniFile.WriteInt("ShardIndex", (int)nudShardIndex.Value);
            IniFile.WriteInt("RandomSeed", (int)nudSeed.Value);
            IniFile.WriteInt("RandomizeOrder", chkRandomizeOrder.Checked ? 1 : 0);
            IniFile.WriteInt("UseSynScan", chkSynScan.Checked ? 1 : 0);
            IniFile.WriteString("AdditionalTargets", txtAdditionalTargets.Text.Trim());
            IniFile.WriteString("Exclusions", txtExclusions.Text.Trim());
            AppLogger.LogInfo("Saved scan engine settings to INI.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to save scan engine settings.", ex);
        }
    }

    /// <summary>
    /// Keeps the shard index inside the selected shard count.
    /// </summary>
    private void nudShardCount_ValueChanged(object sender, EventArgs e)
    {
        try
        {
            decimal maximum = nudShardCount.Value - 1;
            if (maximum < 0)
            {
                maximum = 0;
            }

            nudShardIndex.Maximum = maximum;
            if (nudShardIndex.Value > nudShardIndex.Maximum)
            {
                nudShardIndex.Value = nudShardIndex.Maximum;
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to update shard index range.", ex);
        }
    }

    /// <summary>
    /// Applies the Deep Probe master toggle and sub-options from the UI onto a scan request.
    /// Sub-options only apply when Deep Probe is enabled; each is gated on the master toggle.
    /// </summary>
    private void ApplyDeepProbeOptions(ScanRequest request)
    {
        bool deepProbe = chkDeepProbe.Checked;

        request.UseDeepProbe = deepProbe;
        request.UseReverseDns = deepProbe && chkUseReverseDns.Checked;
        request.UseNetBios = deepProbe && chkUseNetBios.Checked;
        request.UseMdns = deepProbe && chkUseMdns.Checked;
        request.UseLlmnR = deepProbe && chkUseLlmnR.Checked;
        request.UseSnmp = deepProbe && chkUseSnmp.Checked;
        request.UseSsdp = deepProbe && chkUseSsdp.Checked;
        request.UseWsDiscovery = deepProbe && chkUseWsDiscovery.Checked;
        request.UseHttpInspection = deepProbe && chkUseHttpInspection.Checked;
        request.UseTlsCertificateInspection = deepProbe && chkUseTlsCertificateInspection.Checked;
    }

    /// <summary>
    /// Returns a human-readable description of the scan target for status and log messages.
    /// </summary>
    private static string DescribeTarget(ScanRequest request)
    {
        return request.UseIpRange
            ? $"{request.RangeStartIp}-{request.RangeEndIp}"
            : $"{request.SubnetAddress}/{request.Cidr}";
    }

    /// <summary>
    /// Enables the subnet/CIDR inputs or the start/end range inputs depending on the selected mode.
    /// </summary>
    private void UpdateRangeModeState()
    {
        bool useRange = chkUseRange.Checked;

        txtSubnet.Enabled = !useRange;
        cboSubnetMask.Enabled = !useRange;
        lblSubnet.Enabled = !useRange;
        lblSubnetMask.Enabled = !useRange;

        txtRangeStart.Enabled = useRange;
        txtRangeEnd.Enabled = useRange;
        lblRangeTo.Enabled = useRange;
    }

    /// <summary>
    /// Keeps the Deep Probe sub-option checkboxes enabled only while the master toggle is checked.
    /// </summary>
    private void UpdateDeepProbeSubOptionState()
    {
        bool enabled = chkDeepProbe.Checked;
        chkUseReverseDns.Enabled = enabled;
        chkUseNetBios.Enabled = enabled;
        chkUseMdns.Enabled = enabled;
        chkUseLlmnR.Enabled = enabled;
        chkUseSnmp.Enabled = enabled;
        chkUseSsdp.Enabled = enabled;
        chkUseWsDiscovery.Enabled = enabled;
        chkUseHttpInspection.Enabled = enabled;
        chkUseTlsCertificateInspection.Enabled = enabled;
    }

    /// <summary>
    /// Confirms clearing old rows before a new scan so stale data is not mixed with fresh results.
    /// </summary>
    private bool ConfirmClearExistingResultsIfNeeded()
    {
        if (currentScanResults.Count == 0)
        {
            ClearResults();
            return true;
        }

        DialogResult result = MessageBox.Show("Existing scan results will be cleared before starting a new scan. Continue?", "Start New Scan", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes)
        {
            return false;
        }

        ClearResults();
        return true;
    }

    /// <summary>
    /// Opens the JSONL stream for this run. A failure is logged and the scan still continues.
    /// </summary>
    private void OpenJsonlWriter(string outputFolder)
    {
        CloseJsonlWriter();

        try
        {
            jsonlWriter = ScanJsonlWriter.Start(outputFolder);
        }
        catch (Exception ex)
        {
            jsonlWriter = null;
            AppLogger.LogError("Failed to open the JSONL result stream.", ex);
            AppendProgressMessage("JSONL streaming could not be started. The CSV report will still be written at the end.");
        }
    }

    /// <summary>
    /// Closes the JSONL stream after the scan finishes, fails, or is cancelled.
    /// </summary>
    private void CloseJsonlWriter()
    {
        try
        {
            jsonlWriter?.Dispose();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to close the JSONL result stream.", ex);
        }
        finally
        {
            jsonlWriter = null;
        }
    }

    /// <summary>
    /// Puts the UI into a running state before asynchronous scan work starts.
    /// </summary>
    private void PrepareUiForScanStart(ScanRequest request)
    {
        scanIsRunning = true;
        currentScanRunContext = BuildScanRunContext(request);
        postProcessingTasks.Clear();
        ResetEnrichmentToken();
        cmdStartScan.Enabled = false;
        cmdCancelScan.Enabled = true;
        prgScanProgress.Value = 0;
        string target = DescribeTarget(request);
        lblStatus.Text = $"Scanning {target}...";
        IniFile.WriteOutputFolder(request.OutputFolder);
        OpenJsonlWriter(request.OutputFolder);
        string shard = request.ShardCount <= 1 ? "all addresses" : $"shard {request.ShardIndex + 1}/{request.ShardCount}";
        AppendProgressMessage($"Scan started for {target} ({shard}). Order {(request.RandomizeOrder ? "randomized" : "sequential")}, {request.MaxGlobalProbesPerSecond} probes/s global, {request.MaxPer24ProbesPerSecond} probes/s per /24.");
        if (jsonlWriter != null)
        {
            AppendProgressMessage($"Streaming results to {jsonlWriter.Path}");
        }
        AppLogger.LogInfo($"Scan started. ScanId={currentScanRunContext.ScanId}, Target={target}, Output={request.OutputFolder}");
    }

    /// <summary>
    /// Builds scan-run metadata once so every emitted device receives the same tracking values.
    /// Host/IP lookup failures fall back to blank fields because scan execution should not depend on
    /// local identity metadata being available.
    /// </summary>
    private ScanRunContext BuildScanRunContext(ScanRequest request)
    {
        string hostName = string.Empty;
        string scannerIpAddress = string.Empty;

        try
        {
            hostName = Dns.GetHostName();
            scannerIpAddress = Dns.GetHostAddresses(hostName)
                .FirstOrDefault(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                ?.ToString() ?? string.Empty;
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to determine scanner host identity.", ex);
        }

        return new ScanRunContext
        {
            ScanStartedAt = request.RequestedAt == default ? DateTime.Now : request.RequestedAt,
            ScannerHostName = hostName,
            ScannerIPAddress = scannerIpAddress,
            SubnetCIDR = DescribeTarget(request),
            ProbeProfile = request.UseDeepProbe ? "DeepProbe" : "Standard"
        };
    }

    /// <summary>
    /// Restores button state after completion, cancellation, or failure.
    /// </summary>
    private void ResetUiAfterScan()
    {
        scanIsRunning = false;
        cmdStartScan.Enabled = true;
        cmdCancelScan.Enabled = false;
        scanCancellationTokenSource = null;

        // A scan writes a lot of log lines, and checks are held back while it runs. Queue a check
        // for after the scan's own completion code has finished on the UI thread.
        if (IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(new MethodInvoker(CheckLogSizeLimit));
        }
    }

    /// <summary>
    /// Handles scanner progress on the UI thread via Progress&lt;ScanProgressUpdate&gt;.
    /// </summary>
    private void HandleScanProgressUpdate(ScanProgressUpdate update)
    {
        try
        {
            prgScanProgress.Value = Math.Max(prgScanProgress.Minimum, Math.Min(prgScanProgress.Maximum, update.PercentComplete));

            if (!string.IsNullOrWhiteSpace(update.Message))
            {
                lblStatus.Text = update.Message;
                if (update.Message.StartsWith("Progress ", StringComparison.Ordinal))
                {
                    if ((DateTime.UtcNow - lastThroughputLogUtc).TotalSeconds >= 2)
                    {
                        lastThroughputLogUtc = DateTime.UtcNow;
                        AppendProgressMessage(update.Message);
                    }
                }
                else if (!update.Message.StartsWith("Discovered asset:", StringComparison.Ordinal))
                {
                    AppendProgressMessage(update.Message);
                }
            }

            if (update.DeviceResult != null)
            {
                StampScanRunFields(update.DeviceResult);
                currentScanResults.Add(update.DeviceResult);
                jsonlWriter?.Write(update.DeviceResult);

                if (ShouldShowDeviceResult(update.DeviceResult))
                {
                    AddDeviceResultToGrid(update.DeviceResult);
                }

                UpdateRecordCounts();

                QueuePostProcessing(update.DeviceResult);

                // Managed enrichment runs in the background so DNS fallbacks never freeze the UI.
                _ = EnrichDeviceResultAsync(update.DeviceResult);
            }

            if (update.HasError && !string.IsNullOrWhiteSpace(update.ErrorMessage))
            {
                AppendProgressMessage(update.ErrorMessage);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to process scan progress update.", ex);
        }
    }

    /// <summary>
    /// Adds one discovered device to the DataGridView using the finalized phase-two scanner columns.
    /// </summary>
    private void AddDeviceResultToGrid(DeviceScanResult result)
    {
        int rowIndex = dgvScanResults.Rows.Add(BuildGridRow(result));

        // Tag the row with its source result so background enrichment can refresh exactly this row.
        dgvScanResults.Rows[rowIndex].Tag = result;
    }

    /// <summary>
    /// Copies immutable scan-run metadata to one device result before it enters the grid/export list.
    /// </summary>
    private void StampScanRunFields(DeviceScanResult result)
    {
        if (currentScanRunContext == null)
        {
            return;
        }

        result.ScanId = currentScanRunContext.ScanId;
        result.ScanStartedAt = currentScanRunContext.ScanStartedAt;
        result.ScannerHostName = currentScanRunContext.ScannerHostName;
        result.ScannerIPAddress = currentScanRunContext.ScannerIPAddress;
        result.SubnetCIDR = currentScanRunContext.SubnetCIDR;
        result.ProbeProfile = currentScanRunContext.ProbeProfile;
    }

    /// <summary>
    /// Runs derived-field calculation and asset-history persistence off the UI thread, then refreshes
    /// the row so the operator sees the enriched values without waiting for the whole scan to finish.
    /// </summary>
    private void QueuePostProcessing(DeviceScanResult result)
    {
        Task task = EnrichDerivedFieldsAndHistoryAsync(result);
        postProcessingTasks.Add(task);
    }

    /// <summary>
    /// Builds the ordered cell value array for one device row. Column order must match the
    /// DataGridView columns defined in MainForm.Designer.cs and the CSV report layout.
    /// </summary>
    private object[] BuildGridRow(DeviceScanResult result)
    {
        return new object[]
        {
            FormatIpCell(result),
            result.OnlineStatus,
            result.IcmpStatus,
            result.ArpStatus,
            result.MacAddress,
            result.Manufacturer,
            result.ManufacturerSource,
            result.ResolvedName,
            result.NameSource,
            result.HostName,
            result.NetBiosName,
            result.DeviceType,
            result.Vendor,
            result.Model,
            result.FirmwareOrOs,
            GetPortState(result, 22),
            GetPortState(result, 25),
            GetPortState(result, 53),
            GetPortState(result, 80),
            GetPortState(result, 135),
            GetPortState(result, 139),
            GetPortState(result, 443),
            GetPortState(result, 445),
            GetPortState(result, 554),
            GetPortState(result, 8080),
            GetPortState(result, 3389),
            result.LastResponseTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            result.DiscoveryNotes,
            result.Notes,
            result.ScanId,
            result.ScanStartedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            result.ScannerHostName,
            result.ScannerIPAddress,
            result.SubnetCIDR,
            result.ProbeProfile,
            result.IcmpRoundTripMs?.ToString() ?? string.Empty,
            result.Ttl?.ToString() ?? string.Empty,
            result.OpenPortCount,
            result.ClosedPortCount,
            result.FilteredPortCount,
            result.OpenPortsSummary,
            result.ServiceSummary,
            result.DetectionMethods,
            result.IdentityConfidence,
            result.ManufacturerConfidence,
            result.DeviceTypeConfidence,
            result.HttpTitle,
            result.HttpServerHeader,
            result.SshBanner,
            result.SnmpSysName,
            result.SnmpSysDescr,
            result.SnmpSysObjectId,
            result.RiskLevel,
            result.RiskScore,
            result.SecurityFindings,
            result.UsesInsecureHttp,
            result.HasRdpOpen,
            result.HasSmbOpen,
            result.HasTelnetOpen,
            result.HasFtpOpen,
            result.HasSnmpOpen,
            result.HasUnknownOpenPorts,
            result.FirstSeen?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            result.LastSeen?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty,
            result.SeenCount,
            result.IsNewDevice,
            result.WasOnlineLastScan,
            result.StatusChanged
        };
    }

    /// <summary>
    /// Refreshes the grid row bound to a device after background enrichment updates its fields.
    /// </summary>
    private void RefreshDeviceRow(DeviceScanResult result)
    {
        foreach (DataGridViewRow row in dgvScanResults.Rows)
        {
            if (ReferenceEquals(row.Tag, result))
            {
                object[] values = BuildGridRow(result);
                for (int index = 0; index < values.Length && index < row.Cells.Count; index++)
                {
                    row.Cells[index].Value = values[index];
                }

                if (expandedIpAddresses.Contains(result.IpAddress))
                {
                    ReplaceExpandedPortRows(row, result);
                }

                return;
            }
        }
    }

    /// <summary>
    /// Runs managed enrichment for one device off the UI thread, then refreshes its grid row.
    /// Failures are swallowed (logged inside the resolver) so enrichment never disrupts the scan.
    /// </summary>
    private async Task EnrichDeviceResultAsync(DeviceScanResult result)
    {
        try
        {
            CancellationToken token = enrichmentCancellationTokenSource.Token;
            await Task.Run(() => deviceNameResolver.EnrichAsync(result, token), token);
            await Task.Run(() => DeviceFieldEnricher.Enrich(result), token);

            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(new Action(() =>
                {
                    RefreshDeviceRow(result);
                    UpdateRecordCounts();
                }));
            }
        }
        catch (OperationCanceledException)
        {
            // Enrichment was cancelled because results were cleared or the form is closing.
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Background enrichment failed for {result.IpAddress}.", ex);
        }
    }

    /// <summary>
    /// Applies managed derived fields and persisted history for one result away from the UI thread.
    /// </summary>
    private async Task EnrichDerivedFieldsAndHistoryAsync(DeviceScanResult result)
    {
        try
        {
            CancellationToken token = enrichmentCancellationTokenSource.Token;
            await Task.Run(() =>
            {
                DeviceFieldEnricher.Enrich(result);
                assetHistoryStore.ApplyHistory(result);
            }, token);

            if (IsHandleCreated && !IsDisposed)
            {
                BeginInvoke(new Action(() =>
                {
                    RefreshDeviceRow(result);
                    UpdateRecordCounts();
                }));
            }
        }
        catch (OperationCanceledException)
        {
            // Post-processing was cancelled because results were cleared or the form is closing.
        }
        catch (Exception ex)
        {
            AppLogger.LogError($"Derived field/history processing failed for {result.IpAddress}.", ex);
        }
    }

    /// <summary>
    /// Waits for queued post-processing before final reports are written.
    /// This guarantees CSV/Excel data has the same derived/history fields visible in the grid.
    /// </summary>
    private async Task WaitForPostProcessingAsync()
    {
        Task[] tasks = postProcessingTasks.Where(task => task != null).ToArray();
        if (tasks.Length == 0)
        {
            return;
        }

        try
        {
            await Task.WhenAll(tasks);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("One or more scan post-processing tasks failed.", ex);
        }
    }

    /// <summary>
    /// Rebuilds the grid from the in-memory scan results whenever the Online Only filter changes.
    /// </summary>
    private void RefreshResultsGrid()
    {
        rebuildingResultsGrid = true;
        try
        {
            dgvScanResults.Rows.Clear();

            foreach (DeviceScanResult result in currentScanResults)
            {
                if (ShouldShowDeviceResult(result))
                {
                    AddDeviceResultToGrid(result);
                    if (expandedIpAddresses.Contains(result.IpAddress))
                    {
                        InsertExpandedPortRows(dgvScanResults.Rows[dgvScanResults.Rows.Count - 1], result);
                    }
                }
            }

            UpdateRecordCounts();
        }
        finally
        {
            rebuildingResultsGrid = false;
        }
    }

    /// <summary>
    /// Decides whether a device should be visible under the current Online Only filter.
    /// A host is considered online if it replied to ICMP/ARP/name discovery or any TCP port responded.
    /// </summary>
    private bool ShouldShowDeviceResult(DeviceScanResult result)
    {
        if (!chkOnlineOnly.Checked)
        {
            return true;
        }

        return IsOnlineDevice(result);
    }

    /// <summary>
    /// Treats a host as online when any discovery method produced a positive response.
    /// Closed TCP ports still prove the host responded, while TimedOut/Filtered do not.
    /// </summary>
    private static bool IsOnlineDevice(DeviceScanResult result)
    {
        // A firewall answering for an unused address is not a device, even though TCP "responded".
        if (FirewallReplyDetector.IsFirewallReply(result))
        {
            return false;
        }

        // The native engine computes the authoritative online state (ARP/ICMP/TCP/SNMP/SSDP/mDNS/
        // WS-Discovery). Trust it first so an ICMP-blocked but ARP/TCP-active device still counts.
        if (string.Equals(result.OnlineStatus, "Online", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(result.IcmpStatus, "Online", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(result.ArpStatus, "Online", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(result.MacAddress) ||
            !string.IsNullOrWhiteSpace(result.ResolvedName) ||
            !string.IsNullOrWhiteSpace(result.HostName) ||
            !string.IsNullOrWhiteSpace(result.NetBiosName))
        {
            return true;
        }

        return result.PortStates.Values.Any(state =>
            string.Equals(state, "Open", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(state, "Closed", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Updates scan record counts so the operator can see online, total, and currently visible rows.
    /// </summary>
    private void UpdateRecordCounts()
    {
        int totalCount = currentScanResults.Count;
        int onlineCount = currentScanResults.Count(IsOnlineDevice);
        int visibleCount = dgvScanResults.Rows.Count;

        lblCounts.Text = $"Online: {onlineCount} | Total: {totalCount} | Visible: {visibleCount}";
    }

    /// <summary>
    /// Updates the button-style checkbox text so the current filter state is visible at a glance.
    /// </summary>
    private void UpdateOnlineOnlyToggleText()
    {
        chkOnlineOnly.Text = chkOnlineOnly.Checked ? "Online Only: On" : "Online Only: Off";
    }

    /// <summary>
    /// Returns a display-safe state for a port that may not have been checked.
    /// </summary>
    private static string GetPortState(DeviceScanResult result, int port)
    {
        return result.PortStates.TryGetValue(port, out string? state) ? state : "Not Checked";
    }

    #endregion

    #region UI Helpers

    /// <summary>
    /// Sets the default subnet fields from the active local IPv4 adapter.
    /// This method exists so NetScan always starts on the operator's current local subnet instead of a static sample network.
    /// </summary>
    private void ApplyLocalNetworkDefaults()
    {
        try
        {
            LocalNetworkInfoResult localNetworkResult = LocalNetworkHelper.GetPrimaryLocalNetwork();
            if (!localNetworkResult.IsValid || localNetworkResult.LocalNetwork == null)
            {
                cboSubnetMask.SelectedIndex = 0;
                AppendProgressMessage($"{localNetworkResult.Message} Using fallback subnet default.");
                return;
            }

            LocalNetworkInfo localNetwork = localNetworkResult.LocalNetwork;
            txtSubnet.Text = localNetwork.SubnetAddress;
            SelectCidrComboValue(localNetwork.Cidr, localNetwork.SubnetMask);
            AppendProgressMessage($"Detected local network from {localNetwork.AdapterName}: local IP {localNetwork.LocalIpAddress}, subnet {localNetwork.SubnetAddress}/{localNetwork.Cidr}.");
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to apply local network defaults.", ex);
            cboSubnetMask.SelectedIndex = 0;
            AppendProgressMessage("Unable to apply local network defaults. Using fallback subnet default.");
        }
    }

    /// <summary>
    /// Selects the matching CIDR option, adding the detected local CIDR when it is not in the phase-one default list.
    /// </summary>
    private void SelectCidrComboValue(int cidr, string subnetMask)
    {
        string cidrOption = $"/{cidr} - {subnetMask}";

        for (int index = 0; index < cboSubnetMask.Items.Count; index++)
        {
            if (string.Equals(cboSubnetMask.Items[index]?.ToString(), cidrOption, StringComparison.OrdinalIgnoreCase))
            {
                cboSubnetMask.SelectedIndex = index;
                return;
            }
        }

        cboSubnetMask.Items.Add(cidrOption);
        cboSubnetMask.SelectedItem = cidrOption;
    }

    /// <summary>
    /// Checks elevation and warns the user without blocking the application.
    /// </summary>
    private void CheckAdministratorStatus()
    {
        if (AdminPrivilegeHelper.IsRunningAsAdministrator())
        {
            lblStatus.Text = "Ready. Running as Administrator.";
            AppendProgressMessage("Administrator privileges detected.");
            return;
        }

        string message = "Warning: NetScan is not running as Administrator. Some future scanner operations may require elevation.";
        lblStatus.Text = message;
        AppendProgressMessage(message);
        AppLogger.LogWarning(message);
    }

    /// <summary>
    /// Appends a timestamped progress line and trims old entries to keep the UI responsive.
    /// </summary>
    private void AppendProgressMessage(string message)
    {
        string displayMessage = $"{DateTime.Now:HH:mm:ss} - {message}";
        lstDisplayProgress.Items.Add(displayMessage);
        lstDisplayProgress.TopIndex = lstDisplayProgress.Items.Count - 1;

        while (lstDisplayProgress.Items.Count > 1000)
        {
            lstDisplayProgress.Items.RemoveAt(0);
        }
    }

    /// <summary>
    /// Clears the current scan results and progress messages, cancelling any pending enrichment.
    /// </summary>
    private void ClearResults()
    {
        ResetEnrichmentToken();
        currentScanResults.Clear();
        expandedIpAddresses.Clear();
        postProcessingTasks.Clear();
        dgvScanResults.Rows.Clear();
        lstDisplayProgress.Items.Clear();
        prgScanProgress.Value = 0;
        UpdateRecordCounts();
    }

    /// <summary>
    /// Cancels in-flight background enrichment and starts a fresh cancellation scope. Called when a
    /// new scan begins or results are cleared so stale enrichment never updates new rows.
    /// </summary>
    private void ResetEnrichmentToken()
    {
        try
        {
            enrichmentCancellationTokenSource.Cancel();
            enrichmentCancellationTokenSource.Dispose();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed; safe to ignore before recreating.
        }

        enrichmentCancellationTokenSource = new CancellationTokenSource();
    }

    /// <summary>
    /// Shows a user-friendly validation message and records it in both progress and log output.
    /// </summary>
    private void ShowValidationMessage(string message)
    {
        lblStatus.Text = message;
        AppendProgressMessage(message);
        AppLogger.LogWarning(message);
        MessageBox.Show(message, "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    #endregion

    #region Help Guide

    /// <summary>
    /// Fills the Help tree from the user-guide catalog and shows the first section.
    /// The tree is the collapsible contents. The text box is the section the operator selected.
    /// </summary>
    private void LoadHelpGuide()
    {
        treeGuide.BeginUpdate();
        try
        {
            treeGuide.Nodes.Clear();
            var nodesById = new Dictionary<string, TreeNode>(StringComparer.Ordinal);
            foreach (UserGuideSection section in UserGuideCatalog.GetSections())
            {
                var node = new TreeNode(section.Title) { Tag = section };
                if (!string.IsNullOrEmpty(section.ParentId) && nodesById.TryGetValue(section.ParentId, out TreeNode? parent))
                {
                    parent.Nodes.Add(node);
                }
                else
                {
                    treeGuide.Nodes.Add(node);
                }

                nodesById[section.Id] = node;
            }

            if (treeGuide.Nodes.Count > 0)
            {
                treeGuide.Nodes[0].Expand();
                treeGuide.SelectedNode = treeGuide.Nodes[0];
            }
        }
        finally
        {
            treeGuide.EndUpdate();
        }

        AppLogger.LogInfo("Help guide loaded.");
    }

    /// <summary>
    /// Shows the selected guide section in the reading card and updates Previous and Next.
    /// </summary>
    private void treeGuide_AfterSelect(object sender, TreeViewEventArgs e)
    {
        try
        {
            if (e.Node?.Tag is not UserGuideSection section)
            {
                return;
            }

            lblGuideSectionKicker.Text = e.Node.Parent?.Text.ToUpperInvariant() ?? "NETSCAN USER GUIDE";
            lblGuideSectionTitle.Text = section.Title;
            rtbGuideBody.Rtf = GuideRtfFormatter.Build(section.Body);
            rtbGuideBody.SelectionStart = 0;
            rtbGuideBody.ScrollToCaret();

            List<TreeNode> order = GetGuideNodesInOrder();
            int index = order.IndexOf(e.Node);
            cmdGuidePrevious.Enabled = index > 0;
            cmdGuideNext.Enabled = index >= 0 && index < order.Count - 1;
            cmdGuidePrevious.Text = index > 0 ? $"‹  {order[index - 1].Text}" : "‹  Previous";
            cmdGuideNext.Text = index >= 0 && index < order.Count - 1 ? $"{order[index + 1].Text}  ›" : "Next  ›";
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to show the selected help section.", ex);
        }
    }

    /// <summary>
    /// Moves to the guide topic before the current one.
    /// </summary>
    private void cmdGuidePrevious_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Guide Previous button clicked.");
        MoveGuideSelection(-1);
    }

    /// <summary>
    /// Moves to the guide topic after the current one.
    /// </summary>
    private void cmdGuideNext_Click(object sender, EventArgs e)
    {
        AppLogger.LogInfo("Guide Next button clicked.");
        MoveGuideSelection(1);
    }

    /// <summary>
    /// Selects the neighboring topic in reading order and opens its section in the contents.
    /// </summary>
    private void MoveGuideSelection(int step)
    {
        try
        {
            List<TreeNode> order = GetGuideNodesInOrder();
            int index = treeGuide.SelectedNode == null ? -1 : order.IndexOf(treeGuide.SelectedNode);
            int target = index + step;
            if (target < 0 || target >= order.Count)
            {
                return;
            }

            TreeNode node = order[target];
            node.Parent?.Expand();
            treeGuide.SelectedNode = node;
            node.EnsureVisible();
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to move to another guide topic.", ex);
        }
    }

    /// <summary>
    /// Returns every guide node, sections followed by their topics, in reading order.
    /// </summary>
    private List<TreeNode> GetGuideNodesInOrder()
    {
        var order = new List<TreeNode>();
        foreach (TreeNode section in treeGuide.Nodes)
        {
            order.Add(section);
            foreach (TreeNode topic in section.Nodes)
            {
                order.Add(topic);
            }
        }

        return order;
    }

    /// <summary>
    /// Writes the full user guide to a PDF the operator chooses.
    /// </summary>
    private void cmdSaveUserGuide_Click(object sender, EventArgs e)
    {
        try
        {
            AppLogger.LogInfo("Save user guide button clicked.");
            using var dialog = new SaveFileDialog
            {
                Title = "Save NetScan user guide",
                Filter = "PDF files (*.pdf)|*.pdf",
                FileName = "NetScan-User-Guide.pdf",
                InitialDirectory = Directory.Exists(txtOutputFolder.Text) ? txtOutputFolder.Text : @"C:\Temp\NetScan",
                OverwritePrompt = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            string path = UserGuidePdfWriter.Write(dialog.FileName);
            AppendProgressMessage($"User guide saved. {path}");
            MessageBox.Show($"The user guide was saved to:{Environment.NewLine}{path}", "User guide", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Save user guide failed.", ex);
            MessageBox.Show("The user guide could not be saved. Details were written to the log.", "User guide", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    #endregion

    #region Open Port Rows

    /// <summary>
    /// Opens or closes the port list when the IP address is clicked, and starts a browser or
    /// session when an expanded port row is clicked.
    /// </summary>
    private void dgvScanResults_CellClick(object sender, DataGridViewCellEventArgs e)
    {
        try
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || rebuildingResultsGrid)
            {
                return;
            }

            DataGridViewRow row = dgvScanResults.Rows[e.RowIndex];
            if (row.Tag is OpenPortAction action)
            {
                AppLogger.LogInfo($"Open port row clicked. {action.IpAddress}:{action.Port}");
                string message = DeviceSessionLauncher.Launch(action);
                lblStatus.Text = message;
                AppendProgressMessage(message);
                return;
            }

            if (row.Tag is not DeviceScanResult result)
            {
                return;
            }

            if (dgvScanResults.Columns[e.ColumnIndex].Name != "colIpAddress")
            {
                return;
            }

            AppLogger.LogInfo($"IP address clicked. {result.IpAddress}");
            ToggleExpandedPorts(row, result);
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to handle a results grid click.", ex);
            MessageBox.Show("That row could not be opened. Details were written to the log.", "NetScan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>
    /// Rebuilds parent and port rows after a column sort so expanded ports stay under their address.
    /// </summary>
    private void dgvScanResults_Sorted(object sender, EventArgs e)
    {
        if (rebuildingResultsGrid || expandedIpAddresses.Count == 0)
        {
            return;
        }

        try
        {
            var orderedDevices = new List<DeviceScanResult>();
            foreach (DataGridViewRow row in dgvScanResults.Rows)
            {
                if (row.Tag is DeviceScanResult result)
                {
                    orderedDevices.Add(result);
                }
            }

            rebuildingResultsGrid = true;
            dgvScanResults.Rows.Clear();
            foreach (DeviceScanResult result in orderedDevices)
            {
                AddDeviceResultToGrid(result);
                if (expandedIpAddresses.Contains(result.IpAddress))
                {
                    InsertExpandedPortRows(dgvScanResults.Rows[dgvScanResults.Rows.Count - 1], result);
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError("Failed to restore expanded port rows after sorting.", ex);
        }
        finally
        {
            rebuildingResultsGrid = false;
        }
    }

    /// <summary>
    /// Prefers a real host/FQDN so browser launches hit name-based virtual hosts.
    /// </summary>
    private static string FirstHostName(DeviceScanResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.HostName))
        {
            return result.HostName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(result.ResolvedName) &&
            result.ResolvedName.IndexOf(' ') < 0)
        {
            return result.ResolvedName.Trim();
        }

        return string.Empty;
    }

    /// <summary>
    /// Shows a disclosure mark on addresses that have at least one open port.
    /// </summary>
    private string FormatIpCell(DeviceScanResult result)
    {
        bool hasOpenPort = result.PortStates.Any(item => string.Equals(item.Value, "Open", StringComparison.OrdinalIgnoreCase));
        if (!hasOpenPort)
        {
            return result.IpAddress;
        }

        string mark = expandedIpAddresses.Contains(result.IpAddress) ? "v " : "> ";
        return mark + result.IpAddress;
    }

    /// <summary>
    /// Expands or collapses the open-port rows under one device.
    /// </summary>
    private void ToggleExpandedPorts(DataGridViewRow row, DeviceScanResult result)
    {
        List<OpenPortAction> actions = DeviceSessionLauncher.BuildOpenPortActions(
            result.IpAddress,
            result.PortStates,
            FirstHostName(result));
        if (actions.Count == 0)
        {
            lblStatus.Text = $"{result.IpAddress} has no open ports to expand.";
            AppendProgressMessage(lblStatus.Text);
            return;
        }

        if (expandedIpAddresses.Contains(result.IpAddress))
        {
            expandedIpAddresses.Remove(result.IpAddress);
            RemoveExpandedPortRows(row.Index);
        }
        else
        {
            expandedIpAddresses.Add(result.IpAddress);
            InsertExpandedPortRows(row, result);
        }

        row.Cells["colIpAddress"].Value = FormatIpCell(result);
    }

    /// <summary>
    /// Inserts one grid row per open port directly under the device row.
    /// </summary>
    private void InsertExpandedPortRows(DataGridViewRow deviceRow, DeviceScanResult result)
    {
        RemoveExpandedPortRows(deviceRow.Index);
        List<OpenPortAction> actions = DeviceSessionLauncher.BuildOpenPortActions(
            result.IpAddress,
            result.PortStates,
            FirstHostName(result));
        int insertAt = deviceRow.Index + 1;
        foreach (OpenPortAction action in actions)
        {
            var values = new object[dgvScanResults.Columns.Count];
            for (int index = 0; index < values.Length; index++)
            {
                values[index] = string.Empty;
            }

            values[0] = action.DisplayText;
            dgvScanResults.Rows.Insert(insertAt, values);
            DataGridViewRow portRow = dgvScanResults.Rows[insertAt];
            portRow.Tag = action;
            portRow.DefaultCellStyle.ForeColor = Color.FromArgb(30, 64, 175);
            portRow.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
            portRow.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 64, 175);
            insertAt++;
        }
    }

    /// <summary>
    /// Replaces an already expanded port list after background enrichment changes the open ports.
    /// </summary>
    private void ReplaceExpandedPortRows(DataGridViewRow deviceRow, DeviceScanResult result)
    {
        InsertExpandedPortRows(deviceRow, result);
        deviceRow.Cells["colIpAddress"].Value = FormatIpCell(result);
    }

    /// <summary>
    /// Removes port rows that belong to the device at the given index.
    /// </summary>
    private void RemoveExpandedPortRows(int deviceRowIndex)
    {
        int index = deviceRowIndex + 1;
        while (index < dgvScanResults.Rows.Count && dgvScanResults.Rows[index].Tag is OpenPortAction)
        {
            dgvScanResults.Rows.RemoveAt(index);
        }
    }

    #endregion
}
