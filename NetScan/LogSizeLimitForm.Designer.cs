namespace NetScan;

partial class LogSizeLimitForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    private TableLayoutPanel layoutDialog;
    private Label lblHeading;
    private Label lblMessage;
    private FlowLayoutPanel layoutDialogButtons;
    private Button cmdSaveCopy;
    private Button cmdDeleteLog;
    private Button cmdKeepLog;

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

    #region Windows Form Designer generated code

    /// <summary>
    /// Builds the dialog. The window is fixed-size and grows to fit its content: the message label
    /// wraps at a fixed maximum width, and the form auto-sizes around the table, so nothing can
    /// overlap at any DPI.
    /// </summary>
    private void InitializeComponent()
    {
        this.layoutDialog = new TableLayoutPanel();
        this.lblHeading = new Label();
        this.lblMessage = new Label();
        this.layoutDialogButtons = new FlowLayoutPanel();
        this.cmdSaveCopy = new Button();
        this.cmdDeleteLog = new Button();
        this.cmdKeepLog = new Button();
        this.layoutDialog.SuspendLayout();
        this.layoutDialogButtons.SuspendLayout();
        this.SuspendLayout();
        //
        // layoutDialog
        // Heading, message, then the buttons along the bottom.
        //
        this.layoutDialog.AutoSize = true;
        this.layoutDialog.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutDialog.ColumnCount = 1;
        this.layoutDialog.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        this.layoutDialog.Controls.Add(this.lblHeading, 0, 0);
        this.layoutDialog.Controls.Add(this.lblMessage, 0, 1);
        this.layoutDialog.Controls.Add(this.layoutDialogButtons, 0, 2);
        this.layoutDialog.Dock = DockStyle.Fill;
        this.layoutDialog.Location = new Point(0, 0);
        this.layoutDialog.Name = "layoutDialog";
        this.layoutDialog.Padding = new Padding(18, 16, 18, 14);
        this.layoutDialog.RowCount = 3;
        this.layoutDialog.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutDialog.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutDialog.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        this.layoutDialog.TabIndex = 0;
        //
        // lblHeading
        //
        this.lblHeading.AutoSize = true;
        this.lblHeading.Font = new Font("Georgia", 13F, FontStyle.Bold, GraphicsUnit.Point);
        this.lblHeading.ForeColor = Color.FromArgb(30, 64, 175);
        this.lblHeading.Margin = new Padding(0, 0, 0, 8);
        this.lblHeading.Name = "lblHeading";
        this.lblHeading.TabIndex = 0;
        this.lblHeading.Text = "The log file is full";
        //
        // lblMessage
        // MaximumSize width makes the long message wrap instead of widening the dialog.
        //
        this.lblMessage.AutoSize = true;
        this.lblMessage.MaximumSize = new Size(560, 0);
        this.lblMessage.Margin = new Padding(0, 0, 0, 14);
        this.lblMessage.Name = "lblMessage";
        this.lblMessage.TabIndex = 1;
        this.lblMessage.Text = "The NetScan log has reached its size limit.";
        //
        // layoutDialogButtons
        //
        this.layoutDialogButtons.Anchor = AnchorStyles.Right;
        this.layoutDialogButtons.AutoSize = true;
        this.layoutDialogButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.layoutDialogButtons.Controls.Add(this.cmdSaveCopy);
        this.layoutDialogButtons.Controls.Add(this.cmdDeleteLog);
        this.layoutDialogButtons.Controls.Add(this.cmdKeepLog);
        this.layoutDialogButtons.Margin = new Padding(0);
        this.layoutDialogButtons.Name = "layoutDialogButtons";
        this.layoutDialogButtons.TabIndex = 2;
        this.layoutDialogButtons.WrapContents = false;
        //
        // cmdSaveCopy
        //
        this.cmdSaveCopy.AutoSize = true;
        this.cmdSaveCopy.BackColor = Color.FromArgb(96, 165, 250);
        this.cmdSaveCopy.FlatAppearance.BorderSize = 0;
        this.cmdSaveCopy.FlatStyle = FlatStyle.Flat;
        this.cmdSaveCopy.ForeColor = Color.White;
        this.cmdSaveCopy.Margin = new Padding(0, 0, 8, 0);
        this.cmdSaveCopy.MinimumSize = new Size(0, 32);
        this.cmdSaveCopy.Name = "cmdSaveCopy";
        this.cmdSaveCopy.Padding = new Padding(10, 0, 10, 0);
        this.cmdSaveCopy.TabIndex = 0;
        this.cmdSaveCopy.Text = "Save a Copy, Then Start Fresh";
        this.cmdSaveCopy.UseVisualStyleBackColor = false;
        this.cmdSaveCopy.Click += this.cmdSaveCopy_Click;
        //
        // cmdDeleteLog
        //
        this.cmdDeleteLog.AutoSize = true;
        this.cmdDeleteLog.BackColor = Color.FromArgb(254, 226, 226);
        this.cmdDeleteLog.FlatAppearance.BorderColor = Color.FromArgb(248, 113, 113);
        this.cmdDeleteLog.FlatStyle = FlatStyle.Flat;
        this.cmdDeleteLog.ForeColor = Color.FromArgb(185, 28, 28);
        this.cmdDeleteLog.Margin = new Padding(0, 0, 8, 0);
        this.cmdDeleteLog.MinimumSize = new Size(0, 32);
        this.cmdDeleteLog.Name = "cmdDeleteLog";
        this.cmdDeleteLog.Padding = new Padding(10, 0, 10, 0);
        this.cmdDeleteLog.TabIndex = 1;
        this.cmdDeleteLog.Text = "Delete Everything and Start Fresh";
        this.cmdDeleteLog.UseVisualStyleBackColor = false;
        this.cmdDeleteLog.Click += this.cmdDeleteLog_Click;
        //
        // cmdKeepLog
        //
        this.cmdKeepLog.AutoSize = true;
        this.cmdKeepLog.BackColor = Color.White;
        this.cmdKeepLog.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
        this.cmdKeepLog.FlatStyle = FlatStyle.Flat;
        this.cmdKeepLog.ForeColor = Color.FromArgb(30, 64, 175);
        this.cmdKeepLog.Margin = new Padding(0);
        this.cmdKeepLog.MinimumSize = new Size(0, 32);
        this.cmdKeepLog.Name = "cmdKeepLog";
        this.cmdKeepLog.Padding = new Padding(10, 0, 10, 0);
        this.cmdKeepLog.TabIndex = 2;
        this.cmdKeepLog.Text = "Keep It for Now";
        this.cmdKeepLog.UseVisualStyleBackColor = false;
        this.cmdKeepLog.Click += this.cmdKeepLog_Click;
        //
        // LogSizeLimitForm
        // Escape and the window's X both mean "Keep It for Now", so the log is never changed by accident.
        //
        this.AcceptButton = this.cmdSaveCopy;
        this.AutoScaleDimensions = new SizeF(7F, 15F);
        this.AutoScaleMode = AutoScaleMode.Font;
        this.AutoSize = true;
        this.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        this.BackColor = Color.White;
        this.CancelButton = this.cmdKeepLog;
        this.ClientSize = new Size(600, 260);
        this.Controls.Add(this.layoutDialog);
        this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Name = "LogSizeLimitForm";
        this.ShowIcon = false;
        this.ShowInTaskbar = false;
        this.StartPosition = FormStartPosition.CenterParent;
        this.Text = "NetScan Log Size Limit";
        this.layoutDialogButtons.ResumeLayout(false);
        this.layoutDialogButtons.PerformLayout();
        this.layoutDialog.ResumeLayout(false);
        this.layoutDialog.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion
}
