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
    private TabPage tabHelp;
    private TableLayoutPanel layoutHelp;
    private NetScan.Controls.CardPanel cardHelpHeader;
    private TableLayoutPanel layoutHelpHeader;
    private PictureBox picCompanyLogo;
    private Label lblHelpProduct;
    private Label lblHelpCompanyVersion;
    private Label lblHelpDescription;
    private LinkLabel lnkCompanyWebsite;
    private Button cmdSaveUserGuide;
    private TableLayoutPanel layoutHelpBody;
    private NetScan.Controls.CardPanel cardGuideContents;
    private TableLayoutPanel layoutGuideContents;
    private Label lblGuideContentsTitle;
    private NetScan.Controls.GuideTreeView treeGuide;
    private NetScan.Controls.CardPanel cardGuideReader;
    private TableLayoutPanel layoutGuideReader;
    private Label lblGuideSectionKicker;
    private Label lblGuideSectionTitle;
    private Panel pnlGuideRule;
    private RichTextBox rtbGuideBody;
    private FlowLayoutPanel layoutGuideNav;
    private Button cmdGuidePrevious;
    private Button cmdGuideNext;
    private Panel pnlHeader;
    private TableLayoutPanel layoutHeader;
    private Label lblAppTitle;
    private Label lblAppSubtitle;
    private TableLayoutPanel layoutMain;
    private TableLayoutPanel layoutCard;
    private NetScan.Controls.CardPanel cardScanTarget;
    private TableLayoutPanel layoutScanTarget;
    private FlowLayoutPanel layoutScanOptions;
    private NetScan.Controls.CardPanel cardMode;
    private NetScan.Controls.CardPanel cardSpeed;
    private NetScan.Controls.CardPanel cardShards;
    private NetScan.Controls.CardPanel cardTargets;
    private NetScan.Controls.CardPanel cardIdentify;
    private Label lblLaneMode;
    private Label lblLaneSpeed;
    private Label lblLaneShards;
    private Label lblLaneTargets;
    private Label lblLaneIdentify;
    private TableLayoutPanel layoutLaneMode;
    private TableLayoutPanel layoutLaneSpeed;
    private TableLayoutPanel layoutLaneShards;
    private TableLayoutPanel layoutLaneTargets;
    private TableLayoutPanel layoutOutputFolder;
    private TableLayoutPanel layoutLog;
    private Button cmdOpenLogFile;
    private System.Windows.Forms.Timer tmrLogSizeCheck;
    private Button cmdExportPdf;
    private TableLayoutPanel layoutInputs;
    private FlowLayoutPanel layoutScanButtons;
    private FlowLayoutPanel layoutResultButtons;
    private TableLayoutPanel layoutTargetColumn;
    private TableLayoutPanel layoutActionCards;
    private NetScan.Controls.CardPanel cardScanActions;
    private NetScan.Controls.CardPanel cardResultActions;
    private Label lblScanActions;
    private Label lblResultActions;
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
    private Button cmdExportExcel;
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
    private CheckBox chkRandomizeOrder;
    private CheckBox chkSynScan;
    private Label lblGlobalRate;
    private NumericUpDown nudGlobalRate;
    private Label lblPer24Rate;
    private NumericUpDown nudPer24Rate;
    private Label lblInFlight;
    private NumericUpDown nudInFlight;
    private Label lblRetries;
    private NumericUpDown nudRetries;
    private Label lblShardCount;
    private NumericUpDown nudShardCount;
    private Label lblShardIndex;
    private NumericUpDown nudShardIndex;
    private Label lblSeed;
    private NumericUpDown nudSeed;
    private Label lblExclusions;
    private TextBox txtExclusions;
    private Label lblAdditionalTargets;
    private TextBox txtAdditionalTargets;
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
        this.tabHelp = new TabPage();
        this.layoutHelp = new TableLayoutPanel();
        this.cardHelpHeader = new NetScan.Controls.CardPanel();
        this.layoutHelpHeader = new TableLayoutPanel();
        this.picCompanyLogo = new PictureBox();
        this.lblHelpProduct = new Label();
        this.lblHelpCompanyVersion = new Label();
        this.lblHelpDescription = new Label();
        this.lnkCompanyWebsite = new LinkLabel();
        this.cmdSaveUserGuide = new Button();
        this.layoutHelpBody = new TableLayoutPanel();
        this.cardGuideContents = new NetScan.Controls.CardPanel();
        this.layoutGuideContents = new TableLayoutPanel();
        this.lblGuideContentsTitle = new Label();
        this.treeGuide = new NetScan.Controls.GuideTreeView();
        this.cardGuideReader = new NetScan.Controls.CardPanel();
        this.layoutGuideReader = new TableLayoutPanel();
        this.lblGuideSectionKicker = new Label();
        this.lblGuideSectionTitle = new Label();
        this.pnlGuideRule = new Panel();
        this.rtbGuideBody = new RichTextBox();
        this.layoutGuideNav = new FlowLayoutPanel();
        this.cmdGuidePrevious = new Button();
        this.cmdGuideNext = new Button();
        this.pnlHeader = new Panel();
        this.layoutHeader = new TableLayoutPanel();
        this.lblAppTitle = new Label();
        this.lblAppSubtitle = new Label();
        this.layoutMain = new TableLayoutPanel();
        this.layoutCard = new TableLayoutPanel();
        this.cardScanTarget = new NetScan.Controls.CardPanel();
        this.layoutScanTarget = new TableLayoutPanel();
        this.layoutScanOptions = new FlowLayoutPanel();
        this.cardMode = new NetScan.Controls.CardPanel();
        this.cardSpeed = new NetScan.Controls.CardPanel();
        this.cardShards = new NetScan.Controls.CardPanel();
        this.cardTargets = new NetScan.Controls.CardPanel();
        this.cardIdentify = new NetScan.Controls.CardPanel();
        this.lblLaneMode = new Label();
        this.lblLaneSpeed = new Label();
        this.lblLaneShards = new Label();
        this.lblLaneTargets = new Label();
        this.lblLaneIdentify = new Label();
        this.layoutLaneMode = new TableLayoutPanel();
        this.layoutLaneSpeed = new TableLayoutPanel();
        this.layoutLaneShards = new TableLayoutPanel();
        this.layoutLaneTargets = new TableLayoutPanel();
        this.layoutOutputFolder = new TableLayoutPanel();
        this.layoutLog = new TableLayoutPanel();
        this.cmdOpenLogFile = new Button();
        this.tmrLogSizeCheck = new System.Windows.Forms.Timer(this.components);
        this.cmdExportPdf = new Button();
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
        this.layoutScanButtons = new FlowLayoutPanel();
        this.layoutResultButtons = new FlowLayoutPanel();
        this.layoutTargetColumn = new TableLayoutPanel();
        this.layoutActionCards = new TableLayoutPanel();
        this.cardScanActions = new NetScan.Controls.CardPanel();
        this.cardResultActions = new NetScan.Controls.CardPanel();
        this.lblScanActions = new Label();
        this.lblResultActions = new Label();
        this.cmdStartScan = new Button();
        this.cmdCancelScan = new Button();
        this.cmdClearResults = new Button();
        this.cmdOpenOutputFolder = new Button();
        this.cmdExportExcel = new Button();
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
        this.chkRandomizeOrder = new CheckBox();
        this.chkSynScan = new CheckBox();
        this.lblGlobalRate = new Label();
        this.nudGlobalRate = new NumericUpDown();
        this.lblPer24Rate = new Label();
        this.nudPer24Rate = new NumericUpDown();
        this.lblInFlight = new Label();
        this.nudInFlight = new NumericUpDown();
        this.lblRetries = new Label();
        this.nudRetries = new NumericUpDown();
        this.lblShardCount = new Label();
        this.nudShardCount = new NumericUpDown();
        this.lblShardIndex = new Label();
        this.nudShardIndex = new NumericUpDown();
        this.lblSeed = new Label();
        this.nudSeed = new NumericUpDown();
        this.lblExclusions = new Label();
        this.txtExclusions = new TextBox();
        this.lblAdditionalTargets = new Label();
        this.txtAdditionalTargets = new TextBox();
        this.layoutStatus = new TableLayoutPanel();
        this.prgScanProgress = new ProgressBar();
        this.lblStatus = new Label();
        this.lblCounts = new Label();
        this.splitResults = new SplitContainer();
        this.dgvScanResults = new DataGridView();
        this.lstDisplayProgress = new ListBox();
        this.tabMain.SuspendLayout();
        this.tabScan.SuspendLayout();
        this.tabHelp.SuspendLayout();
        this.layoutHelp.SuspendLayout();
        this.cardHelpHeader.SuspendLayout();
        this.layoutHelpHeader.SuspendLayout();
        this.layoutHelpBody.SuspendLayout();
        this.cardGuideContents.SuspendLayout();
        this.layoutGuideContents.SuspendLayout();
        this.cardGuideReader.SuspendLayout();
        this.layoutGuideReader.SuspendLayout();
        this.layoutGuideNav.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)this.picCompanyLogo).BeginInit();
        this.pnlHeader.SuspendLayout();
        this.layoutHeader.SuspendLayout();
        this.layoutMain.SuspendLayout();
        this.layoutCard.SuspendLayout();
        this.cardScanTarget.SuspendLayout();
        this.layoutScanTarget.SuspendLayout();
        this.layoutScanOptions.SuspendLayout();
        this.cardMode.SuspendLayout();
        this.cardSpeed.SuspendLayout();
        this.cardShards.SuspendLayout();
        this.cardTargets.SuspendLayout();
        this.cardIdentify.SuspendLayout();
        this.layoutOutputFolder.SuspendLayout();
        this.layoutLog.SuspendLayout();
        this.layoutLaneMode.SuspendLayout();
        this.layoutLaneSpeed.SuspendLayout();
        this.layoutLaneShards.SuspendLayout();
        this.layoutLaneTargets.SuspendLayout();
        this.layoutInputs.SuspendLayout();
        this.layoutScanButtons.SuspendLayout();
        this.layoutResultButtons.SuspendLayout();
        this.layoutTargetColumn.SuspendLayout();
        this.layoutActionCards.SuspendLayout();
        this.cardScanActions.SuspendLayout();
        this.cardResultActions.SuspendLayout();
        this.layoutDeepProbe.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)this.nudGlobalRate).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudPer24Rate).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudInFlight).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudRetries).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudShardCount).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudShardIndex).BeginInit();
        ((System.ComponentModel.ISupportInitialize)this.nudSeed).BeginInit();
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
        this.tabMain.Controls.Add(this.tabHelp);
        this.tabMain.Dock = DockStyle.Fill;
        this.tabMain.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
        this.tabMain.ItemSize = new Size(140, 34);
        this.tabMain.Name = "tabMain";
        this.tabMain.Padding = new Point(18, 6);
        this.tabMain.SelectedIndex = 0;
        this.tabMain.TabIndex = 0;
        // 
        // tabScan
        // 
        this.tabScan.AutoScroll = true;
        this.tabScan.BackColor = Color.FromArgb(239, 246, 255);
        this.tabScan.Controls.Add(this.layoutMain);
        this.tabScan.Name = "tabScan";
        this.tabScan.Padding = new Padding(16);
        this.tabScan.Text = "Network Scan";
        this.tabScan.UseVisualStyleBackColor = false;
        // 
        // layoutMain
        // 
        this.layoutMain.ColumnCount = 1;
        this.layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutMain.Controls.Add(this.pnlHeader, 0, 0);
        this.layoutMain.Controls.Add(this.layoutCard, 0, 1);
        this.layoutMain.Controls.Add(this.layoutStatus, 0, 2);
        this.layoutMain.Controls.Add(this.splitResults, 0, 3);
        this.layoutMain.BackColor = Color.FromArgb(239, 246, 255);
        this.layoutMain.Dock = DockStyle.Fill;
        this.layoutMain.Name = "layoutMain";
        this.layoutMain.RowCount = 4;
        // Absolute rows are tightened to their content at runtime. A percent row here was
        // letting the settings card keep a large empty band that should belong to the grid.
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        this.layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutMain.TabIndex = 0;
        // 
        // pnlHeader
        // 
        this.pnlHeader.AutoSize = true;
        this.pnlHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.pnlHeader.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        this.pnlHeader.BackColor = Color.FromArgb(219, 234, 254);
        this.pnlHeader.Controls.Add(this.layoutHeader);
        this.pnlHeader.Dock = DockStyle.None;
        this.pnlHeader.Margin = new Padding(0, 0, 0, 6);
        this.pnlHeader.Name = "pnlHeader";
        this.pnlHeader.Padding = new Padding(16, 4, 16, 4);
        this.pnlHeader.TabIndex = 27;
        // 
        // layoutHeader
        // 
        this.layoutHeader.AutoSize = true;
        this.layoutHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutHeader.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        this.layoutHeader.BackColor = Color.FromArgb(219, 234, 254);
        this.layoutHeader.ColumnCount = 1;
        this.layoutHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutHeader.Controls.Add(this.lblAppTitle, 0, 0);
        this.layoutHeader.Controls.Add(this.lblAppSubtitle, 0, 1);
        this.layoutHeader.Dock = DockStyle.None;
        this.layoutHeader.Margin = new Padding(0);
        this.layoutHeader.Name = "layoutHeader";
        this.layoutHeader.RowCount = 2;
        this.layoutHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblAppTitle
        // 
        this.lblAppTitle.Anchor = AnchorStyles.Left;
        this.lblAppTitle.AutoSize = true;
        this.lblAppTitle.Dock = DockStyle.None;
        this.lblAppTitle.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblAppTitle.ForeColor = Color.FromArgb(30, 64, 175);
        this.lblAppTitle.Margin = new Padding(0);
        this.lblAppTitle.Name = "lblAppTitle";
        this.lblAppTitle.Text = "NetScan";
        // 
        // lblAppSubtitle
        // 
        this.lblAppSubtitle.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.lblAppSubtitle.AutoSize = true;
        this.lblAppSubtitle.Dock = DockStyle.None;
        this.lblAppSubtitle.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblAppSubtitle.ForeColor = Color.FromArgb(71, 85, 105);
        this.lblAppSubtitle.Margin = new Padding(0);
        this.lblAppSubtitle.Name = "lblAppSubtitle";
        this.lblAppSubtitle.Text = "Mastermind Corp";
        //
        // layoutCard
        // The scan target card takes 40% of the width; the option cards share the remaining 60%.
        //
        this.layoutCard.BackColor = Color.FromArgb(239, 246, 255);
        this.layoutCard.ColumnCount = 2;
        this.layoutCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        this.layoutCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        this.layoutCard.Controls.Add(this.layoutTargetColumn, 0, 0);
        this.layoutCard.Controls.Add(this.layoutScanOptions, 1, 0);
        this.layoutCard.Dock = DockStyle.Fill;
        this.layoutCard.Margin = new Padding(0, 0, 0, 6);
        this.layoutCard.Name = "layoutCard";
        this.layoutCard.RowCount = 1;
        this.layoutCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutCard.TabIndex = 29;
        //
        // cardScanTarget
        //
        this.cardScanTarget.BackColor = Color.FromArgb(239, 246, 255);
        this.cardScanTarget.Controls.Add(this.layoutScanTarget);
        this.cardScanTarget.CornerRadius = 8;
        this.cardScanTarget.Dock = DockStyle.Fill;
        this.cardScanTarget.Margin = new Padding(0, 0, 0, 6);
        this.cardScanTarget.Name = "cardScanTarget";
        this.cardScanTarget.Padding = new Padding(10, 6, 10, 8);
        //
        // layoutScanTarget
        //
        this.layoutScanTarget.BackColor = Color.White;
        this.layoutScanTarget.ColumnCount = 1;
        this.layoutScanTarget.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutScanTarget.Controls.Add(this.layoutInputs, 0, 0);
        this.layoutScanTarget.Dock = DockStyle.Fill;
        this.layoutScanTarget.Margin = new Padding(0);
        this.layoutScanTarget.Name = "layoutScanTarget";
        this.layoutScanTarget.RowCount = 1;
        this.layoutScanTarget.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        //
        // layoutTargetColumn
        // Left column: the address card on top, the two button cards below it. Both row heights are
        // set at runtime to match the option-card lines on the right, so the gaps line up across.
        //
        this.layoutTargetColumn.BackColor = Color.FromArgb(239, 246, 255);
        this.layoutTargetColumn.ColumnCount = 1;
        this.layoutTargetColumn.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutTargetColumn.Controls.Add(this.cardScanTarget, 0, 0);
        this.layoutTargetColumn.Controls.Add(this.layoutActionCards, 0, 1);
        this.layoutTargetColumn.Dock = DockStyle.Fill;
        this.layoutTargetColumn.Margin = new Padding(0, 0, 6, 0);
        this.layoutTargetColumn.Name = "layoutTargetColumn";
        this.layoutTargetColumn.RowCount = 2;
        this.layoutTargetColumn.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutTargetColumn.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
        //
        // layoutActionCards
        // Scan controls on the left half, result actions on the right half.
        //
        this.layoutActionCards.BackColor = Color.FromArgb(239, 246, 255);
        this.layoutActionCards.ColumnCount = 2;
        this.layoutActionCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.layoutActionCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.layoutActionCards.Controls.Add(this.cardScanActions, 0, 0);
        this.layoutActionCards.Controls.Add(this.cardResultActions, 1, 0);
        this.layoutActionCards.Dock = DockStyle.Fill;
        this.layoutActionCards.Margin = new Padding(0);
        this.layoutActionCards.Name = "layoutActionCards";
        this.layoutActionCards.RowCount = 1;
        this.layoutActionCards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        //
        // cardScanActions
        //
        this.cardScanActions.BackColor = Color.FromArgb(239, 246, 255);
        this.cardScanActions.Controls.Add(this.layoutScanButtons);
        this.cardScanActions.CornerRadius = 8;
        this.cardScanActions.Dock = DockStyle.Fill;
        this.cardScanActions.Margin = new Padding(0, 0, 3, 0);
        this.cardScanActions.Name = "cardScanActions";
        this.cardScanActions.Padding = new Padding(8, 6, 8, 8);
        //
        // cardResultActions
        //
        this.cardResultActions.BackColor = Color.FromArgb(239, 246, 255);
        this.cardResultActions.Controls.Add(this.layoutResultButtons);
        this.cardResultActions.CornerRadius = 8;
        this.cardResultActions.Dock = DockStyle.Fill;
        this.cardResultActions.Margin = new Padding(3, 0, 0, 0);
        this.cardResultActions.Name = "cardResultActions";
        this.cardResultActions.Padding = new Padding(8, 6, 8, 8);
        //
        // lblScanActions
        //
        this.lblScanActions.AutoSize = true;
        this.lblScanActions.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblScanActions.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblScanActions.Margin = new Padding(0, 0, 0, 2);
        this.lblScanActions.Name = "lblScanActions";
        this.lblScanActions.Text = "SCAN";
        //
        // lblResultActions
        //
        this.lblResultActions.AutoSize = true;
        this.lblResultActions.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblResultActions.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblResultActions.Margin = new Padding(0, 0, 0, 2);
        this.lblResultActions.Name = "lblResultActions";
        this.lblResultActions.Text = "RESULTS";
        //
        // layoutScanOptions
        // Five option cards on the page background. They wrap to another line on narrow windows,
        // so they never overlap; ArrangeOptionCards in MainForm.cs evens out each line.
        //
        this.layoutScanOptions.BackColor = Color.FromArgb(239, 246, 255);
        this.layoutScanOptions.Controls.Add(this.cardMode);
        this.layoutScanOptions.Controls.Add(this.cardShards);
        this.layoutScanOptions.Controls.Add(this.cardSpeed);
        this.layoutScanOptions.Controls.Add(this.cardTargets);
        this.layoutScanOptions.Controls.Add(this.cardIdentify);
        this.layoutScanOptions.Dock = DockStyle.Fill;
        this.layoutScanOptions.Margin = new Padding(6, 0, 0, 0);
        this.layoutScanOptions.Name = "layoutScanOptions";
        this.layoutScanOptions.Padding = new Padding(0);
        this.layoutScanOptions.WrapContents = true;
        this.layoutScanOptions.SetFlowBreak(this.cardTargets, true);
        //
        // cardMode
        //
        this.cardMode.BackColor = Color.FromArgb(239, 246, 255);
        this.cardMode.Controls.Add(this.layoutLaneMode);
        this.cardMode.CornerRadius = 8;
        this.cardMode.Margin = new Padding(0, 0, 6, 6);
        this.cardMode.Name = "cardMode";
        this.cardMode.Padding = new Padding(8, 6, 8, 8);
        this.cardMode.Size = new Size(200, 80);
        //
        // cardSpeed
        //
        this.cardSpeed.BackColor = Color.FromArgb(239, 246, 255);
        this.cardSpeed.Controls.Add(this.layoutLaneSpeed);
        this.cardSpeed.CornerRadius = 8;
        this.cardSpeed.Margin = new Padding(0, 0, 6, 6);
        this.cardSpeed.Name = "cardSpeed";
        this.cardSpeed.Padding = new Padding(8, 6, 8, 8);
        this.cardSpeed.Size = new Size(360, 80);
        //
        // cardShards
        //
        this.cardShards.BackColor = Color.FromArgb(239, 246, 255);
        this.cardShards.Controls.Add(this.layoutLaneShards);
        this.cardShards.CornerRadius = 8;
        this.cardShards.Margin = new Padding(0, 0, 6, 6);
        this.cardShards.Name = "cardShards";
        this.cardShards.Padding = new Padding(8, 6, 8, 8);
        this.cardShards.Size = new Size(260, 80);
        //
        // cardTargets
        //
        this.cardTargets.BackColor = Color.FromArgb(239, 246, 255);
        this.cardTargets.Controls.Add(this.layoutLaneTargets);
        this.cardTargets.CornerRadius = 8;
        this.cardTargets.Margin = new Padding(0, 0, 6, 6);
        this.cardTargets.Name = "cardTargets";
        this.cardTargets.Padding = new Padding(8, 6, 8, 8);
        this.cardTargets.Size = new Size(250, 80);
        //
        // cardIdentify
        //
        this.cardIdentify.BackColor = Color.FromArgb(239, 246, 255);
        this.cardIdentify.Controls.Add(this.layoutDeepProbe);
        this.cardIdentify.CornerRadius = 8;
        this.cardIdentify.Margin = new Padding(0, 0, 6, 6);
        this.cardIdentify.Name = "cardIdentify";
        this.cardIdentify.Padding = new Padding(8, 6, 8, 8);
        this.cardIdentify.Size = new Size(900, 52);
        //
        // lblLaneMode
        // Card captions share one style: small blue capitals above the card's settings.
        //
        this.lblLaneMode.AutoSize = true;
        this.lblLaneMode.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblLaneMode.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblLaneMode.Margin = new Padding(0, 0, 0, 2);
        this.lblLaneMode.Name = "lblLaneMode";
        this.lblLaneMode.Text = "MODE";
        //
        // lblLaneSpeed
        //
        this.lblLaneSpeed.AutoSize = true;
        this.lblLaneSpeed.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblLaneSpeed.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblLaneSpeed.Margin = new Padding(0, 0, 0, 2);
        this.lblLaneSpeed.Name = "lblLaneSpeed";
        this.lblLaneSpeed.Text = "SPEED";
        //
        // lblLaneShards
        //
        this.lblLaneShards.AutoSize = true;
        this.lblLaneShards.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblLaneShards.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblLaneShards.Margin = new Padding(0, 0, 0, 2);
        this.lblLaneShards.Name = "lblLaneShards";
        this.lblLaneShards.Text = "SHARDS";
        //
        // lblLaneTargets
        //
        this.lblLaneTargets.AutoSize = true;
        this.lblLaneTargets.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblLaneTargets.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblLaneTargets.Margin = new Padding(0, 0, 0, 2);
        this.lblLaneTargets.Name = "lblLaneTargets";
        this.lblLaneTargets.Text = "TARGETS";
        //
        // lblLaneIdentify
        //
        this.lblLaneIdentify.AutoSize = true;
        this.lblLaneIdentify.Font = new Font("Segoe UI Semibold", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblLaneIdentify.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblLaneIdentify.Margin = new Padding(0, 0, 0, 2);
        this.lblLaneIdentify.Name = "lblLaneIdentify";
        this.lblLaneIdentify.Text = "IDENTIFY";
        //
        // layoutLaneMode
        //
        this.layoutLaneMode.AutoSize = true;
        this.layoutLaneMode.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutLaneMode.BackColor = Color.White;
        // Seed sits beside Randomize order because it only controls the randomized visiting order.
        this.layoutLaneMode.ColumnCount = 3;
        this.layoutLaneMode.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneMode.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneMode.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneMode.Controls.Add(this.lblLaneMode, 0, 0);
        this.layoutLaneMode.Controls.Add(this.chkRandomizeOrder, 0, 1);
        this.layoutLaneMode.Controls.Add(this.lblSeed, 1, 1);
        this.layoutLaneMode.Controls.Add(this.nudSeed, 2, 1);
        this.layoutLaneMode.Controls.Add(this.chkSynScan, 0, 2);
        this.layoutLaneMode.Dock = DockStyle.Fill;
        this.layoutLaneMode.Margin = new Padding(0);
        this.layoutLaneMode.Name = "layoutLaneMode";
        this.layoutLaneMode.RowCount = 3;
        this.layoutLaneMode.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneMode.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneMode.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneMode.SetColumnSpan(this.lblLaneMode, 3);
        this.layoutLaneMode.SetColumnSpan(this.chkSynScan, 3);
        //
        // layoutLaneSpeed
        // Two label/value pairs per line: the rate limits on top, concurrency and retries below.
        //
        this.layoutLaneSpeed.AutoSize = true;
        this.layoutLaneSpeed.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutLaneSpeed.BackColor = Color.White;
        this.layoutLaneSpeed.ColumnCount = 4;
        this.layoutLaneSpeed.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.Controls.Add(this.lblLaneSpeed, 0, 0);
        this.layoutLaneSpeed.Controls.Add(this.lblGlobalRate, 0, 1);
        this.layoutLaneSpeed.Controls.Add(this.nudGlobalRate, 1, 1);
        this.layoutLaneSpeed.Controls.Add(this.lblPer24Rate, 2, 1);
        this.layoutLaneSpeed.Controls.Add(this.nudPer24Rate, 3, 1);
        this.layoutLaneSpeed.Controls.Add(this.lblInFlight, 0, 2);
        this.layoutLaneSpeed.Controls.Add(this.nudInFlight, 1, 2);
        this.layoutLaneSpeed.Controls.Add(this.lblRetries, 2, 2);
        this.layoutLaneSpeed.Controls.Add(this.nudRetries, 3, 2);
        this.layoutLaneSpeed.Dock = DockStyle.Fill;
        this.layoutLaneSpeed.Margin = new Padding(0);
        this.layoutLaneSpeed.Name = "layoutLaneSpeed";
        this.layoutLaneSpeed.RowCount = 3;
        this.layoutLaneSpeed.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneSpeed.SetColumnSpan(this.lblLaneSpeed, 4);
        //
        // layoutLaneShards
        //
        this.layoutLaneShards.AutoSize = true;
        this.layoutLaneShards.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutLaneShards.BackColor = Color.White;
        this.layoutLaneShards.ColumnCount = 2;
        this.layoutLaneShards.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneShards.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneShards.Controls.Add(this.lblLaneShards, 0, 0);
        this.layoutLaneShards.Controls.Add(this.lblShardCount, 0, 1);
        this.layoutLaneShards.Controls.Add(this.nudShardCount, 1, 1);
        this.layoutLaneShards.Controls.Add(this.lblShardIndex, 0, 2);
        this.layoutLaneShards.Controls.Add(this.nudShardIndex, 1, 2);
        this.layoutLaneShards.Dock = DockStyle.Fill;
        this.layoutLaneShards.Margin = new Padding(0);
        this.layoutLaneShards.Name = "layoutLaneShards";
        this.layoutLaneShards.RowCount = 3;
        this.layoutLaneShards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneShards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneShards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneShards.SetColumnSpan(this.lblLaneShards, 2);
        //
        // layoutLaneTargets
        // The text boxes are widened at runtime when this card ends a line, so the card edge aligns.
        //
        this.layoutLaneTargets.AutoSize = true;
        this.layoutLaneTargets.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutLaneTargets.BackColor = Color.White;
        this.layoutLaneTargets.ColumnCount = 2;
        this.layoutLaneTargets.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneTargets.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLaneTargets.Controls.Add(this.lblLaneTargets, 0, 0);
        this.layoutLaneTargets.Controls.Add(this.lblAdditionalTargets, 0, 1);
        this.layoutLaneTargets.Controls.Add(this.txtAdditionalTargets, 1, 1);
        this.layoutLaneTargets.Controls.Add(this.lblExclusions, 0, 2);
        this.layoutLaneTargets.Controls.Add(this.txtExclusions, 1, 2);
        this.layoutLaneTargets.Dock = DockStyle.Fill;
        this.layoutLaneTargets.Margin = new Padding(0);
        this.layoutLaneTargets.Name = "layoutLaneTargets";
        this.layoutLaneTargets.RowCount = 3;
        this.layoutLaneTargets.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneTargets.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneTargets.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutLaneTargets.SetColumnSpan(this.lblLaneTargets, 2);
        //
        // layoutInputs
        // Label columns size to their text; the two input columns split what is left of the half-width card.
        //
        this.layoutInputs.AutoSize = true;
        this.layoutInputs.BackColor = Color.White;
        this.layoutInputs.ColumnCount = 4;
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        this.layoutInputs.Controls.Add(this.lblSubnet, 0, 0);
        this.layoutInputs.Controls.Add(this.txtSubnet, 1, 0);
        this.layoutInputs.Controls.Add(this.lblSubnetMask, 2, 0);
        this.layoutInputs.Controls.Add(this.cboSubnetMask, 3, 0);
        this.layoutInputs.Controls.Add(this.chkUseRange, 0, 1);
        this.layoutInputs.Controls.Add(this.txtRangeStart, 1, 1);
        this.layoutInputs.Controls.Add(this.lblRangeTo, 2, 1);
        this.layoutInputs.Controls.Add(this.txtRangeEnd, 3, 1);
        this.layoutInputs.Controls.Add(this.lblOutputFolder, 0, 2);
        this.layoutInputs.Controls.Add(this.layoutOutputFolder, 1, 2);
        this.layoutInputs.SetColumnSpan(this.layoutOutputFolder, 3);
        this.layoutInputs.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutInputs.Dock = DockStyle.Fill;
        this.layoutInputs.Margin = new Padding(0, 0, 0, 0);
        this.layoutInputs.Name = "layoutInputs";
        this.layoutInputs.Padding = new Padding(0, 0, 0, 4);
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
        this.lblSubnet.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblSubnet.ForeColor = Color.FromArgb(55, 65, 81);
        this.lblSubnet.Name = "lblSubnet";
        this.lblSubnet.Padding = new Padding(0, 3, 0, 3);
        this.lblSubnet.Text = "Subnet / Network Address";
        // 
        // txtSubnet
        // 
        this.txtSubnet.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtSubnet.BackColor = Color.FromArgb(248, 250, 252);
        this.txtSubnet.BorderStyle = BorderStyle.FixedSingle;
        this.txtSubnet.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.txtSubnet.Name = "txtSubnet";
        this.txtSubnet.TabIndex = 0;
        this.txtSubnet.Text = "192.168.0.0";
        // 
        // lblSubnetMask
        // 
        this.lblSubnetMask.Anchor = AnchorStyles.Left;
        this.lblSubnetMask.AutoSize = true;
        this.lblSubnetMask.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblSubnetMask.ForeColor = Color.FromArgb(55, 65, 81);
        this.lblSubnetMask.Name = "lblSubnetMask";
        this.lblSubnetMask.Padding = new Padding(10, 3, 0, 3);
        this.lblSubnetMask.Text = "Subnet Mask / CIDR";
        // 
        // cboSubnetMask
        // 
        this.cboSubnetMask.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.cboSubnetMask.BackColor = Color.FromArgb(248, 250, 252);
        this.cboSubnetMask.DropDownStyle = ComboBoxStyle.DropDownList;
        // System style draws the normal Windows border; Flat style drew none and looked unfinished.
        this.cboSubnetMask.FlatStyle = FlatStyle.System;
        this.cboSubnetMask.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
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
        this.chkUseRange.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.chkUseRange.ForeColor = Color.FromArgb(55, 65, 81);
        this.chkUseRange.Name = "chkUseRange";
        this.chkUseRange.Padding = new Padding(0, 3, 0, 3);
        this.chkUseRange.TabIndex = 23;
        this.chkUseRange.Text = "Use IP Range";
        this.chkUseRange.UseVisualStyleBackColor = false;
        this.chkUseRange.CheckedChanged += this.chkUseRange_CheckedChanged;
        // 
        // txtRangeStart
        // 
        this.txtRangeStart.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtRangeStart.BackColor = Color.FromArgb(248, 250, 252);
        this.txtRangeStart.BorderStyle = BorderStyle.FixedSingle;
        this.txtRangeStart.Enabled = false;
        this.txtRangeStart.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.txtRangeStart.Name = "txtRangeStart";
        this.txtRangeStart.TabIndex = 24;
        this.txtRangeStart.Text = "172.16.1.0";
        // 
        // lblRangeTo
        // 
        this.lblRangeTo.Anchor = AnchorStyles.Left;
        this.lblRangeTo.AutoSize = true;
        this.lblRangeTo.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblRangeTo.ForeColor = Color.FromArgb(55, 65, 81);
        this.lblRangeTo.Name = "lblRangeTo";
        this.lblRangeTo.Padding = new Padding(10, 3, 0, 3);
        this.lblRangeTo.Text = "End IP Address";
        // 
        // txtRangeEnd
        // 
        this.txtRangeEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtRangeEnd.BackColor = Color.FromArgb(248, 250, 252);
        this.txtRangeEnd.BorderStyle = BorderStyle.FixedSingle;
        this.txtRangeEnd.Enabled = false;
        this.txtRangeEnd.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.txtRangeEnd.Name = "txtRangeEnd";
        this.txtRangeEnd.TabIndex = 25;
        this.txtRangeEnd.Text = "172.16.11.255";
        // 
        // lblOutputFolder
        // 
        this.lblOutputFolder.Anchor = AnchorStyles.Left;
        this.lblOutputFolder.AutoSize = true;
        this.lblOutputFolder.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblOutputFolder.ForeColor = Color.FromArgb(55, 65, 81);
        this.lblOutputFolder.Name = "lblOutputFolder";
        this.lblOutputFolder.Padding = new Padding(0, 3, 0, 3);
        this.lblOutputFolder.Text = "Output Folder";
        // 
        // txtOutputFolder
        // 
        this.txtOutputFolder.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        this.txtOutputFolder.BackColor = Color.FromArgb(248, 250, 252);
        this.txtOutputFolder.BorderStyle = BorderStyle.FixedSingle;
        this.txtOutputFolder.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.txtOutputFolder.Name = "txtOutputFolder";
        this.txtOutputFolder.TabIndex = 2;
        this.txtOutputFolder.Text = "C:\\Temp\\NetScan\\";
        // 
        // cmdBrowseOutputFolder
        // 
        this.cmdBrowseOutputFolder.Anchor = AnchorStyles.Right;
        this.cmdBrowseOutputFolder.BackColor = Color.FromArgb(239, 246, 255);
        this.cmdBrowseOutputFolder.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdBrowseOutputFolder.FlatStyle = FlatStyle.Flat;
        this.cmdBrowseOutputFolder.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdBrowseOutputFolder.ForeColor = Color.FromArgb(31, 41, 55);
        this.cmdBrowseOutputFolder.Margin = new Padding(6, 2, 0, 2);
        this.cmdBrowseOutputFolder.Name = "cmdBrowseOutputFolder";
        this.cmdBrowseOutputFolder.Size = new Size(80, 26);
        this.cmdBrowseOutputFolder.TabIndex = 3;
        this.cmdBrowseOutputFolder.Text = "Browse";
        this.cmdBrowseOutputFolder.UseVisualStyleBackColor = false;
        this.cmdBrowseOutputFolder.Click += this.cmdBrowseOutputFolder_Click;
        //
        // layoutOutputFolder
        // Spans the three input columns so the text box stretches and the two buttons end exactly
        // where the End IP Address box ends.
        //
        this.layoutOutputFolder.AutoSize = true;
        this.layoutOutputFolder.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutOutputFolder.BackColor = Color.White;
        this.layoutOutputFolder.ColumnCount = 3;
        this.layoutOutputFolder.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutOutputFolder.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutOutputFolder.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutOutputFolder.Controls.Add(this.txtOutputFolder, 0, 0);
        this.layoutOutputFolder.Controls.Add(this.cmdBrowseOutputFolder, 1, 0);
        this.layoutOutputFolder.Controls.Add(this.cmdOpenOutputFolder, 2, 0);
        this.layoutOutputFolder.Dock = DockStyle.Fill;
        this.layoutOutputFolder.Margin = new Padding(0, 0, 3, 0);
        this.layoutOutputFolder.Name = "layoutOutputFolder";
        this.layoutOutputFolder.RowCount = 1;
        this.layoutOutputFolder.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        //
        // layoutScanButtons
        // MainForm.ArrangeActionButtons widens the buttons to fill the card when they fit on one
        // line; on a narrow window they keep their natural width and wrap instead of clipping.
        //
        this.layoutScanButtons.AutoSize = true;
        this.layoutScanButtons.BackColor = Color.White;
        this.layoutScanButtons.Controls.Add(this.lblScanActions);
        this.layoutScanButtons.Controls.Add(this.cmdStartScan);
        this.layoutScanButtons.Controls.Add(this.cmdCancelScan);
        this.layoutScanButtons.Controls.Add(this.chkOnlineOnly);
        this.layoutScanButtons.SetFlowBreak(this.lblScanActions, true);
        this.layoutScanButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutScanButtons.Dock = DockStyle.Fill;
        this.layoutScanButtons.Margin = new Padding(0);
        this.layoutScanButtons.Name = "layoutScanButtons";
        this.layoutScanButtons.Padding = new Padding(0);
        this.layoutScanButtons.TabIndex = 1;
        this.layoutScanButtons.WrapContents = true;
        //
        // layoutResultButtons
        //
        this.layoutResultButtons.AutoSize = true;
        this.layoutResultButtons.BackColor = Color.White;
        this.layoutResultButtons.Controls.Add(this.lblResultActions);
        this.layoutResultButtons.Controls.Add(this.cmdClearResults);
        this.layoutResultButtons.Controls.Add(this.cmdExportExcel);
        this.layoutResultButtons.Controls.Add(this.cmdExportPdf);
        this.layoutResultButtons.SetFlowBreak(this.lblResultActions, true);
        this.layoutResultButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutResultButtons.Dock = DockStyle.Fill;
        this.layoutResultButtons.Margin = new Padding(0);
        this.layoutResultButtons.Name = "layoutResultButtons";
        this.layoutResultButtons.Padding = new Padding(0);
        this.layoutResultButtons.TabIndex = 2;
        this.layoutResultButtons.WrapContents = true;
        // 
        // cmdStartScan
        // 
        this.cmdStartScan.BackColor = Color.FromArgb(96, 165, 250);
        this.cmdStartScan.FlatAppearance.BorderSize = 0;
        this.cmdStartScan.FlatStyle = FlatStyle.Flat;
        this.cmdStartScan.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdStartScan.ForeColor = Color.White;
        this.cmdStartScan.Margin = new Padding(0, 3, 6, 3);
        this.cmdStartScan.Name = "cmdStartScan";
        this.cmdStartScan.Size = new Size(100, 30);
        this.cmdStartScan.TabIndex = 4;
        this.cmdStartScan.Text = "Start Scan";
        this.cmdStartScan.UseVisualStyleBackColor = false;
        this.cmdStartScan.Click += this.cmdStartScan_Click;
        // 
        // cmdCancelScan
        // 
        this.cmdCancelScan.BackColor = Color.FromArgb(254, 226, 226);
        this.cmdCancelScan.Enabled = false;
        this.cmdCancelScan.FlatAppearance.BorderColor = Color.FromArgb(248, 113, 113);
        this.cmdCancelScan.FlatStyle = FlatStyle.Flat;
        this.cmdCancelScan.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdCancelScan.ForeColor = Color.FromArgb(153, 27, 27);
        this.cmdCancelScan.Margin = new Padding(0, 3, 6, 3);
        this.cmdCancelScan.Name = "cmdCancelScan";
        this.cmdCancelScan.Size = new Size(100, 30);
        this.cmdCancelScan.TabIndex = 5;
        this.cmdCancelScan.Text = "Cancel Scan";
        this.cmdCancelScan.UseVisualStyleBackColor = false;
        this.cmdCancelScan.Click += this.cmdCancelScan_Click;
        // 
        // chkOnlineOnly
        // 
        this.chkOnlineOnly.Appearance = Appearance.Button;
        this.chkOnlineOnly.BackColor = Color.FromArgb(219, 234, 254);
        this.chkOnlineOnly.Checked = true;
        this.chkOnlineOnly.CheckState = CheckState.Checked;
        this.chkOnlineOnly.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
        this.chkOnlineOnly.FlatStyle = FlatStyle.Flat;
        this.chkOnlineOnly.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.chkOnlineOnly.ForeColor = Color.FromArgb(30, 64, 175);
        this.chkOnlineOnly.Margin = new Padding(0, 3, 0, 3);
        this.chkOnlineOnly.Name = "chkOnlineOnly";
        this.chkOnlineOnly.Padding = new Padding(8, 0, 8, 0);
        this.chkOnlineOnly.Size = new Size(124, 30);
        this.chkOnlineOnly.TabIndex = 6;
        this.chkOnlineOnly.Text = "Online Only: On";
        this.chkOnlineOnly.TextAlign = ContentAlignment.MiddleCenter;
        this.chkOnlineOnly.UseVisualStyleBackColor = false;
        this.chkOnlineOnly.CheckedChanged += this.chkOnlineOnly_CheckedChanged;
        // 
        // cmdClearResults
        // 
        this.cmdClearResults.BackColor = Color.White;
        this.cmdClearResults.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdClearResults.FlatStyle = FlatStyle.Flat;
        this.cmdClearResults.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdClearResults.ForeColor = Color.FromArgb(55, 65, 81);
        this.cmdClearResults.Margin = new Padding(0, 3, 6, 3);
        this.cmdClearResults.Name = "cmdClearResults";
        this.cmdClearResults.Size = new Size(104, 30);
        this.cmdClearResults.TabIndex = 7;
        this.cmdClearResults.Text = "Clear Results";
        this.cmdClearResults.UseVisualStyleBackColor = false;
        this.cmdClearResults.Click += this.cmdClearResults_Click;
        // 
        // cmdOpenOutputFolder
        // 
        this.cmdOpenOutputFolder.Anchor = AnchorStyles.Right;
        this.cmdOpenOutputFolder.BackColor = Color.FromArgb(239, 246, 255);
        this.cmdOpenOutputFolder.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdOpenOutputFolder.FlatStyle = FlatStyle.Flat;
        this.cmdOpenOutputFolder.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdOpenOutputFolder.ForeColor = Color.FromArgb(31, 41, 55);
        this.cmdOpenOutputFolder.Margin = new Padding(6, 2, 0, 2);
        this.cmdOpenOutputFolder.Name = "cmdOpenOutputFolder";
        this.cmdOpenOutputFolder.Size = new Size(80, 26);
        this.cmdOpenOutputFolder.TabIndex = 8;
        this.cmdOpenOutputFolder.Text = "Open";
        this.cmdOpenOutputFolder.UseVisualStyleBackColor = false;
        this.cmdOpenOutputFolder.Click += this.cmdOpenOutputFolder_Click;
        // 
        // cmdExportExcel
        // 
        this.cmdExportExcel.BackColor = Color.White;
        this.cmdExportExcel.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdExportExcel.FlatStyle = FlatStyle.Flat;
        this.cmdExportExcel.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdExportExcel.ForeColor = Color.FromArgb(55, 65, 81);
        this.cmdExportExcel.Margin = new Padding(0, 3, 6, 3);
        this.cmdExportExcel.Name = "cmdExportExcel";
        this.cmdExportExcel.Size = new Size(116, 30);
        this.cmdExportExcel.TabIndex = 26;
        this.cmdExportExcel.Text = "Export to Excel";
        this.cmdExportExcel.UseVisualStyleBackColor = false;
        this.cmdExportExcel.Click += this.cmdExportExcel_Click;
        //
        // cmdExportPdf
        //
        this.cmdExportPdf.BackColor = Color.White;
        this.cmdExportPdf.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdExportPdf.FlatStyle = FlatStyle.Flat;
        this.cmdExportPdf.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdExportPdf.ForeColor = Color.FromArgb(55, 65, 81);
        this.cmdExportPdf.Margin = new Padding(0, 3, 0, 3);
        this.cmdExportPdf.Name = "cmdExportPdf";
        this.cmdExportPdf.Size = new Size(110, 30);
        this.cmdExportPdf.TabIndex = 27;
        this.cmdExportPdf.Text = "Export to PDF";
        this.cmdExportPdf.UseVisualStyleBackColor = false;
        this.cmdExportPdf.Click += this.cmdExportPdf_Click;
        // 
        // layoutDeepProbe
        // 
        this.layoutDeepProbe.AutoSize = true;
        this.layoutDeepProbe.BackColor = Color.White;
        this.layoutDeepProbe.Controls.Add(this.lblLaneIdentify);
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
        this.layoutDeepProbe.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutDeepProbe.Dock = DockStyle.Fill;
        this.layoutDeepProbe.Margin = new Padding(0, 0, 0, 0);
        this.layoutDeepProbe.Name = "layoutDeepProbe";
        this.layoutDeepProbe.Padding = new Padding(0);
        this.layoutDeepProbe.TabIndex = 12;
        this.layoutDeepProbe.WrapContents = true;
        // The caption gets its own line. The master switch and the protocols share the next line
        // and only wrap when the window is too narrow to hold them all.
        this.layoutDeepProbe.SetFlowBreak(this.lblLaneIdentify, true);
        // 
        // chkDeepProbe
        // 
        this.chkDeepProbe.AutoSize = true;
        this.chkDeepProbe.Checked = true;
        this.chkDeepProbe.CheckState = CheckState.Checked;
        this.chkDeepProbe.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.chkDeepProbe.ForeColor = Color.FromArgb(17, 24, 39);
        this.chkDeepProbe.Margin = new Padding(0, 2, 14, 2);
        this.chkDeepProbe.Name = "chkDeepProbe";
        this.chkDeepProbe.TabIndex = 13;
        this.chkDeepProbe.Text = "Deep Probe";
        this.chkDeepProbe.UseVisualStyleBackColor = false;
        this.chkDeepProbe.CheckedChanged += this.chkDeepProbe_CheckedChanged;
        // 
        // chkUseReverseDns
        // 
        this.chkUseReverseDns.AutoSize = true;
        this.chkUseReverseDns.Checked = true;
        this.chkUseReverseDns.CheckState = CheckState.Checked;
        this.chkUseReverseDns.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseReverseDns.Margin = new Padding(0, 2, 10, 2);
        this.chkUseReverseDns.Name = "chkUseReverseDns";
        this.chkUseReverseDns.TabIndex = 14;
        this.chkUseReverseDns.Text = "Reverse DNS";
        this.chkUseReverseDns.UseVisualStyleBackColor = false;
        // 
        // chkUseNetBios
        // 
        this.chkUseNetBios.AutoSize = true;
        this.chkUseNetBios.Checked = true;
        this.chkUseNetBios.CheckState = CheckState.Checked;
        this.chkUseNetBios.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseNetBios.Margin = new Padding(0, 2, 10, 2);
        this.chkUseNetBios.Name = "chkUseNetBios";
        this.chkUseNetBios.TabIndex = 15;
        this.chkUseNetBios.Text = "NetBIOS";
        this.chkUseNetBios.UseVisualStyleBackColor = false;
        // 
        // chkUseMdns
        // 
        this.chkUseMdns.AutoSize = true;
        this.chkUseMdns.Checked = true;
        this.chkUseMdns.CheckState = CheckState.Checked;
        this.chkUseMdns.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseMdns.Margin = new Padding(0, 2, 10, 2);
        this.chkUseMdns.Name = "chkUseMdns";
        this.chkUseMdns.TabIndex = 16;
        this.chkUseMdns.Text = "mDNS";
        this.chkUseMdns.UseVisualStyleBackColor = false;
        // 
        // chkUseLlmnR
        // 
        this.chkUseLlmnR.AutoSize = true;
        this.chkUseLlmnR.Checked = true;
        this.chkUseLlmnR.CheckState = CheckState.Checked;
        this.chkUseLlmnR.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseLlmnR.Margin = new Padding(0, 2, 10, 2);
        this.chkUseLlmnR.Name = "chkUseLlmnR";
        this.chkUseLlmnR.TabIndex = 17;
        this.chkUseLlmnR.Text = "LLMNR";
        this.chkUseLlmnR.UseVisualStyleBackColor = false;
        // 
        // chkUseSnmp
        // 
        this.chkUseSnmp.AutoSize = true;
        this.chkUseSnmp.Checked = true;
        this.chkUseSnmp.CheckState = CheckState.Checked;
        this.chkUseSnmp.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseSnmp.Margin = new Padding(0, 2, 10, 2);
        this.chkUseSnmp.Name = "chkUseSnmp";
        this.chkUseSnmp.TabIndex = 18;
        this.chkUseSnmp.Text = "SNMP";
        this.chkUseSnmp.UseVisualStyleBackColor = false;
        // 
        // chkUseSsdp
        // 
        this.chkUseSsdp.AutoSize = true;
        this.chkUseSsdp.Checked = true;
        this.chkUseSsdp.CheckState = CheckState.Checked;
        this.chkUseSsdp.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseSsdp.Margin = new Padding(0, 2, 10, 2);
        this.chkUseSsdp.Name = "chkUseSsdp";
        this.chkUseSsdp.TabIndex = 19;
        this.chkUseSsdp.Text = "SSDP";
        this.chkUseSsdp.UseVisualStyleBackColor = false;
        // 
        // chkUseWsDiscovery
        // 
        this.chkUseWsDiscovery.AutoSize = true;
        this.chkUseWsDiscovery.Checked = true;
        this.chkUseWsDiscovery.CheckState = CheckState.Checked;
        this.chkUseWsDiscovery.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseWsDiscovery.Margin = new Padding(0, 2, 10, 2);
        this.chkUseWsDiscovery.Name = "chkUseWsDiscovery";
        this.chkUseWsDiscovery.TabIndex = 20;
        this.chkUseWsDiscovery.Text = "WS-Discovery";
        this.chkUseWsDiscovery.UseVisualStyleBackColor = false;
        // 
        // chkUseHttpInspection
        // 
        this.chkUseHttpInspection.AutoSize = true;
        this.chkUseHttpInspection.Checked = true;
        this.chkUseHttpInspection.CheckState = CheckState.Checked;
        this.chkUseHttpInspection.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseHttpInspection.Margin = new Padding(0, 2, 10, 2);
        this.chkUseHttpInspection.Name = "chkUseHttpInspection";
        this.chkUseHttpInspection.TabIndex = 21;
        this.chkUseHttpInspection.Text = "HTTP Inspection";
        this.chkUseHttpInspection.UseVisualStyleBackColor = false;
        // 
        // chkUseTlsCertificateInspection
        // 
        this.chkUseTlsCertificateInspection.AutoSize = true;
        this.chkUseTlsCertificateInspection.Checked = true;
        this.chkUseTlsCertificateInspection.CheckState = CheckState.Checked;
        this.chkUseTlsCertificateInspection.ForeColor = Color.FromArgb(75, 85, 99);
        this.chkUseTlsCertificateInspection.Margin = new Padding(0, 2, 10, 2);
        this.chkUseTlsCertificateInspection.Name = "chkUseTlsCertificateInspection";
        this.chkUseTlsCertificateInspection.TabIndex = 22;
        this.chkUseTlsCertificateInspection.Text = "TLS Certificate";
        this.chkUseTlsCertificateInspection.UseVisualStyleBackColor = false;
        //
        // chkRandomizeOrder
        //
        this.chkRandomizeOrder.AutoSize = true;
        this.chkRandomizeOrder.Checked = true;
        this.chkRandomizeOrder.CheckState = CheckState.Checked;
        this.chkRandomizeOrder.Margin = new Padding(0, 3, 0, 2);
        this.chkRandomizeOrder.Name = "chkRandomizeOrder";
        this.chkRandomizeOrder.Text = "Randomize order";
        this.chkRandomizeOrder.UseVisualStyleBackColor = false;
        //
        // chkSynScan
        //
        this.chkSynScan.AutoSize = true;
        this.chkSynScan.Margin = new Padding(0, 3, 0, 2);
        this.chkSynScan.Name = "chkSynScan";
        this.chkSynScan.Text = "Raw SYN (Administrator)";
        this.chkSynScan.UseVisualStyleBackColor = false;
        //
        // lblGlobalRate
        //
        this.lblGlobalRate.AutoSize = true;
        this.lblGlobalRate.Anchor = AnchorStyles.Left;
        this.lblGlobalRate.Margin = new Padding(0, 0, 4, 0);
        this.lblGlobalRate.Name = "lblGlobalRate";
        this.lblGlobalRate.Text = "Global probes/sec";
        //
        // nudGlobalRate
        //
        this.nudGlobalRate.Maximum = new decimal(new int[] { 20000, 0, 0, 0 });
        this.nudGlobalRate.Minimum = new decimal(new int[] { 10, 0, 0, 0 });
        this.nudGlobalRate.Anchor = AnchorStyles.Left;
        this.nudGlobalRate.Margin = new Padding(0, 2, 0, 2);
        this.nudGlobalRate.Name = "nudGlobalRate";
        this.nudGlobalRate.Value = new decimal(new int[] { 4000, 0, 0, 0 });
        this.nudGlobalRate.Width = 60;
        //
        // lblPer24Rate
        //
        this.lblPer24Rate.AutoSize = true;
        this.lblPer24Rate.Anchor = AnchorStyles.Left;
        this.lblPer24Rate.Margin = new Padding(10, 0, 4, 0);
        this.lblPer24Rate.Name = "lblPer24Rate";
        this.lblPer24Rate.Text = "Per /24 probes/sec";
        //
        // nudPer24Rate
        //
        this.nudPer24Rate.Maximum = new decimal(new int[] { 20000, 0, 0, 0 });
        this.nudPer24Rate.Minimum = new decimal(new int[] { 5, 0, 0, 0 });
        this.nudPer24Rate.Anchor = AnchorStyles.Left;
        this.nudPer24Rate.Margin = new Padding(0, 2, 0, 2);
        this.nudPer24Rate.Name = "nudPer24Rate";
        this.nudPer24Rate.Value = new decimal(new int[] { 800, 0, 0, 0 });
        this.nudPer24Rate.Width = 60;
        //
        // lblInFlight
        //
        this.lblInFlight.AutoSize = true;
        this.lblInFlight.Anchor = AnchorStyles.Left;
        this.lblInFlight.Margin = new Padding(0, 0, 4, 0);
        this.lblInFlight.Name = "lblInFlight";
        this.lblInFlight.Text = "In-flight hosts";
        //
        // nudInFlight
        //
        this.nudInFlight.Maximum = new decimal(new int[] { 256, 0, 0, 0 });
        this.nudInFlight.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this.nudInFlight.Anchor = AnchorStyles.Left;
        this.nudInFlight.Margin = new Padding(0, 2, 0, 2);
        this.nudInFlight.Name = "nudInFlight";
        this.nudInFlight.Value = new decimal(new int[] { 64, 0, 0, 0 });
        this.nudInFlight.Width = 60;
        //
        // lblRetries
        //
        this.lblRetries.AutoSize = true;
        this.lblRetries.Anchor = AnchorStyles.Left;
        this.lblRetries.Margin = new Padding(10, 0, 4, 0);
        this.lblRetries.Name = "lblRetries";
        this.lblRetries.Text = "Timeout retries";
        //
        // nudRetries
        //
        this.nudRetries.Maximum = new decimal(new int[] { 3, 0, 0, 0 });
        this.nudRetries.Anchor = AnchorStyles.Left;
        this.nudRetries.Margin = new Padding(0, 2, 0, 2);
        this.nudRetries.Name = "nudRetries";
        this.nudRetries.Value = new decimal(new int[] { 1, 0, 0, 0 });
        this.nudRetries.Width = 60;
        //
        // lblShardCount
        //
        this.lblShardCount.AutoSize = true;
        this.lblShardCount.Anchor = AnchorStyles.Left;
        this.lblShardCount.Margin = new Padding(0, 0, 4, 0);
        this.lblShardCount.Name = "lblShardCount";
        this.lblShardCount.Text = "Shards";
        //
        // nudShardCount
        //
        this.nudShardCount.Maximum = new decimal(new int[] { 64, 0, 0, 0 });
        this.nudShardCount.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        this.nudShardCount.Anchor = AnchorStyles.Left;
        this.nudShardCount.Margin = new Padding(0, 2, 0, 2);
        this.nudShardCount.Name = "nudShardCount";
        this.nudShardCount.Value = new decimal(new int[] { 1, 0, 0, 0 });
        this.nudShardCount.Width = 46;
        this.nudShardCount.ValueChanged += this.nudShardCount_ValueChanged;
        //
        // lblShardIndex
        //
        this.lblShardIndex.AutoSize = true;
        this.lblShardIndex.Anchor = AnchorStyles.Left;
        this.lblShardIndex.Margin = new Padding(0, 0, 4, 0);
        this.lblShardIndex.Name = "lblShardIndex";
        this.lblShardIndex.Text = "Shard index";
        //
        // nudShardIndex
        //
        this.nudShardIndex.Maximum = new decimal(new int[] { 0, 0, 0, 0 });
        this.nudShardIndex.Anchor = AnchorStyles.Left;
        this.nudShardIndex.Margin = new Padding(0, 2, 0, 2);
        this.nudShardIndex.Name = "nudShardIndex";
        this.nudShardIndex.Width = 46;
        //
        // lblSeed
        //
        this.lblSeed.AutoSize = true;
        this.lblSeed.Anchor = AnchorStyles.Left;
        this.lblSeed.Margin = new Padding(10, 0, 4, 0);
        this.lblSeed.Name = "lblSeed";
        this.lblSeed.Text = "Seed (0 = auto)";
        //
        // nudSeed
        //
        this.nudSeed.Maximum = new decimal(new int[] { 2000000000, 0, 0, 0 });
        this.nudSeed.Anchor = AnchorStyles.Left;
        this.nudSeed.Margin = new Padding(0, 2, 0, 2);
        this.nudSeed.Name = "nudSeed";
        this.nudSeed.Width = 64;
        //
        // lblAdditionalTargets
        //
        this.lblAdditionalTargets.AutoSize = true;
        this.lblAdditionalTargets.Anchor = AnchorStyles.Left;
        this.lblAdditionalTargets.Margin = new Padding(0, 0, 4, 0);
        this.lblAdditionalTargets.Name = "lblAdditionalTargets";
        this.lblAdditionalTargets.Text = "Also include";
        //
        // txtAdditionalTargets
        //
        this.txtAdditionalTargets.BorderStyle = BorderStyle.FixedSingle;
        this.txtAdditionalTargets.Anchor = AnchorStyles.Left;
        this.txtAdditionalTargets.Margin = new Padding(0, 2, 0, 2);
        this.txtAdditionalTargets.Name = "txtAdditionalTargets";
        this.txtAdditionalTargets.Width = 150;
        //
        // lblExclusions
        //
        this.lblExclusions.AutoSize = true;
        this.lblExclusions.Anchor = AnchorStyles.Left;
        this.lblExclusions.Margin = new Padding(0, 0, 4, 0);
        this.lblExclusions.Name = "lblExclusions";
        this.lblExclusions.Text = "Exclude";
        //
        // txtExclusions
        //
        this.txtExclusions.BorderStyle = BorderStyle.FixedSingle;
        this.txtExclusions.Anchor = AnchorStyles.Left;
        this.txtExclusions.Margin = new Padding(0, 2, 0, 2);
        this.txtExclusions.Name = "txtExclusions";
        this.txtExclusions.Width = 150;
        //
        // layoutStatus
        // 
        this.layoutStatus.AutoSize = true;
        this.layoutStatus.BackColor = Color.FromArgb(248, 250, 252);
        this.layoutStatus.ColumnCount = 1;
        this.layoutStatus.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutStatus.Controls.Add(this.prgScanProgress, 0, 0);
        this.layoutStatus.Controls.Add(this.lblStatus, 0, 1);
        this.layoutStatus.Controls.Add(this.lblCounts, 0, 2);
        this.layoutStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        this.layoutStatus.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutStatus.Dock = DockStyle.None;
        this.layoutStatus.Margin = new Padding(0, 0, 0, 8);
        this.layoutStatus.Name = "layoutStatus";
        this.layoutStatus.Padding = new Padding(14, 4, 14, 4);
        this.layoutStatus.RowCount = 3;
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutStatus.TabIndex = 2;
        // 
        // prgScanProgress
        // 
        this.prgScanProgress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        this.prgScanProgress.Dock = DockStyle.None;
        this.prgScanProgress.ForeColor = Color.FromArgb(96, 165, 250);
        this.prgScanProgress.Margin = new Padding(0, 2, 0, 2);
        this.prgScanProgress.Name = "prgScanProgress";
        this.prgScanProgress.Size = new Size(100, 8);
        this.prgScanProgress.Style = ProgressBarStyle.Continuous;
        this.prgScanProgress.TabIndex = 9;
        // 
        // lblStatus
        // 
        this.lblStatus.AutoEllipsis = true;
        this.lblStatus.AutoSize = true;
        this.lblStatus.Dock = DockStyle.Top;
        this.lblStatus.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblStatus.ForeColor = Color.FromArgb(17, 24, 39);
        this.lblStatus.Margin = new Padding(3, 4, 3, 4);
        this.lblStatus.Name = "lblStatus";
        this.lblStatus.Padding = new Padding(0, 2, 0, 2);
        this.lblStatus.Text = "Ready.";
        // 
        // lblCounts
        // 
        this.lblCounts.AutoEllipsis = true;
        this.lblCounts.AutoSize = true;
        this.lblCounts.Dock = DockStyle.Top;
        this.lblCounts.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblCounts.ForeColor = Color.FromArgb(75, 85, 99);
        this.lblCounts.Name = "lblCounts";
        this.lblCounts.Padding = new Padding(0, 0, 0, 2);
        this.lblCounts.Text = "Online: 0 | Total: 0 | Visible: 0";
        // 
        // splitResults
        // 
        this.splitResults.Dock = DockStyle.Fill;
        this.splitResults.FixedPanel = FixedPanel.Panel2;
        this.splitResults.Location = new Point(3, 135);
        this.splitResults.Margin = new Padding(0);
        this.splitResults.Name = "splitResults";
        this.splitResults.Orientation = Orientation.Horizontal;
        this.splitResults.Panel1MinSize = 100;
        //
        // splitResults.Panel1
        //
        this.splitResults.Panel1.Controls.Add(this.dgvScanResults);
        //
        // splitResults.Panel2
        //
        this.splitResults.Panel2.Controls.Add(this.layoutLog);
        this.splitResults.Panel2MinSize = 40;
        this.splitResults.Size = new Size(100, 200);
        this.splitResults.SplitterDistance = 100;
        this.splitResults.TabIndex = 3;
        // 
        // dgvScanResults
        // 
        this.dgvScanResults.AllowUserToAddRows = false;
        this.dgvScanResults.AllowUserToDeleteRows = false;
        this.dgvScanResults.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
        this.dgvScanResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
        this.dgvScanResults.BackgroundColor = Color.White;
        this.dgvScanResults.BorderStyle = BorderStyle.None;
        this.dgvScanResults.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        this.dgvScanResults.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        this.dgvScanResults.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(147, 197, 253);
        this.dgvScanResults.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.dgvScanResults.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(30, 64, 175);
        this.dgvScanResults.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(147, 197, 253);
        this.dgvScanResults.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 64, 175);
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
            new DataGridViewTextBoxColumn { HeaderText = "Notes", Name = "colNotes", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Scan ID", Name = "colScanId", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Scan Started At", Name = "colScanStartedAt", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Scanner Host Name", Name = "colScannerHostName", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Scanner IP Address", Name = "colScannerIpAddress", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Subnet CIDR", Name = "colSubnetCidr", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Probe Profile", Name = "colProbeProfile", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "ICMP RTT ms", Name = "colIcmpRoundTripMs", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "TTL", Name = "colTtl", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Open Port Count", Name = "colOpenPortCount", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Closed Port Count", Name = "colClosedPortCount", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Filtered Port Count", Name = "colFilteredPortCount", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Open Ports Summary", Name = "colOpenPortsSummary", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Service Summary", Name = "colServiceSummary", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Detection Methods", Name = "colDetectionMethods", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Identity Confidence", Name = "colIdentityConfidence", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Manufacturer Confidence", Name = "colManufacturerConfidence", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Device Type Confidence", Name = "colDeviceTypeConfidence", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "HTTP Title", Name = "colHttpTitle", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "HTTP Server Header", Name = "colHttpServerHeader", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "SSH Banner", Name = "colSshBanner", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "SNMP sysName", Name = "colSnmpSysName", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "SNMP sysDescr", Name = "colSnmpSysDescr", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "SNMP sysObjectId", Name = "colSnmpSysObjectId", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Risk Level", Name = "colRiskLevel", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Risk Score", Name = "colRiskScore", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Security Findings", Name = "colSecurityFindings", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Uses Insecure HTTP", Name = "colUsesInsecureHttp", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has RDP Open", Name = "colHasRdpOpen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has SMB Open", Name = "colHasSmbOpen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has Telnet Open", Name = "colHasTelnetOpen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has FTP Open", Name = "colHasFtpOpen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has SNMP Open", Name = "colHasSnmpOpen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Has Unknown Open Ports", Name = "colHasUnknownOpenPorts", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "First Seen", Name = "colFirstSeen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Last Seen", Name = "colLastSeen", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Seen Count", Name = "colSeenCount", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Is New Device", Name = "colIsNewDevice", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Was Online Last Scan", Name = "colWasOnlineLastScan", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic },
            new DataGridViewTextBoxColumn { HeaderText = "Status Changed", Name = "colStatusChanged", ReadOnly = true, SortMode = DataGridViewColumnSortMode.Automatic }
        });
        this.dgvScanResults.Dock = DockStyle.Fill;
        this.dgvScanResults.DefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        this.dgvScanResults.DefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.dgvScanResults.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
        this.dgvScanResults.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
        this.dgvScanResults.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 64, 175);
        this.dgvScanResults.EnableHeadersVisualStyles = false;
        this.dgvScanResults.GridColor = Color.FromArgb(229, 231, 235);
        this.dgvScanResults.MultiSelect = false;
        this.dgvScanResults.Name = "dgvScanResults";
        this.dgvScanResults.ReadOnly = true;
        this.dgvScanResults.RowHeadersVisible = false;
        this.dgvScanResults.RowTemplate.Height = 24;
        this.dgvScanResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        this.dgvScanResults.TabIndex = 10;
        this.dgvScanResults.CellClick += this.dgvScanResults_CellClick;
        this.dgvScanResults.Sorted += this.dgvScanResults_Sorted;
        // 
        // lstDisplayProgress
        // 
        this.lstDisplayProgress.Dock = DockStyle.Fill;
        this.lstDisplayProgress.BackColor = Color.FromArgb(241, 245, 249);
        this.lstDisplayProgress.BorderStyle = BorderStyle.None;
        this.lstDisplayProgress.Font = new Font("Cascadia Mono", 8F, FontStyle.Regular, GraphicsUnit.Point);
        this.lstDisplayProgress.ForeColor = Color.FromArgb(51, 65, 85);
        this.lstDisplayProgress.FormattingEnabled = true;
        this.lstDisplayProgress.HorizontalScrollbar = true;
        // Integral height is off so the strip can be exactly three lines tall.
        this.lstDisplayProgress.IntegralHeight = false;
        this.lstDisplayProgress.Margin = new Padding(0);
        this.lstDisplayProgress.Name = "lstDisplayProgress";
        this.lstDisplayProgress.TabIndex = 11;
        //
        // layoutLog
        // The three-line activity log fills the width; Open Log File sits at its right end.
        //
        this.layoutLog.BackColor = Color.FromArgb(241, 245, 249);
        this.layoutLog.ColumnCount = 2;
        this.layoutLog.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutLog.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutLog.Controls.Add(this.lstDisplayProgress, 0, 0);
        this.layoutLog.Controls.Add(this.cmdOpenLogFile, 1, 0);
        this.layoutLog.Dock = DockStyle.Fill;
        this.layoutLog.Margin = new Padding(0);
        this.layoutLog.Name = "layoutLog";
        this.layoutLog.RowCount = 1;
        this.layoutLog.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        //
        // cmdOpenLogFile
        //
        this.cmdOpenLogFile.Anchor = AnchorStyles.Right;
        this.cmdOpenLogFile.BackColor = Color.White;
        this.cmdOpenLogFile.FlatAppearance.BorderColor = Color.FromArgb(191, 219, 254);
        this.cmdOpenLogFile.FlatStyle = FlatStyle.Flat;
        this.cmdOpenLogFile.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdOpenLogFile.ForeColor = Color.FromArgb(31, 41, 55);
        this.cmdOpenLogFile.Margin = new Padding(8, 0, 6, 0);
        this.cmdOpenLogFile.Name = "cmdOpenLogFile";
        this.cmdOpenLogFile.Size = new Size(110, 28);
        this.cmdOpenLogFile.TabIndex = 28;
        this.cmdOpenLogFile.Text = "Open Log File";
        this.cmdOpenLogFile.UseVisualStyleBackColor = false;
        this.cmdOpenLogFile.Click += this.cmdOpenLogFile_Click;
        //
        // tabHelp
        // Soft slate page behind two rows of cards: the product header, then contents and reading pane.
        //
        this.tabHelp.AutoScroll = false;
        this.tabHelp.BackColor = Color.FromArgb(241, 245, 249);
        this.tabHelp.Controls.Add(this.layoutHelp);
        this.tabHelp.Name = "tabHelp";
        this.tabHelp.Padding = new Padding(20, 18, 20, 18);
        this.tabHelp.Text = "Help";
        this.tabHelp.UseVisualStyleBackColor = false;
        //
        // layoutHelp
        //
        this.layoutHelp.BackColor = Color.FromArgb(241, 245, 249);
        this.layoutHelp.ColumnCount = 1;
        this.layoutHelp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutHelp.Controls.Add(this.cardHelpHeader, 0, 0);
        this.layoutHelp.Controls.Add(this.layoutHelpBody, 0, 1);
        this.layoutHelp.Dock = DockStyle.Fill;
        this.layoutHelp.Margin = new Padding(0);
        this.layoutHelp.Name = "layoutHelp";
        this.layoutHelp.RowCount = 2;
        this.layoutHelp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHelp.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutHelp.TabIndex = 0;
        //
        // cardHelpHeader
        //
        this.cardHelpHeader.AutoSize = true;
        this.cardHelpHeader.BackColor = Color.FromArgb(241, 245, 249);
        this.cardHelpHeader.Controls.Add(this.layoutHelpHeader);
        this.cardHelpHeader.Dock = DockStyle.Fill;
        this.cardHelpHeader.Margin = new Padding(0, 0, 0, 16);
        this.cardHelpHeader.Name = "cardHelpHeader";
        this.cardHelpHeader.Padding = new Padding(24, 18, 24, 21);
        //
        // layoutHelpHeader
        // Logo on the left, product text in the middle, Save button on the right.
        //
        this.layoutHelpHeader.AutoSize = true;
        this.layoutHelpHeader.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutHelpHeader.BackColor = Color.White;
        this.layoutHelpHeader.ColumnCount = 3;
        this.layoutHelpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 176F));
        this.layoutHelpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutHelpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutHelpHeader.Controls.Add(this.picCompanyLogo, 0, 0);
        this.layoutHelpHeader.Controls.Add(this.lblHelpProduct, 1, 0);
        this.layoutHelpHeader.Controls.Add(this.lblHelpCompanyVersion, 1, 1);
        this.layoutHelpHeader.Controls.Add(this.lblHelpDescription, 1, 2);
        this.layoutHelpHeader.Controls.Add(this.lnkCompanyWebsite, 1, 3);
        this.layoutHelpHeader.Controls.Add(this.cmdSaveUserGuide, 2, 0);
        this.layoutHelpHeader.Dock = DockStyle.Fill;
        this.layoutHelpHeader.Margin = new Padding(0);
        this.layoutHelpHeader.Name = "layoutHelpHeader";
        this.layoutHelpHeader.RowCount = 4;
        this.layoutHelpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHelpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHelpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHelpHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutHelpHeader.SetRowSpan(this.picCompanyLogo, 4);
        this.layoutHelpHeader.SetRowSpan(this.cmdSaveUserGuide, 4);
        //
        // picCompanyLogo
        //
        this.picCompanyLogo.Anchor = AnchorStyles.Left;
        this.picCompanyLogo.BackColor = Color.White;
        this.picCompanyLogo.Margin = new Padding(0, 0, 16, 0);
        this.picCompanyLogo.Name = "picCompanyLogo";
        this.picCompanyLogo.Size = new Size(156, 72);
        this.picCompanyLogo.SizeMode = PictureBoxSizeMode.Zoom;
        this.picCompanyLogo.TabIndex = 0;
        this.picCompanyLogo.TabStop = false;
        //
        // lblHelpProduct
        //
        this.lblHelpProduct.AutoSize = true;
        this.lblHelpProduct.Dock = DockStyle.Fill;
        this.lblHelpProduct.Font = new Font("Georgia", 20F, FontStyle.Bold, GraphicsUnit.Point);
        this.lblHelpProduct.ForeColor = Color.FromArgb(15, 23, 42);
        this.lblHelpProduct.Margin = new Padding(0, 0, 0, 2);
        this.lblHelpProduct.Name = "lblHelpProduct";
        this.lblHelpProduct.Text = "NetScan";
        //
        // lblHelpCompanyVersion
        //
        this.lblHelpCompanyVersion.AutoSize = true;
        this.lblHelpCompanyVersion.Dock = DockStyle.Fill;
        this.lblHelpCompanyVersion.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblHelpCompanyVersion.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblHelpCompanyVersion.Margin = new Padding(0, 0, 0, 8);
        this.lblHelpCompanyVersion.Name = "lblHelpCompanyVersion";
        this.lblHelpCompanyVersion.Text = "Mastermind Corp  •  Version 2.1.04";
        //
        // lblHelpDescription
        // AutoSize inside a percent column wraps to the column width instead of running off the card.
        //
        this.lblHelpDescription.AutoSize = true;
        this.lblHelpDescription.Dock = DockStyle.Fill;
        this.lblHelpDescription.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblHelpDescription.ForeColor = Color.FromArgb(71, 85, 105);
        this.lblHelpDescription.Margin = new Padding(0, 0, 16, 6);
        this.lblHelpDescription.Name = "lblHelpDescription";
        this.lblHelpDescription.Text = "NetScan is a network discovery and asset-audit product from Mastermind Corp.";
        //
        // lnkCompanyWebsite
        //
        this.lnkCompanyWebsite.ActiveLinkColor = Color.FromArgb(30, 64, 175);
        this.lnkCompanyWebsite.AutoSize = true;
        this.lnkCompanyWebsite.Dock = DockStyle.Fill;
        this.lnkCompanyWebsite.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
        this.lnkCompanyWebsite.LinkBehavior = LinkBehavior.HoverUnderline;
        this.lnkCompanyWebsite.LinkColor = Color.FromArgb(37, 99, 235);
        this.lnkCompanyWebsite.Margin = new Padding(0);
        this.lnkCompanyWebsite.Name = "lnkCompanyWebsite";
        this.lnkCompanyWebsite.TabIndex = 1;
        this.lnkCompanyWebsite.TabStop = true;
        this.lnkCompanyWebsite.Text = "https://mastermindcorp.com/";
        this.lnkCompanyWebsite.LinkClicked += this.lnkCompanyWebsite_LinkClicked;
        //
        // cmdSaveUserGuide
        //
        this.cmdSaveUserGuide.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        this.cmdSaveUserGuide.AutoSize = true;
        this.cmdSaveUserGuide.BackColor = Color.FromArgb(37, 99, 235);
        this.cmdSaveUserGuide.Cursor = Cursors.Hand;
        this.cmdSaveUserGuide.FlatAppearance.BorderSize = 0;
        this.cmdSaveUserGuide.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        this.cmdSaveUserGuide.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
        this.cmdSaveUserGuide.FlatStyle = FlatStyle.Flat;
        this.cmdSaveUserGuide.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdSaveUserGuide.ForeColor = Color.White;
        this.cmdSaveUserGuide.Margin = new Padding(0, 4, 0, 0);
        this.cmdSaveUserGuide.Name = "cmdSaveUserGuide";
        this.cmdSaveUserGuide.Padding = new Padding(14, 6, 14, 6);
        this.cmdSaveUserGuide.TabIndex = 2;
        this.cmdSaveUserGuide.Text = "Download user guide (PDF)";
        this.cmdSaveUserGuide.UseVisualStyleBackColor = false;
        this.cmdSaveUserGuide.Click += this.cmdSaveUserGuide_Click;
        //
        // layoutHelpBody
        // Fixed-width contents card beside a reading card that takes the remaining width.
        //
        this.layoutHelpBody.BackColor = Color.FromArgb(241, 245, 249);
        this.layoutHelpBody.ColumnCount = 2;
        this.layoutHelpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 316F));
        this.layoutHelpBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutHelpBody.Controls.Add(this.cardGuideContents, 0, 0);
        this.layoutHelpBody.Controls.Add(this.cardGuideReader, 1, 0);
        this.layoutHelpBody.Dock = DockStyle.Fill;
        this.layoutHelpBody.Margin = new Padding(0);
        this.layoutHelpBody.Name = "layoutHelpBody";
        this.layoutHelpBody.RowCount = 1;
        this.layoutHelpBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        //
        // cardGuideContents
        //
        this.cardGuideContents.BackColor = Color.FromArgb(241, 245, 249);
        this.cardGuideContents.Controls.Add(this.layoutGuideContents);
        this.cardGuideContents.Dock = DockStyle.Fill;
        this.cardGuideContents.Margin = new Padding(0, 0, 16, 0);
        this.cardGuideContents.Name = "cardGuideContents";
        this.cardGuideContents.Padding = new Padding(12, 16, 12, 15);
        //
        // layoutGuideContents
        //
        this.layoutGuideContents.BackColor = Color.White;
        this.layoutGuideContents.ColumnCount = 1;
        this.layoutGuideContents.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutGuideContents.Controls.Add(this.lblGuideContentsTitle, 0, 0);
        this.layoutGuideContents.Controls.Add(this.treeGuide, 0, 1);
        this.layoutGuideContents.Dock = DockStyle.Fill;
        this.layoutGuideContents.Margin = new Padding(0);
        this.layoutGuideContents.Name = "layoutGuideContents";
        this.layoutGuideContents.RowCount = 2;
        this.layoutGuideContents.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutGuideContents.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        //
        // lblGuideContentsTitle
        //
        this.lblGuideContentsTitle.AutoSize = true;
        this.lblGuideContentsTitle.Dock = DockStyle.Fill;
        this.lblGuideContentsTitle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblGuideContentsTitle.ForeColor = Color.FromArgb(100, 116, 139);
        this.lblGuideContentsTitle.Margin = new Padding(12, 0, 0, 10);
        this.lblGuideContentsTitle.Name = "lblGuideContentsTitle";
        this.lblGuideContentsTitle.Text = "USER GUIDE  ·  CONTENTS";
        //
        // treeGuide
        //
        this.treeGuide.BackColor = Color.White;
        this.treeGuide.Cursor = Cursors.Hand;
        this.treeGuide.Dock = DockStyle.Fill;
        this.treeGuide.Margin = new Padding(0);
        this.treeGuide.Name = "treeGuide";
        this.treeGuide.TabIndex = 3;
        this.treeGuide.AfterSelect += this.treeGuide_AfterSelect;
        //
        // cardGuideReader
        //
        this.cardGuideReader.BackColor = Color.FromArgb(241, 245, 249);
        this.cardGuideReader.Controls.Add(this.layoutGuideReader);
        this.cardGuideReader.Dock = DockStyle.Fill;
        this.cardGuideReader.Margin = new Padding(0);
        this.cardGuideReader.Name = "cardGuideReader";
        this.cardGuideReader.Padding = new Padding(36, 26, 32, 21);
        //
        // layoutGuideReader
        //
        this.layoutGuideReader.BackColor = Color.White;
        this.layoutGuideReader.ColumnCount = 1;
        this.layoutGuideReader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        this.layoutGuideReader.Controls.Add(this.lblGuideSectionKicker, 0, 0);
        this.layoutGuideReader.Controls.Add(this.lblGuideSectionTitle, 0, 1);
        this.layoutGuideReader.Controls.Add(this.pnlGuideRule, 0, 2);
        this.layoutGuideReader.Controls.Add(this.rtbGuideBody, 0, 3);
        this.layoutGuideReader.Controls.Add(this.layoutGuideNav, 0, 4);
        this.layoutGuideReader.Dock = DockStyle.Fill;
        this.layoutGuideReader.Margin = new Padding(0);
        this.layoutGuideReader.Name = "layoutGuideReader";
        this.layoutGuideReader.RowCount = 5;
        this.layoutGuideReader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutGuideReader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutGuideReader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutGuideReader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        this.layoutGuideReader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        //
        // lblGuideSectionKicker
        //
        this.lblGuideSectionKicker.AutoSize = true;
        this.lblGuideSectionKicker.Dock = DockStyle.Fill;
        this.lblGuideSectionKicker.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.lblGuideSectionKicker.ForeColor = Color.FromArgb(37, 99, 235);
        this.lblGuideSectionKicker.Margin = new Padding(0, 0, 0, 4);
        this.lblGuideSectionKicker.Name = "lblGuideSectionKicker";
        this.lblGuideSectionKicker.Text = "NETSCAN USER GUIDE";
        //
        // lblGuideSectionTitle
        //
        this.lblGuideSectionTitle.AutoSize = true;
        this.lblGuideSectionTitle.Dock = DockStyle.Fill;
        this.lblGuideSectionTitle.Font = new Font("Georgia", 22F, FontStyle.Bold, GraphicsUnit.Point);
        this.lblGuideSectionTitle.ForeColor = Color.FromArgb(15, 23, 42);
        this.lblGuideSectionTitle.Margin = new Padding(0);
        this.lblGuideSectionTitle.Name = "lblGuideSectionTitle";
        this.lblGuideSectionTitle.Text = "How to run a scan";
        //
        // pnlGuideRule
        // Short accent bar under the title.
        //
        this.pnlGuideRule.BackColor = Color.FromArgb(37, 99, 235);
        this.pnlGuideRule.Margin = new Padding(0, 12, 0, 18);
        this.pnlGuideRule.Name = "pnlGuideRule";
        this.pnlGuideRule.Size = new Size(56, 4);
        //
        // rtbGuideBody
        //
        this.rtbGuideBody.BackColor = Color.White;
        this.rtbGuideBody.BorderStyle = BorderStyle.None;
        this.rtbGuideBody.DetectUrls = false;
        this.rtbGuideBody.Dock = DockStyle.Fill;
        this.rtbGuideBody.Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        this.rtbGuideBody.ForeColor = Color.FromArgb(51, 65, 85);
        this.rtbGuideBody.Margin = new Padding(0);
        this.rtbGuideBody.Name = "rtbGuideBody";
        this.rtbGuideBody.ReadOnly = true;
        this.rtbGuideBody.ScrollBars = RichTextBoxScrollBars.Vertical;
        this.rtbGuideBody.TabStop = false;
        //
        // layoutGuideNav
        //
        this.layoutGuideNav.AutoSize = true;
        this.layoutGuideNav.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutGuideNav.BackColor = Color.White;
        this.layoutGuideNav.Controls.Add(this.cmdGuidePrevious);
        this.layoutGuideNav.Controls.Add(this.cmdGuideNext);
        this.layoutGuideNav.Dock = DockStyle.Fill;
        this.layoutGuideNav.Margin = new Padding(0, 14, 0, 0);
        this.layoutGuideNav.Name = "layoutGuideNav";
        this.layoutGuideNav.WrapContents = false;
        //
        // cmdGuidePrevious
        //
        this.cmdGuidePrevious.AutoSize = true;
        this.cmdGuidePrevious.BackColor = Color.White;
        this.cmdGuidePrevious.Cursor = Cursors.Hand;
        this.cmdGuidePrevious.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.cmdGuidePrevious.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
        this.cmdGuidePrevious.FlatStyle = FlatStyle.Flat;
        this.cmdGuidePrevious.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdGuidePrevious.ForeColor = Color.FromArgb(51, 65, 85);
        this.cmdGuidePrevious.Margin = new Padding(0, 0, 10, 0);
        this.cmdGuidePrevious.Name = "cmdGuidePrevious";
        this.cmdGuidePrevious.Padding = new Padding(10, 4, 10, 4);
        this.cmdGuidePrevious.TabIndex = 4;
        this.cmdGuidePrevious.Text = "‹  Previous";
        this.cmdGuidePrevious.UseVisualStyleBackColor = false;
        this.cmdGuidePrevious.Click += this.cmdGuidePrevious_Click;
        //
        // cmdGuideNext
        //
        this.cmdGuideNext.AutoSize = true;
        this.cmdGuideNext.BackColor = Color.White;
        this.cmdGuideNext.Cursor = Cursors.Hand;
        this.cmdGuideNext.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        this.cmdGuideNext.FlatAppearance.MouseOverBackColor = Color.FromArgb(241, 245, 249);
        this.cmdGuideNext.FlatStyle = FlatStyle.Flat;
        this.cmdGuideNext.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        this.cmdGuideNext.ForeColor = Color.FromArgb(51, 65, 85);
        this.cmdGuideNext.Margin = new Padding(0);
        this.cmdGuideNext.Name = "cmdGuideNext";
        this.cmdGuideNext.Padding = new Padding(10, 4, 10, 4);
        this.cmdGuideNext.TabIndex = 5;
        this.cmdGuideNext.Text = "Next  ›";
        this.cmdGuideNext.UseVisualStyleBackColor = false;
        this.cmdGuideNext.Click += this.cmdGuideNext_Click;
        //
        // tmrLogSizeCheck
        // Checks the log file size once a minute. MainForm_Shown starts it.
        //
        this.tmrLogSizeCheck.Interval = 60000;
        this.tmrLogSizeCheck.Tick += this.tmrLogSizeCheck_Tick;
        // 
        // MainForm
        // 
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.BackColor = Color.FromArgb(239, 246, 255);
        this.ClientSize = new Size(1200, 760);
        this.Controls.Add(this.tabMain);
        this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.MinimumSize = new Size(1000, 650);
        this.Name = "MainForm";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Text = "NetScan 2.1.03 — Mastermind Corp";
        this.Load += this.MainForm_Load;
        this.Shown += this.MainForm_Shown;
        this.Resize += this.MainForm_Resize;
        this.FormClosing += this.MainForm_FormClosing;
        this.tabMain.ResumeLayout(false);
        this.tabScan.ResumeLayout(false);
        this.tabHelp.ResumeLayout(false);
        this.layoutHelp.ResumeLayout(false);
        this.layoutHelp.PerformLayout();
        this.layoutGuideNav.ResumeLayout(false);
        this.layoutGuideNav.PerformLayout();
        this.layoutGuideReader.ResumeLayout(false);
        this.layoutGuideReader.PerformLayout();
        this.cardGuideReader.ResumeLayout(false);
        this.layoutGuideContents.ResumeLayout(false);
        this.layoutGuideContents.PerformLayout();
        this.cardGuideContents.ResumeLayout(false);
        this.layoutHelpBody.ResumeLayout(false);
        this.layoutHelpHeader.ResumeLayout(false);
        this.layoutHelpHeader.PerformLayout();
        this.cardHelpHeader.ResumeLayout(false);
        this.cardHelpHeader.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)this.picCompanyLogo).EndInit();
        this.layoutHeader.ResumeLayout(false);
        this.layoutHeader.PerformLayout();
        this.pnlHeader.ResumeLayout(false);
        this.pnlHeader.PerformLayout();
        this.layoutMain.ResumeLayout(false);
        this.layoutMain.PerformLayout();
        this.layoutCard.ResumeLayout(false);
        this.layoutInputs.ResumeLayout(false);
        this.layoutInputs.PerformLayout();
        this.layoutScanButtons.ResumeLayout(false);
        this.layoutScanButtons.PerformLayout();
        this.layoutResultButtons.ResumeLayout(false);
        this.layoutResultButtons.PerformLayout();
        this.cardScanActions.ResumeLayout(false);
        this.cardResultActions.ResumeLayout(false);
        this.layoutActionCards.ResumeLayout(false);
        this.layoutTargetColumn.ResumeLayout(false);
        this.layoutLaneMode.ResumeLayout(false);
        this.layoutLaneMode.PerformLayout();
        this.layoutLaneSpeed.ResumeLayout(false);
        this.layoutLaneSpeed.PerformLayout();
        this.layoutLaneShards.ResumeLayout(false);
        this.layoutLaneShards.PerformLayout();
        this.layoutLaneTargets.ResumeLayout(false);
        this.layoutLaneTargets.PerformLayout();
        this.layoutDeepProbe.ResumeLayout(false);
        this.layoutDeepProbe.PerformLayout();
        this.layoutOutputFolder.ResumeLayout(false);
        this.layoutOutputFolder.PerformLayout();
        this.layoutScanTarget.ResumeLayout(false);
        this.layoutScanTarget.PerformLayout();
        this.cardScanTarget.ResumeLayout(false);
        this.cardMode.ResumeLayout(false);
        this.cardMode.PerformLayout();
        this.cardSpeed.ResumeLayout(false);
        this.cardSpeed.PerformLayout();
        this.cardShards.ResumeLayout(false);
        this.cardShards.PerformLayout();
        this.cardTargets.ResumeLayout(false);
        this.cardTargets.PerformLayout();
        this.cardIdentify.ResumeLayout(false);
        this.cardIdentify.PerformLayout();
        this.layoutScanOptions.ResumeLayout(false);
        this.layoutLog.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)this.nudGlobalRate).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudPer24Rate).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudInFlight).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudRetries).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudShardCount).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudShardIndex).EndInit();
        ((System.ComponentModel.ISupportInitialize)this.nudSeed).EndInit();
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
