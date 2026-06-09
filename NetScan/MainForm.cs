using System.Diagnostics;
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

    private static readonly int[] PortsToScan = { 22, 25, 53, 80, 135, 139, 443, 445, 554, 8080, 3389 };

    private readonly INetworkScanner scanner = new NativeNetworkScannerBridge();
    private readonly DeviceNameResolver deviceNameResolver = new();
    private readonly List<DeviceScanResult> currentScanResults = new();
    private CancellationTokenSource? scanCancellationTokenSource;
    private CancellationTokenSource enrichmentCancellationTokenSource = new();
    private bool scanIsRunning;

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
    /// Handles closing while a scan is running so the operator can avoid an accidental cancellation.
    /// </summary>
    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        try
        {
            if (!scanIsRunning)
            {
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
                string reportPath = ScanReportWriter.WriteCsvReport(request.OutputFolder, currentScanResults);
                lblStatus.Text = $"Scan completed. Report saved: {reportPath}";
                UpdateRecordCounts();
                AppendProgressMessage($"Report saved: {reportPath}");
                AppLogger.LogInfo($"Scan completed. ReportPath={reportPath}, Records={currentScanResults.Count}");
                MessageBox.Show($"Scan completed successfully.\n\nReport saved to:\n{reportPath}", "Scan Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
    private ScanRequest BuildScanRequest(SubnetValidationResult subnetResult, string outputFolder)
    {
        var request = new ScanRequest
        {
            SubnetAddress = subnetResult.SubnetAddress,
            Cidr = subnetResult.Cidr,
            UseIpRange = false,
            OutputFolder = outputFolder,
            RequestedAt = DateTime.Now,
            IncludeIcmp = true,
            PortsToScan = PortsToScan.ToList()
        };

        ApplyDeepProbeOptions(request);
        return request;
    }

    /// <summary>
    /// Builds an explicit IP-range scan request (e.g. 172.16.1.0-172.16.11.255) including Deep Probe
    /// options. SubnetAddress is also set to the start IP so log/UI messages have a sensible anchor.
    /// </summary>
    private ScanRequest BuildRangeScanRequest(RangeValidationResult rangeResult, string outputFolder)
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
            PortsToScan = PortsToScan.ToList()
        };

        ApplyDeepProbeOptions(request);
        return request;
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
    /// Puts the UI into a running state before asynchronous scan work starts.
    /// </summary>
    private void PrepareUiForScanStart(ScanRequest request)
    {
        scanIsRunning = true;
        ResetEnrichmentToken();
        cmdStartScan.Enabled = false;
        cmdCancelScan.Enabled = true;
        prgScanProgress.Value = 0;
        string target = DescribeTarget(request);
        lblStatus.Text = $"Scanning {target}...";
        IniFile.WriteOutputFolder(request.OutputFolder);
        AppendProgressMessage($"Scan started for {target}. ARP, ICMP, TCP, banner, and optional Deep Probe checks are enabled.");
        AppLogger.LogInfo($"Scan started. Target={target}, Output={request.OutputFolder}");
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
                AppendProgressMessage(update.Message);
            }

            if (update.DeviceResult != null)
            {
                currentScanResults.Add(update.DeviceResult);

                if (ShouldShowDeviceResult(update.DeviceResult))
                {
                    AddDeviceResultToGrid(update.DeviceResult);
                }

                UpdateRecordCounts();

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
    /// Builds the ordered cell value array for one device row. Column order must match the
    /// DataGridView columns defined in MainForm.Designer.cs and the CSV report layout.
    /// </summary>
    private object[] BuildGridRow(DeviceScanResult result)
    {
        return new object[]
        {
            result.IpAddress,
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
            result.Notes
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
    /// Rebuilds the grid from the in-memory scan results whenever the Online Only filter changes.
    /// </summary>
    private void RefreshResultsGrid()
    {
        dgvScanResults.Rows.Clear();

        foreach (DeviceScanResult result in currentScanResults)
        {
            if (ShouldShowDeviceResult(result))
            {
                AddDeviceResultToGrid(result);
            }
        }

        UpdateRecordCounts();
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
}
