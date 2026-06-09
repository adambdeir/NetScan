namespace NetScan;

partial class MainForm
{
    #region Designer Fields

    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    private TabControl tabMain;
    private TabPage tabScan;
    private TableLayoutPanel layoutMain;
    private TableLayoutPanel layoutInputs;
    private FlowLayoutPanel layoutButtons;
    private TableLayoutPanel layoutStatus;
    private SplitContainer splitResults;
    private Label lblSubnet;
    private Label lblSubnetMask;
    private Label lblOutputFolder;
    private TextBox txtSubnet;
    private ComboBox cboSubnetMask;
    private CheckBox chkUseRange;
    private TextBox txtRangeStart;
    private Label lblRangeTo;
    private TextBox txtRangeEnd;
    private TextBox txtOutputFolder;
    private Button cmdBrowseOutputFolder;
    private Button cmdStartScan;
    private Button cmdCancelScan;
    private Button cmdClearResults;
    private Button cmdOpenOutputFolder;
    private CheckBox chkOnlineOnly;
    private FlowLayoutPanel layoutDeepProbe;
    private CheckBox chkDeepProbe;
    private CheckBox chkUseReverseDns;
    private CheckBox chkUseNetBios;
    private CheckBox chkUseMdns;
    private CheckBox chkUseLlmnR;
    private CheckBox chkUseSnmp;
    private CheckBox chkUseSsdp;
    private CheckBox chkUseWsDiscovery;
    private CheckBox chkUseHttpInspection;
    private CheckBox chkUseTlsCertificateInspection;
    private ProgressBar prgScanProgress;
    private Label lblStatus;
    private Label lblCounts;
    private DataGridView dgvScanResults;
    private ListBox lstDisplayProgress;

    #endregion

    #region Dispose

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    #endregion

    #region Windows Form Designer Generated Code

