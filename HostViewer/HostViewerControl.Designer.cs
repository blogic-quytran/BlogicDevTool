namespace BLogicDevTool.HostViewer;

partial class HostViewerControl
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _log?.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        tlpRoot = new TableLayoutPanel();
        tlpTop = new TableLayoutPanel();
        lblDatabase = new Label();
        cboDatabase = new ComboBox();
        lblKey = new Label();
        txtKey = new TextBox();
        btnFind = new Button();
        lblPaymentService = new Label();
        txtPaymentServiceUrl = new TextBox();
        btnRefreshDatabases = new Button();
        tlpMain = new TableLayoutPanel();
        lblMerchantHeader = new Label();
        lblCompareHeader = new Label();
        flpMerchantActions = new FlowLayoutPanel();
        btnCheck = new Button();
        lblType = new Label();
        cboType = new ComboBox();
        flpCompareActions = new FlowLayoutPanel();
        lblSources = new Label();
        dgvRows = new DataGridView();
        dgvCompare = new DataGridView();
        colField = new DataGridViewTextBoxColumn();
        colMerchant = new DataGridViewTextBoxColumn();
        colTerminal = new DataGridViewTextBoxColumn();
        colHost = new DataGridViewTextBoxColumn();
        colResult = new DataGridViewTextBoxColumn();
        lblLogHeader = new Label();
        rtbLog = new RichTextBox();
        tlpRoot.SuspendLayout();
        tlpTop.SuspendLayout();
        tlpMain.SuspendLayout();
        flpMerchantActions.SuspendLayout();
        flpCompareActions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvRows).BeginInit();
        ((System.ComponentModel.ISupportInitialize)dgvCompare).BeginInit();
        SuspendLayout();
        //
        // tlpRoot
        //
        tlpRoot.ColumnCount = 1;
        tlpRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpRoot.Controls.Add(tlpTop, 0, 0);
        tlpRoot.Controls.Add(tlpMain, 0, 1);
        tlpRoot.Controls.Add(lblLogHeader, 0, 2);
        tlpRoot.Controls.Add(rtbLog, 0, 3);
        tlpRoot.Dock = DockStyle.Fill;
        tlpRoot.Name = "tlpRoot";
        tlpRoot.Padding = new Padding(6);
        tlpRoot.RowCount = 4;
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
        tlpRoot.TabIndex = 0;
        //
        // tlpTop
        //
        tlpTop.ColumnCount = 6;
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100F));
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        tlpTop.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92F));
        tlpTop.Controls.Add(lblDatabase, 0, 0);
        tlpTop.Controls.Add(cboDatabase, 1, 0);
        tlpTop.Controls.Add(btnRefreshDatabases, 2, 0);
        tlpTop.Controls.Add(lblKey, 3, 0);
        tlpTop.Controls.Add(txtKey, 4, 0);
        tlpTop.Controls.Add(btnFind, 5, 0);
        tlpTop.Controls.Add(lblPaymentService, 0, 1);
        tlpTop.Controls.Add(txtPaymentServiceUrl, 1, 1);
        tlpTop.SetColumnSpan(txtPaymentServiceUrl, 5);
        tlpTop.Dock = DockStyle.Fill;
        tlpTop.Margin = new Padding(0);
        tlpTop.Name = "tlpTop";
        tlpTop.RowCount = 2;
        tlpTop.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        tlpTop.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        tlpTop.TabIndex = 0;
        //
        // lblDatabase
        //
        lblDatabase.Anchor = AnchorStyles.Left;
        lblDatabase.AutoSize = true;
        lblDatabase.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblDatabase.Name = "lblDatabase";
        lblDatabase.Text = "Merchant DB:";
        //
        // cboDatabase
        //
        cboDatabase.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cboDatabase.Font = new Font("Segoe UI", 9.5F);
        cboDatabase.Name = "cboDatabase";
        cboDatabase.TabIndex = 0;
        //
        // btnRefreshDatabases
        //
        btnRefreshDatabases.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        btnRefreshDatabases.Name = "btnRefreshDatabases";
        btnRefreshDatabases.Size = new Size(94, 28);
        btnRefreshDatabases.TabIndex = 1;
        btnRefreshDatabases.Text = "⟳ Refresh";
        btnRefreshDatabases.UseVisualStyleBackColor = true;
        //
        // lblKey
        //
        lblKey.Anchor = AnchorStyles.Right;
        lblKey.AutoSize = true;
        lblKey.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblKey.Name = "lblKey";
        lblKey.Text = "Search:";
        //
        // txtKey
        //
        txtKey.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtKey.Font = new Font("Segoe UI", 9.5F);
        txtKey.Name = "txtKey";
        txtKey.PlaceholderText = "RefNo / ticket # / invoice # / host txn ID / order ID";
        txtKey.TabIndex = 2;
        //
        // btnFind
        //
        btnFind.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        btnFind.BackColor = Color.FromArgb(0, 120, 212);
        btnFind.FlatAppearance.BorderSize = 0;
        btnFind.FlatStyle = FlatStyle.Flat;
        btnFind.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnFind.ForeColor = Color.White;
        btnFind.Name = "btnFind";
        btnFind.Size = new Size(86, 28);
        btnFind.TabIndex = 3;
        btnFind.Text = "Find";
        btnFind.UseVisualStyleBackColor = false;
        //
        // lblPaymentService
        //
        lblPaymentService.Anchor = AnchorStyles.Left;
        lblPaymentService.AutoSize = true;
        lblPaymentService.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblPaymentService.Name = "lblPaymentService";
        lblPaymentService.Text = "Payment Service:";
        //
        // txtPaymentServiceUrl
        //
        txtPaymentServiceUrl.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtPaymentServiceUrl.Font = new Font("Segoe UI", 9.5F);
        txtPaymentServiceUrl.Name = "txtPaymentServiceUrl";
        txtPaymentServiceUrl.TabIndex = 4;
        //
        // tlpMain
        //
        tlpMain.ColumnCount = 2;
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tlpMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tlpMain.Controls.Add(lblMerchantHeader, 0, 0);
        tlpMain.Controls.Add(lblCompareHeader, 1, 0);
        tlpMain.Controls.Add(flpMerchantActions, 0, 1);
        tlpMain.Controls.Add(flpCompareActions, 1, 1);
        tlpMain.Controls.Add(dgvRows, 0, 2);
        tlpMain.Controls.Add(dgvCompare, 1, 2);
        tlpMain.Dock = DockStyle.Fill;
        tlpMain.Margin = new Padding(0, 4, 0, 4);
        tlpMain.Name = "tlpMain";
        tlpMain.RowCount = 3;
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        tlpMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpMain.TabIndex = 1;
        //
        // lblMerchantHeader
        //
        lblMerchantHeader.Dock = DockStyle.Fill;
        lblMerchantHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblMerchantHeader.Name = "lblMerchantHeader";
        lblMerchantHeader.Text = "Merchant DB rows";
        lblMerchantHeader.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblCompareHeader
        //
        lblCompareHeader.Dock = DockStyle.Fill;
        lblCompareHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblCompareHeader.Name = "lblCompareHeader";
        lblCompareHeader.Text = "Compare: Merchant DB / Terminal / Host";
        lblCompareHeader.TextAlign = ContentAlignment.MiddleLeft;
        //
        // flpMerchantActions
        //
        flpMerchantActions.Controls.Add(btnCheck);
        flpMerchantActions.Controls.Add(lblType);
        flpMerchantActions.Controls.Add(cboType);
        flpMerchantActions.Dock = DockStyle.Fill;
        flpMerchantActions.Margin = new Padding(3, 0, 3, 0);
        flpMerchantActions.Name = "flpMerchantActions";
        flpMerchantActions.WrapContents = false;
        //
        // btnCheck
        //
        btnCheck.BackColor = Color.FromArgb(0, 140, 110);
        btnCheck.FlatAppearance.BorderSize = 0;
        btnCheck.FlatStyle = FlatStyle.Flat;
        btnCheck.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnCheck.ForeColor = Color.White;
        btnCheck.Name = "btnCheck";
        btnCheck.Size = new Size(190, 30);
        btnCheck.TabIndex = 5;
        btnCheck.Text = "Check terminal / host";
        btnCheck.UseVisualStyleBackColor = false;
        //
        // lblType
        //
        lblType.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblType.Margin = new Padding(12, 0, 3, 0);
        lblType.Name = "lblType";
        lblType.Size = new Size(40, 30);
        lblType.Text = "Type:";
        lblType.TextAlign = ContentAlignment.MiddleLeft;
        //
        // cboType
        //
        cboType.DropDownStyle = ComboBoxStyle.DropDownList;
        cboType.Font = new Font("Segoe UI", 9.5F);
        cboType.Items.AddRange(new object[] { "Auto", "PAX", "Sunmi" });
        cboType.Margin = new Padding(3, 4, 3, 3);
        cboType.Name = "cboType";
        cboType.Size = new Size(90, 25);
        cboType.TabIndex = 6;
        //
        // flpCompareActions
        //
        flpCompareActions.Controls.Add(lblSources);
        flpCompareActions.Dock = DockStyle.Fill;
        flpCompareActions.Margin = new Padding(3, 0, 3, 0);
        flpCompareActions.Name = "flpCompareActions";
        flpCompareActions.WrapContents = false;
        //
        // lblSources
        //
        lblSources.AutoEllipsis = true;
        lblSources.Font = new Font("Segoe UI", 9F);
        lblSources.ForeColor = Color.DimGray;
        lblSources.Name = "lblSources";
        lblSources.Size = new Size(460, 30);
        lblSources.Text = "Select a row, then Check. Red = values differ, grey = source has no value.";
        lblSources.TextAlign = ContentAlignment.MiddleLeft;
        //
        // dgvRows
        //
        dgvRows.AllowUserToAddRows = false;
        dgvRows.AllowUserToDeleteRows = false;
        dgvRows.BackgroundColor = Color.White;
        dgvRows.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvRows.Dock = DockStyle.Fill;
        dgvRows.MultiSelect = false;
        dgvRows.Name = "dgvRows";
        dgvRows.ReadOnly = true;
        dgvRows.RowHeadersVisible = false;
        dgvRows.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvRows.TabIndex = 7;
        //
        // dgvCompare
        //
        dgvCompare.AllowUserToAddRows = false;
        dgvCompare.AllowUserToDeleteRows = false;
        dgvCompare.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvCompare.BackgroundColor = Color.White;
        dgvCompare.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvCompare.Columns.AddRange(new DataGridViewColumn[] { colField, colMerchant, colTerminal, colHost, colResult });
        dgvCompare.Dock = DockStyle.Fill;
        dgvCompare.Name = "dgvCompare";
        dgvCompare.ReadOnly = true;
        dgvCompare.RowHeadersVisible = false;
        dgvCompare.SelectionMode = DataGridViewSelectionMode.CellSelect;
        dgvCompare.TabIndex = 8;
        //
        // colField
        //
        colField.FillWeight = 22F;
        colField.HeaderText = "Field";
        colField.Name = "colField";
        colField.SortMode = DataGridViewColumnSortMode.NotSortable;
        //
        // colMerchant
        //
        colMerchant.FillWeight = 30F;
        colMerchant.HeaderText = "Merchant DB";
        colMerchant.Name = "colMerchant";
        colMerchant.SortMode = DataGridViewColumnSortMode.NotSortable;
        //
        // colTerminal
        //
        colTerminal.FillWeight = 30F;
        colTerminal.HeaderText = "Terminal (PAX memory)";
        colTerminal.Name = "colTerminal";
        colTerminal.SortMode = DataGridViewColumnSortMode.NotSortable;
        //
        // colHost
        //
        colHost.FillWeight = 30F;
        colHost.HeaderText = "Host";
        colHost.Name = "colHost";
        colHost.SortMode = DataGridViewColumnSortMode.NotSortable;
        //
        // colResult
        //
        colResult.FillWeight = 10F;
        colResult.HeaderText = "OK";
        colResult.Name = "colResult";
        colResult.SortMode = DataGridViewColumnSortMode.NotSortable;
        //
        // lblLogHeader
        //
        lblLogHeader.Dock = DockStyle.Fill;
        lblLogHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblLogHeader.Name = "lblLogHeader";
        lblLogHeader.Text = "Log";
        lblLogHeader.TextAlign = ContentAlignment.BottomLeft;
        //
        // rtbLog
        //
        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderStyle = BorderStyle.None;
        rtbLog.Dock = DockStyle.Fill;
        rtbLog.Font = new Font("Consolas", 9F);
        rtbLog.ForeColor = Color.Gainsboro;
        rtbLog.Name = "rtbLog";
        rtbLog.ReadOnly = true;
        rtbLog.TabIndex = 9;
        rtbLog.Text = "";
        //
        // HostViewerControl
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        BackColor = Color.FromArgb(240, 240, 240);
        Controls.Add(tlpRoot);
        Name = "HostViewerControl";
        Size = new Size(1015, 684);
        tlpRoot.ResumeLayout(false);
        tlpTop.ResumeLayout(false);
        tlpTop.PerformLayout();
        tlpMain.ResumeLayout(false);
        flpMerchantActions.ResumeLayout(false);
        flpCompareActions.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)dgvRows).EndInit();
        ((System.ComponentModel.ISupportInitialize)dgvCompare).EndInit();
        ResumeLayout(false);
    }

    private TableLayoutPanel tlpRoot;
    private TableLayoutPanel tlpTop;
    private Label lblDatabase;
    private ComboBox cboDatabase;
    private Button btnRefreshDatabases;
    private Label lblKey;
    private TextBox txtKey;
    private Button btnFind;
    private Label lblPaymentService;
    private TextBox txtPaymentServiceUrl;
    private TableLayoutPanel tlpMain;
    private Label lblMerchantHeader;
    private Label lblCompareHeader;
    private FlowLayoutPanel flpMerchantActions;
    private Button btnCheck;
    private Label lblType;
    private ComboBox cboType;
    private FlowLayoutPanel flpCompareActions;
    private Label lblSources;
    private DataGridView dgvRows;
    private DataGridView dgvCompare;
    private DataGridViewTextBoxColumn colField;
    private DataGridViewTextBoxColumn colMerchant;
    private DataGridViewTextBoxColumn colTerminal;
    private DataGridViewTextBoxColumn colHost;
    private DataGridViewTextBoxColumn colResult;
    private Label lblLogHeader;
    private RichTextBox rtbLog;
}