    /// <summary>
    /// Required method for Designer support.
    /// All control creation, layout, properties, and event wiring live in this designer file by design.
    /// </summary>
    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.tabMain = new TabControl();
        this.tabScan = new TabPage();
        this.layoutMain = new TableLayoutPanel();
        this.layoutInputs = new TableLayoutPanel();
        this.lblSubnet = new Label();
        this.txtSubnet = new TextBox();
        this.lblSubnetMask = new Label();
        this.cboSubnetMask = new ComboBox();
        this.chkUseRange = new CheckBox();
        this.txtRangeStart = new TextBox();
        this.lblRangeTo = new Label();
        this.txtRangeEnd = new TextBox();
        this.lblOutputFolder = new Label();
        this.txtOutputFolder = new TextBox();
        this.cmdBrowseOutputFolder = new Button();
        this.layoutButtons = new FlowLayoutPanel();
        this.cmdStartScan = new Button();
        this.cmdCancelScan = new Button();
        this.cmdClearResults = new Button();
        this.cmdOpenOutputFolder = new Button();
        this.chkOnlineOnly = new CheckBox();
        this.layoutDeepProbe = new FlowLayoutPanel();
        this.chkDeepProbe = new CheckBox();
        this.chkUseReverseDns = new CheckBox();
        this.chkUseNetBios = new CheckBox();
        this.chkUseMdns = new CheckBox();
        this.chkUseLlmnR = new CheckBox();
        this.chkUseSnmp = new CheckBox();
        this.chkUseSsdp = new CheckBox();
        this.chkUseWsDiscovery = new CheckBox();
        this.chkUseHttpInspection = new CheckBox();
        this.chkUseTlsCertificateInspection = new CheckBox();
        this.layoutStatus = new TableLayoutPanel();
        this.prgScanProgress = new ProgressBar();
        this.lblStatus = new Label();
        this.lblCounts = new Label();
        this.splitResults = new SplitContainer();
        this.dgvScanResults = new DataGridView();
        this.lstDisplayProgress = new ListBox();
        this.tabMain.SuspendLayout();
        this.tabScan.SuspendLayout();
        this.layoutMain.SuspendLayout();
        this.layoutInputs.SuspendLayout();
        this.layoutButtons.SuspendLayout();
        this.layoutDeepProbe.SuspendLayout();
        this.layoutStatus.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)this.splitResults).BeginInit();
        this.splitResults.Panel1.SuspendLayout();
        this.splitResults.Panel2.SuspendLayout();
        this.splitResults.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)this.dgvScanResults).BeginInit();
        this.SuspendLayout();
        // 
        // tabMain
        // 
        this.tabMain.Controls.Add(this.tabScan);
        this.tabMain.Dock = DockStyle.Fill;
        this.tabMain.Name = "tabMain";
        this.tabMain.SelectedIndex = 0;
        this.tabMain.TabIndex = 0;
        // 
        // tabScan
        // 
        this.tabScan.AutoScroll = true;
        this.tabScan.Controls.Add(this.layoutMain);
        this.tabScan.Name = "tabScan";
        this.tabScan.Padding = new Padding(8);
        this.tabScan.Text = "Network Scan";
        this.tabScan.UseVisualStyleBackColor = true;
        // 
        // layoutMain
        // 
        this.layoutMain.ColumnCount = 1;
        this.layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutMain.Controls.Add(this.layoutInputs, 0, 0);
        this.layoutMain.Controls.Add(this.layoutButtons, 0, 1);
        this.layoutMain.Controls.Add(this.layoutDeepProbe, 0, 2);
        this.layoutMain.Controls.Add(this.layoutStatus, 0, 3);
        this.layoutMain.Controls.Add(this.splitResults, 0, 4);
        this.layoutMain.Dock = DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.RowCount = 5;
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutMain.TabIndex = 0;
        // 
        // layoutInputs
        // 
        this.layoutInputs.AutoSize = true;
        this.layoutInputs.ColumnCount = 4;
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        this.layoutInputs.Controls.Add(this.lblSubnet, 0, 0);
        this.layoutInputs.Controls.Add(this.txtSubnet, 1, 0);
        this.layoutInputs.Controls.Add(this.lblSubnetMask, 2, 0);
        this.layoutInputs.Controls.Add(this.cboSubnetMask, 3, 0);
        this.layoutInputs.Controls.Add(this.chkUseRange, 0, 1);
        this.layoutInputs.Controls.Add(this.txtRangeStart, 1, 1);
        this.layoutInputs.Controls.Add(this.lblRangeTo, 2, 1);
        this.layoutInputs.Controls.Add(this.txtRangeEnd, 3, 1);
        this.layoutInputs.Controls.Add(this.lblOutputFolder, 0, 2);
        this.layoutInputs.Controls.Add(this.txtOutputFolder, 1, 2);
        this.layoutInputs.Controls.Add(this.cmdBrowseOutputFolder, 3, 2);
        this.layoutInputs.Dock = DockStyle.Top;
        this.layoutInputs.Name = "layoutInputs";
        this.layoutInputs.RowCount = 3;
        this.layoutInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutInputs.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutInputs.TabIndex = 0;
        // 
        // lblSubnet
        // 
        this.lblSubnet.Anchor = AnchorStyles.Left;
        this.lblSubnet.AutoSize = true;
        this.lblSubnet.Name = "lblSubnet";
        this.lblSubnet.Padding = new Padding(0, 6, 0, 6);
        this.lblSubnet.Text = "Subnet / Network Address";
        // 
        // txtSubnet
        // 
        this.txtSubnet.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtSubnet.Name = "txtSubnet";
        this.txtSubnet.TabIndex = 0;
        this.txtSubnet.Text = "192.168.0.0";
        // 
        // lblSubnetMask
        // 
        this.lblSubnetMask.Anchor = AnchorStyles.Left;
        this.lblSubnetMask.AutoSize = true;
        this.lblSubnetMask.Name = "lblSubnetMask";
        this.lblSubnetMask.Padding = new Padding(12, 6, 0, 6);
        this.lblSubnetMask.Text = "Subnet Mask / CIDR";
        // 
        // cboSubnetMask
        // 
        this.cboSubnetMask.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.cboSubnetMask.DropDownStyle = ComboBoxStyle.DropDownList;
        this.cboSubnetMask.FormattingEnabled = true;
        this.cboSubnetMask.Items.AddRange(new object[]
        {
            "/24 - 255.255.255.0",
            "/25 - 255.255.255.128",
            "/26 - 255.255.255.192",
            "/27 - 255.255.255.224",
            "/28 - 255.255.255.240"
        });
        this.cboSubnetMask.Name = "cboSubnetMask";
        this.cboSubnetMask.TabIndex = 1;
        // 
        // chkUseRange
        // 
        this.chkUseRange.Anchor = AnchorStyles.Left;
        this.chkUseRange.AutoSize = true;
        this.chkUseRange.Name = "chkUseRange";
        this.chkUseRange.Padding = new Padding(0, 6, 0, 6);
        this.chkUseRange.TabIndex = 23;
        this.chkUseRange.Text = "Use IP Range";
        this.chkUseRange.UseVisualStyleBackColor = true;
        this.chkUseRange.CheckedChanged += this.chkUseRange_CheckedChanged;
        // 
        // txtRangeStart
        // 
        this.txtRangeStart.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtRangeStart.Enabled = false;
        this.txtRangeStart.Name = "txtRangeStart";
        this.txtRangeStart.TabIndex = 24;
        this.txtRangeStart.Text = "172.16.1.0";
        // 
        // lblRangeTo
        // 
        this.lblRangeTo.Anchor = AnchorStyles.Left;
        this.lblRangeTo.AutoSize = true;
        this.lblRangeTo.Name = "lblRangeTo";
        this.lblRangeTo.Padding = new Padding(12, 6, 0, 6);
        this.lblRangeTo.Text = "End IP Address";
        // 
        // txtRangeEnd
        // 
        this.txtRangeEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtRangeEnd.Enabled = false;
        this.txtRangeEnd.Name = "txtRangeEnd";
        this.txtRangeEnd.TabIndex = 25;
        this.txtRangeEnd.Text = "172.16.11.255";
        // 
        // lblOutputFolder
        // 
        this.lblOutputFolder.Anchor = AnchorStyles.Left;
        this.lblOutputFolder.AutoSize = true;
        this.lblOutputFolder.Name = "lblOutputFolder";
        this.lblOutputFolder.Padding = new Padding(0, 6, 0, 6);
        this.lblOutputFolder.Text = "Output Folder";
        // 
        // txtOutputFolder
        // 
        this.txtOutputFolder.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.layoutInputs.SetColumnSpan(this.txtOutputFolder, 2);
        this.txtOutputFolder.Name = "txtOutputFolder";
        this.txtOutputFolder.TabIndex = 2;
        this.txtOutputFolder.Text = "C:\\Temp\\NetScan\\";
        // 
        // cmdBrowseOutputFolder
        // 
        this.cmdBrowseOutputFolder.Anchor = AnchorStyles.Left;
        this.cmdBrowseOutputFolder.AutoSize = true;
        this.cmdBrowseOutputFolder.Name = "cmdBrowseOutputFolder";
        this.cmdBrowseOutputFolder.TabIndex = 3;
        this.cmdBrowseOutputFolder.Text = "Browse";
        this.cmdBrowseOutputFolder.UseVisualStyleBackColor = true;
        this.cmdBrowseOutputFolder.Click += this.cmdBrowseOutputFolder_Click;
        // 
        // layoutButtons
        // 
        this.layoutButtons.AutoSize = true;
        this.layoutButtons.Controls.Add(this.cmdStartScan);
        this.layoutButtons.Controls.Add(this.cmdCancelScan);
        this.layoutButtons.Controls.Add(this.chkOnlineOnly);
        this.layoutButtons.Controls.Add(this.cmdClearResults);
        this.layoutButtons.Controls.Add(this.cmdOpenOutputFolder);
        this.layoutButtons.Dock = DockStyle.Top;
        this.layoutButtons.Name = "layoutButtons";
        this.layoutButtons.Padding = new Padding(0, 8, 0, 8);
        this.layoutButtons.TabIndex = 1;
        this.layoutButtons.WrapContents = true;
        // 
        // cmdStartScan
        // 
        this.cmdStartScan.AutoSize = true;
        this.cmdStartScan.Name = "cmdStartScan";
        this.cmdStartScan.TabIndex = 4;
        this.cmdStartScan.Text = "Start Scan";
        this.cmdStartScan.UseVisualStyleBackColor = true;
        this.cmdStartScan.Click += this.cmdStartScan_Click;
        // 
        // cmdCancelScan
        // 
        this.cmdCancelScan.AutoSize = true;
        this.cmdCancelScan.Enabled = false;
        this.cmdCancelScan.Name = "cmdCancelScan";
        this.cmdCancelScan.TabIndex = 5;
        this.cmdCancelScan.Text = "Cancel Scan";
        this.cmdCancelScan.UseVisualStyleBackColor = true;
        this.cmdCancelScan.Click += this.cmdCancelScan_Click;
        // 
        // chkOnlineOnly
        // 
        this.chkOnlineOnly.Appearance = Appearance.Button;
        this.chkOnlineOnly.AutoSize = true;
        this.chkOnlineOnly.Checked = true;
        this.chkOnlineOnly.CheckState = CheckState.Checked;
        this.chkOnlineOnly.Name = "chkOnlineOnly";
        this.chkOnlineOnly.Padding = new Padding(8, 0, 8, 0);
        this.chkOnlineOnly.TabIndex = 6;
        this.chkOnlineOnly.Text = "Online Only: On";
        this.chkOnlineOnly.TextAlign = ContentAlignment.MiddleCenter;
        this.chkOnlineOnly.UseVisualStyleBackColor = true;
        this.chkOnlineOnly.CheckedChanged += this.chkOnlineOnly_CheckedChanged;
        // 
        // cmdClearResults
        // 
        this.cmdClearResults.AutoSize = true;
        this.cmdClearResults.Name = "cmdClearResults";
        this.cmdClearResults.TabIndex = 7;
        this.cmdClearResults.Text = "Clear Results";
        this.cmdClearResults.UseVisualStyleBackColor = true;
        this.cmdClearResults.Click += this.cmdClearResults_Click;
        // 
        // cmdOpenOutputFolder
        // 
        this.cmdOpenOutputFolder.AutoSize = true;
        this.cmdOpenOutputFolder.Name = "cmdOpenOutputFolder";
        this.cmdOpenOutputFolder.TabIndex = 8;
        this.cmdOpenOutputFolder.Text = "Open Output Folder";
        this.cmdOpenOutputFolder.UseVisualStyleBackColor = true;
        this.cmdOpenOutputFolder.Click += this.cmdOpenOutputFolder_Click;
        // 
        // layoutDeepProbe
        // 
        this.layoutDeepProbe.AutoSize = true;
        this.layoutDeepProbe.Controls.Add(this.chkDeepProbe);
        this.layoutDeepProbe.Controls.Add(this.chkUseReverseDns);
        this.layoutDeepProbe.Controls.Add(this.chkUseNetBios);
        this.layoutDeepProbe.Controls.Add(this.chkUseMdns);
        this.layoutDeepProbe.Controls.Add(this.chkUseLlmnR);
        this.layoutDeepProbe.Controls.Add(this.chkUseSnmp);
        this.layoutDeepProbe.Controls.Add(this.chkUseSsdp);
        this.layoutDeepProbe.Controls.Add(this.chkUseWsDiscovery);
        this.layoutDeepProbe.Controls.Add(this.chkUseHttpInspection);
        this.layoutDeepProbe.Controls.Add(this.chkUseTlsCertificateInspection);
        this.layoutDeepProbe.Dock = DockStyle.Top;
        this.layoutDeepProbe.Name = "layoutDeepProbe";
        this.layoutDeepProbe.Padding = new Padding(0, 0, 0, 8);
        this.layoutDeepProbe.TabIndex = 12;
        this.layoutDeepProbe.WrapContents = true;
        // 
        // chkDeepProbe
        // 
        this.chkDeepProbe.AutoSize = true;
        this.chkDeepProbe.Checked = true;
        this.chkDeepProbe.CheckState = CheckState.Checked;
        this.chkDeepProbe.Margin = new Padding(3, 3, 12, 3);
        this.chkDeepProbe.Name = "chkDeepProbe";
        this.chkDeepProbe.TabIndex = 13;
        this.chkDeepProbe.Text = "Deep Probe / Enhanced Device Identification";
        this.chkDeepProbe.UseVisualStyleBackColor = true;
        this.chkDeepProbe.CheckedChanged += this.chkDeepProbe_CheckedChanged;
        // 
        // chkUseReverseDns
        // 
        this.chkUseReverseDns.AutoSize = true;
        this.chkUseReverseDns.Checked = true;
        this.chkUseReverseDns.CheckState = CheckState.Checked;
        this.chkUseReverseDns.Name = "chkUseReverseDns";
        this.chkUseReverseDns.TabIndex = 14;
        this.chkUseReverseDns.Text = "Reverse DNS";
        this.chkUseReverseDns.UseVisualStyleBackColor = true;
        // 
        // chkUseNetBios
        // 
        this.chkUseNetBios.AutoSize = true;
        this.chkUseNetBios.Checked = true;
        this.chkUseNetBios.CheckState = CheckState.Checked;
        this.chkUseNetBios.Name = "chkUseNetBios";
        this.chkUseNetBios.TabIndex = 15;
        this.chkUseNetBios.Text = "NetBIOS";
        this.chkUseNetBios.UseVisualStyleBackColor = true;
        // 
        // chkUseMdns
        // 
        this.chkUseMdns.AutoSize = true;
        this.chkUseMdns.Checked = true;
        this.chkUseMdns.CheckState = CheckState.Checked;
        this.chkUseMdns.Name = "chkUseMdns";
        this.chkUseMdns.TabIndex = 16;
        this.chkUseMdns.Text = "mDNS";
        this.chkUseMdns.UseVisualStyleBackColor = true;
        // 
        // chkUseLlmnR
        // 
        this.chkUseLlmnR.AutoSize = true;
        this.chkUseLlmnR.Checked = true;
        this.chkUseLlmnR.CheckState = CheckState.Checked;
        this.chkUseLlmnR.Name = "chkUseLlmnR";
        this.chkUseLlmnR.TabIndex = 17;
        this.chkUseLlmnR.Text = "LLMNR";
        this.chkUseLlmnR.UseVisualStyleBackColor = true;
        // 
        // chkUseSnmp
        // 
        this.chkUseSnmp.AutoSize = true;
        this.chkUseSnmp.Checked = true;
        this.chkUseSnmp.CheckState = CheckState.Checked;
        this.chkUseSnmp.Name = "chkUseSnmp";
        this.chkUseSnmp.TabIndex = 18;
        this.chkUseSnmp.Text = "SNMP";
        this.chkUseSnmp.UseVisualStyleBackColor = true;
        // 
        // chkUseSsdp
        // 
        this.chkUseSsdp.AutoSize = true;
        this.chkUseSsdp.Checked = true;
        this.chkUseSsdp.CheckState = CheckState.Checked;
        this.chkUseSsdp.Name = "chkUseSsdp";
        this.chkUseSsdp.TabIndex = 19;
        this.chkUseSsdp.Text = "SSDP";
        this.chkUseSsdp.UseVisualStyleBackColor = true;
        // 
        // chkUseWsDiscovery
        // 
        this.chkUseWsDiscovery.AutoSize = true;
        this.chkUseWsDiscovery.Checked = true;
        this.chkUseWsDiscovery.CheckState = CheckState.Checked;
        this.chkUseWsDiscovery.Name = "chkUseWsDiscovery";
        this.chkUseWsDiscovery.TabIndex = 20;
        this.chkUseWsDiscovery.Text = "WS-Discovery";
        this.chkUseWsDiscovery.UseVisualStyleBackColor = true;
        // 
        // chkUseHttpInspection
        // 
        this.chkUseHttpInspection.AutoSize = true;
        this.chkUseHttpInspection.Checked = true;
        this.chkUseHttpInspection.CheckState = CheckState.Checked;
        this.chkUseHttpInspection.Name = "chkUseHttpInspection";
        this.chkUseHttpInspection.TabIndex = 21;
        this.chkUseHttpInspection.Text = "HTTP Inspection";
        this.chkUseHttpInspection.UseVisualStyleBackColor = true;
        // 
        // chkUseTlsCertificateInspection
        // 
        this.chkUseTlsCertificateInspection.AutoSize = true;
        this.chkUseTlsCertificateInspection.Checked = true;
        this.chkUseTlsCertificateInspection.CheckState = CheckState.Checked;
        this.chkUseTlsCertificateInspection.Name = "chkUseTlsCertificateInspection";
        this.chkUseTlsCertificateInspection.TabIndex = 22;
        this.chkUseTlsCertificateInspection.Text = "TLS Certificate";
        this.chkUseTlsCertificateInspection.UseVisualStyleBackColor = true;
        // 
        // layoutStatus
        // 
        this.layoutStatus.AutoSize = true;
        this.layoutStatus.ColumnCount = 1;
        this.layoutStatus.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutStatus.Controls.Add(this.prgScanProgress, 0, 0);
        this.layoutStatus.Controls.Add(this.lblStatus, 0, 1);
        this.layoutStatus.Controls.Add(this.lblCounts, 0, 2);
        this.layoutStatus.Dock = DockStyle.Top;
        this.layoutStatus.Margin = new Padding(3, 3, 3, 8);
        this.layoutStatus.Name = "layoutStatus";
        this.layoutStatus.RowCount = 3;
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.TabIndex = 2;
        // 
        // prgScanProgress
        // 
        this.prgScanProgress.Dock = DockStyle.Top;
        this.prgScanProgress.Name = "prgScanProgress";
        this.prgScanProgress.Size = new Size(100, 23);
        this.prgScanProgress.TabIndex = 9;
        // 
        // lblStatus
        // 
        this.lblStatus.AutoEllipsis = true;
        this.lblStatus.AutoSize = true;
        this.lblStatus.Dock = DockStyle.Top;
        this.lblStatus.Margin = new Padding(3, 3, 3, 8);
        this.lblStatus.Name = "lblStatus";
        this.lblStatus.Padding = new Padding(0, 6, 0, 6);
        this.lblStatus.Text = "Ready.";
        // 
        // lblCounts
        // 
        this.lblCounts.AutoEllipsis = true;
        this.lblCounts.AutoSize = true;
        this.lblCounts.Dock = DockStyle.Top;
        this.lblCounts.Name = "lblCounts";
        this.lblCounts.Padding = new Padding(0, 0, 0, 6);
        this.lblCounts.Text = "Online: 0 | Total: 0 | Visible: 0";
        // 
        // splitResults
        // 
        this.splitResults.Dock = DockStyle.Fill;
        this.splitResults.FixedPanel = FixedPanel.Panel2;
        this.splitResults.Location = new Point(3, 135);
        this.splitResults.Margin = new Padding(3, 8, 3, 3);
        this.splitResults.Name = "splitResults";
        this.splitResults.Orientation = Orientation.Horizontal;
        // 
        // splitResults.Panel1
        // 
        this.splitResults.Panel1.Controls.Add(this.dgvScanResults);
        // 
        // splitResults.Panel2
        // 
        this.splitResults.Panel2.Controls.Add(this.lstDisplayProgress);
        this.splitResults.Size = new Size(100, 100);
        this.splitResults.SplitterDistance = 320;
        this.splitResults.TabIndex = 3;
        // 
        // dgvScanResults
        // 
        this.dgvScanResults.AllowUserToAddRows = false;
        this.dgvScanResults.AllowUserToDeleteRows = false;
        this.dgvScanResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        this.dgvScanResults.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        this.dgvScanResults.Columns.AddRange(new DataGridViewColumn[]
        {
            new DataGridViewTextBoxColumn { HeaderText = "IP Address", Name = "colIpAddress", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Online Status", Name = "colOnlineStatus", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "ICMP Status", Name = "colIcmpStatus", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "ARP Status", Name = "colArpStatus", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "MAC Address", Name = "colMacAddress", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Manufacturer", Name = "colManufacturer", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Manufacturer Source", Name = "colManufacturerSource", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Resolved Name", Name = "colResolvedName", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Name Source", Name = "colNameSource", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Host Name", Name = "colHostName", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "NetBIOS Name", Name = "colNetBiosName", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Device Type", Name = "colDeviceType", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Vendor", Name = "colVendor", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Model", Name = "colModel", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Firmware / OS", Name = "colFirmwareOrOs", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 22 SSH", Name = "colPort22", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 25 SMTP", Name = "colPort25", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 53 DNS", Name = "colPort53", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 80 HTTP", Name = "colPort80", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 135 RPC", Name = "colPort135", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 139 NetBIOS", Name = "colPort139", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 443 HTTPS", Name = "colPort443", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 445 SMB", Name = "colPort445", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 554 RTSP", Name = "colPort554", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 8080 HTTP Alt", Name = "colPort8080", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Port 3389 RDP", Name = "colPort3389", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Last Response Time", Name = "colLastResponseTime", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Discovery Notes", Name = "colDiscoveryNotes", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Notes", Name = "colNotes", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic }
        });
        this.dgvScanResults.Dock = DockStyle.Fill;
        this.dgvScanResults.MultiSelect = false;
        this.dgvScanResults.Name = "dgvScanResults";
        this.dgvScanResults.ReadOnly = true;
        this.dgvScanResults.RowHeadersVisible = false;
        this.dgvScanResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        this.dgvScanResults.TabIndex = 10;
        // 
        // lstDisplayProgress
        // 
        this.lstDisplayProgress.Dock = DockStyle.Fill;
        this.lstDisplayProgress.FormattingEnabled = true;
        this.lstDisplayProgress.HorizontalScrollbar = true;
        this.lstDisplayProgress.Name = "lstDisplayProgress";
        this.lstDisplayProgress.TabIndex = 11;
        // 
        // MainForm
        // 
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(1200, 760);
        this.Controls.Add(this.tabMain);
        this.MinimumSize = new Size(1000, 650);
        this.Name = "MainForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "NetScan - Network Scanner";
        this.Load += this.MainForm_Load;
        this.FormClosing += this.MainForm_FormClosing;
        this.tabMain.ResumeLayout(false);
        this.tabScan.ResumeLayout(false);
        this.layoutMain.ResumeLayout(false);
        this.layoutMain.PerformLayout();
        this.layoutInputs.ResumeLayout(false);
        this.layoutInputs.PerformLayout();
        this.layoutButtons.ResumeLayout(false);
        this.layoutButtons.PerformLayout();
        this.layoutDeepProbe.ResumeLayout(false);
        this.layoutDeepProbe.PerformLayout();
        this.layoutStatus.ResumeLayout(false);
        this.splitResults.Panel1.ResumeLayout(false);
        this.splitResults.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)this.splitResults).EndInit();
        this.splitResults.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)this.dgvScanResults).EndInit();
        this.ResumeLayout(false);
    }

    #endregion
}
