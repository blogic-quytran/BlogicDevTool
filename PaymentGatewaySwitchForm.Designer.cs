namespace BLogicDevTool;

partial class PaymentGatewaySwitchForm
{
    private System.ComponentModel.IContainer components = null;

    private System.Windows.Forms.GroupBox grpService;
    private System.Windows.Forms.Label lblConfigCaption;
    private System.Windows.Forms.TextBox txtConfig;
    private System.Windows.Forms.Label lblModeCaption;
    private System.Windows.Forms.Label lblMode;
    private System.Windows.Forms.DataGridView dgvKeys;
    private System.Windows.Forms.DataGridViewTextBoxColumn colKey;
    private System.Windows.Forms.DataGridViewTextBoxColumn colCurrent;
    private System.Windows.Forms.DataGridViewTextBoxColumn colStaging;

    private System.Windows.Forms.GroupBox grpStore;
    private System.Windows.Forms.Label lblPosDbCaption;
    private System.Windows.Forms.Label lblPosDb;
    private System.Windows.Forms.Label lblStoreCaption;
    private System.Windows.Forms.ComboBox cboStore;
    private System.Windows.Forms.Button btnCheckStore;
    private System.Windows.Forms.Label lblCheckProd;
    private System.Windows.Forms.Label lblCheckStaging;

    private System.Windows.Forms.GroupBox grpEnv;
    private System.Windows.Forms.Label lblEnvCaption;
    private System.Windows.Forms.Label lblEnv;
    private System.Windows.Forms.Button btnEnvStaging;
    private System.Windows.Forms.Button btnEnvProduction;
    private System.Windows.Forms.CheckBox chkSyncEnv;

    private System.Windows.Forms.Label lblProxyCaption;
    private System.Windows.Forms.Label lblProxy;
    private System.Windows.Forms.Button btnProxy;
    private System.Windows.Forms.Label lblWarn;

    private System.Windows.Forms.Button btnStaging;
    private System.Windows.Forms.Button btnProduction;
    private System.Windows.Forms.Button btnReload;
    private System.Windows.Forms.RichTextBox rtbLog;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        grpService = new GroupBox();
        lblConfigCaption = new Label();
        txtConfig = new TextBox();
        lblModeCaption = new Label();
        lblMode = new Label();
        dgvKeys = new DataGridView();
        colKey = new DataGridViewTextBoxColumn();
        colCurrent = new DataGridViewTextBoxColumn();
        colStaging = new DataGridViewTextBoxColumn();
        grpStore = new GroupBox();
        lblPosDbCaption = new Label();
        lblPosDb = new Label();
        lblStoreCaption = new Label();
        cboStore = new ComboBox();
        btnCheckStore = new Button();
        lblCheckProd = new Label();
        lblCheckStaging = new Label();
        grpEnv = new GroupBox();
        lblEnvCaption = new Label();
        lblEnv = new Label();
        btnEnvStaging = new Button();
        btnEnvProduction = new Button();
        chkSyncEnv = new CheckBox();
        lblProxyCaption = new Label();
        lblProxy = new Label();
        btnProxy = new Button();
        lblWarn = new Label();
        btnStaging = new Button();
        btnProduction = new Button();
        btnReload = new Button();
        rtbLog = new RichTextBox();
        grpService.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)dgvKeys).BeginInit();
        grpStore.SuspendLayout();
        grpEnv.SuspendLayout();
        SuspendLayout();
        //
        // grpService
        //
        grpService.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        grpService.Controls.Add(lblConfigCaption);
        grpService.Controls.Add(txtConfig);
        grpService.Controls.Add(lblModeCaption);
        grpService.Controls.Add(lblMode);
        grpService.Controls.Add(dgvKeys);
        grpService.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        grpService.Location = new Point(12, 12);
        grpService.Name = "grpService";
        grpService.Size = new Size(816, 196);
        grpService.TabIndex = 0;
        grpService.TabStop = false;
        grpService.Text = "BLogic Payment Service (IIS)";
        //
        // lblConfigCaption
        //
        lblConfigCaption.AutoSize = true;
        lblConfigCaption.Font = new Font("Segoe UI", 9F);
        lblConfigCaption.Location = new Point(12, 28);
        lblConfigCaption.Name = "lblConfigCaption";
        lblConfigCaption.Text = "Web.config:";
        //
        // txtConfig
        //
        txtConfig.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        txtConfig.Font = new Font("Consolas", 9F);
        txtConfig.Location = new Point(100, 25);
        txtConfig.Name = "txtConfig";
        txtConfig.ReadOnly = true;
        txtConfig.Size = new Size(704, 22);
        txtConfig.TabIndex = 0;
        //
        // lblModeCaption
        //
        lblModeCaption.AutoSize = true;
        lblModeCaption.Font = new Font("Segoe UI", 9F);
        lblModeCaption.Location = new Point(12, 58);
        lblModeCaption.Name = "lblModeCaption";
        lblModeCaption.Text = "Mode:";
        //
        // lblMode
        //
        lblMode.AutoSize = true;
        lblMode.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        lblMode.Location = new Point(98, 55);
        lblMode.Name = "lblMode";
        lblMode.Text = "—";
        //
        // dgvKeys
        //
        dgvKeys.AllowUserToAddRows = false;
        dgvKeys.AllowUserToDeleteRows = false;
        dgvKeys.AllowUserToResizeRows = false;
        dgvKeys.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        dgvKeys.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvKeys.BackgroundColor = Color.White;
        dgvKeys.ColumnHeadersHeight = 25;
        dgvKeys.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        dgvKeys.RowTemplate.Height = 24;
        dgvKeys.ScrollBars = ScrollBars.None;
        dgvKeys.Columns.AddRange(new DataGridViewColumn[] { colKey, colCurrent, colStaging });
        dgvKeys.Font = new Font("Segoe UI", 9F);
        dgvKeys.Location = new Point(12, 86);
        dgvKeys.MultiSelect = false;
        dgvKeys.Name = "dgvKeys";
        dgvKeys.ReadOnly = true;
        dgvKeys.RowHeadersVisible = false;
        dgvKeys.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvKeys.Size = new Size(792, 100);
        dgvKeys.TabIndex = 1;
        //
        // colKey
        //
        colKey.FillWeight = 22F;
        colKey.HeaderText = "Key";
        colKey.Name = "colKey";
        colKey.ReadOnly = true;
        //
        // colCurrent
        //
        colCurrent.FillWeight = 45F;
        colCurrent.HeaderText = "Current value";
        colCurrent.Name = "colCurrent";
        colCurrent.ReadOnly = true;
        //
        // colStaging
        //
        colStaging.FillWeight = 33F;
        colStaging.HeaderText = "Staging value";
        colStaging.Name = "colStaging";
        colStaging.ReadOnly = true;
        //
        // grpStore
        //
        grpStore.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        grpStore.Controls.Add(lblPosDbCaption);
        grpStore.Controls.Add(lblPosDb);
        grpStore.Controls.Add(lblStoreCaption);
        grpStore.Controls.Add(cboStore);
        grpStore.Controls.Add(btnCheckStore);
        grpStore.Controls.Add(lblCheckProd);
        grpStore.Controls.Add(lblCheckStaging);
        grpStore.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        grpStore.Location = new Point(12, 216);
        grpStore.Name = "grpStore";
        grpStore.Size = new Size(816, 120);
        grpStore.TabIndex = 1;
        grpStore.TabStop = false;
        grpStore.Text = "Store — POS DB of /BLogicService";
        //
        // lblPosDbCaption
        //
        lblPosDbCaption.AutoSize = true;
        lblPosDbCaption.Font = new Font("Segoe UI", 9F);
        lblPosDbCaption.Location = new Point(12, 28);
        lblPosDbCaption.Name = "lblPosDbCaption";
        lblPosDbCaption.Text = "POS DB:";
        //
        // lblPosDb
        //
        lblPosDb.AutoSize = true;
        lblPosDb.Font = new Font("Consolas", 9F);
        lblPosDb.Location = new Point(100, 29);
        lblPosDb.Name = "lblPosDb";
        lblPosDb.Text = "—";
        //
        // lblStoreCaption
        //
        lblStoreCaption.AutoSize = true;
        lblStoreCaption.Font = new Font("Segoe UI", 9F);
        lblStoreCaption.Location = new Point(12, 59);
        lblStoreCaption.Name = "lblStoreCaption";
        lblStoreCaption.Text = "StoreID:";
        //
        // cboStore
        //
        cboStore.Font = new Font("Consolas", 9.5F);
        cboStore.Location = new Point(100, 55);
        cboStore.Name = "cboStore";
        cboStore.Size = new Size(330, 23);
        cboStore.TabIndex = 0;
        //
        // btnCheckStore
        //
        btnCheckStore.Font = new Font("Segoe UI", 9F);
        btnCheckStore.Location = new Point(440, 53);
        btnCheckStore.Name = "btnCheckStore";
        btnCheckStore.Size = new Size(210, 27);
        btnCheckStore.TabIndex = 1;
        btnCheckStore.Text = "🔍  Check TSYS credentials";
        btnCheckStore.UseVisualStyleBackColor = true;
        btnCheckStore.Click += btnCheckStore_Click;
        //
        // lblCheckProd
        //
        lblCheckProd.AutoEllipsis = true;
        lblCheckProd.Font = new Font("Segoe UI", 9F);
        lblCheckProd.Location = new Point(12, 88);
        lblCheckProd.Name = "lblCheckProd";
        lblCheckProd.Size = new Size(390, 22);
        lblCheckProd.Text = "Production license: —";
        //
        // lblCheckStaging
        //
        lblCheckStaging.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblCheckStaging.AutoEllipsis = true;
        lblCheckStaging.Font = new Font("Segoe UI", 9F);
        lblCheckStaging.Location = new Point(410, 88);
        lblCheckStaging.Name = "lblCheckStaging";
        lblCheckStaging.Size = new Size(394, 22);
        lblCheckStaging.Text = "Staging license: —";
        //
        // grpEnv
        //
        grpEnv.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        grpEnv.Controls.Add(lblEnvCaption);
        grpEnv.Controls.Add(lblEnv);
        grpEnv.Controls.Add(btnEnvStaging);
        grpEnv.Controls.Add(btnEnvProduction);
        grpEnv.Controls.Add(chkSyncEnv);
        grpEnv.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        grpEnv.Location = new Point(12, 344);
        grpEnv.Name = "grpEnv";
        grpEnv.Size = new Size(816, 82);
        grpEnv.TabIndex = 2;
        grpEnv.TabStop = false;
        grpEnv.Text = "Server environment — BLOGIC_ENVIRONMENT (POS Server + BLogicReportService)";
        //
        // lblEnvCaption
        //
        lblEnvCaption.AutoSize = true;
        lblEnvCaption.Font = new Font("Segoe UI", 9F);
        lblEnvCaption.Location = new Point(12, 28);
        lblEnvCaption.Name = "lblEnvCaption";
        lblEnvCaption.Text = "Current:";
        //
        // lblEnv
        //
        lblEnv.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        lblEnv.AutoEllipsis = true;
        lblEnv.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        lblEnv.Location = new Point(98, 26);
        lblEnv.Name = "lblEnv";
        lblEnv.Size = new Size(400, 22);
        lblEnv.Text = "—";
        //
        // btnEnvStaging
        //
        btnEnvStaging.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEnvStaging.Font = new Font("Segoe UI", 9F);
        btnEnvStaging.Location = new Point(508, 22);
        btnEnvStaging.Name = "btnEnvStaging";
        btnEnvStaging.Size = new Size(145, 27);
        btnEnvStaging.TabIndex = 0;
        btnEnvStaging.Text = "Set staging";
        btnEnvStaging.UseVisualStyleBackColor = true;
        btnEnvStaging.Click += btnEnvStaging_Click;
        //
        // btnEnvProduction
        //
        btnEnvProduction.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnEnvProduction.Font = new Font("Segoe UI", 9F);
        btnEnvProduction.Location = new Point(659, 22);
        btnEnvProduction.Name = "btnEnvProduction";
        btnEnvProduction.Size = new Size(145, 27);
        btnEnvProduction.TabIndex = 1;
        btnEnvProduction.Text = "Set production";
        btnEnvProduction.UseVisualStyleBackColor = true;
        btnEnvProduction.Click += btnEnvProduction_Click;
        //
        // chkSyncEnv
        //
        chkSyncEnv.AutoSize = true;
        chkSyncEnv.Checked = true;
        chkSyncEnv.CheckState = CheckState.Checked;
        chkSyncEnv.Font = new Font("Segoe UI", 9F);
        chkSyncEnv.Location = new Point(14, 54);
        chkSyncEnv.Name = "chkSyncEnv";
        chkSyncEnv.TabIndex = 2;
        chkSyncEnv.Text = "Switch to STAGING / PRODUCTION below also sets it (then iisreset + restart BLogicReportService)";
        chkSyncEnv.UseVisualStyleBackColor = true;
        //
        // lblProxyCaption
        //
        lblProxyCaption.AutoSize = true;
        lblProxyCaption.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblProxyCaption.Location = new Point(14, 440);
        lblProxyCaption.Name = "lblProxyCaption";
        lblProxyCaption.Text = "Staging proxy:";
        //
        // lblProxy
        //
        lblProxy.AutoSize = true;
        lblProxy.Font = new Font("Segoe UI", 9F);
        lblProxy.Location = new Point(112, 440);
        lblProxy.Name = "lblProxy";
        lblProxy.Text = "—";
        //
        // btnProxy
        //
        btnProxy.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnProxy.Font = new Font("Segoe UI", 9F);
        btnProxy.Location = new Point(678, 434);
        btnProxy.Name = "btnProxy";
        btnProxy.Size = new Size(150, 27);
        btnProxy.TabIndex = 3;
        btnProxy.Text = "Start proxy";
        btnProxy.UseVisualStyleBackColor = true;
        btnProxy.Click += btnProxy_Click;
        //
        // lblWarn
        //
        lblWarn.AutoSize = true;
        lblWarn.Font = new Font("Segoe UI", 9F);
        lblWarn.ForeColor = Color.DarkOrange;
        lblWarn.Location = new Point(14, 468);
        lblWarn.Name = "lblWarn";
        lblWarn.Text = "⚠  USAePayDomain is also used by in-store PAX refunds on this PC — never leave a store till on Staging.";
        //
        // btnStaging
        //
        btnStaging.BackColor = Color.FromArgb(214, 120, 40);
        btnStaging.FlatStyle = FlatStyle.Flat;
        btnStaging.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnStaging.ForeColor = Color.White;
        btnStaging.Location = new Point(12, 494);
        btnStaging.Name = "btnStaging";
        btnStaging.Size = new Size(230, 34);
        btnStaging.TabIndex = 4;
        btnStaging.Text = "⇄  Switch to STAGING";
        btnStaging.UseVisualStyleBackColor = false;
        btnStaging.Click += btnStaging_Click;
        //
        // btnProduction
        //
        btnProduction.BackColor = Color.FromArgb(0, 140, 110);
        btnProduction.FlatStyle = FlatStyle.Flat;
        btnProduction.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnProduction.ForeColor = Color.White;
        btnProduction.Location = new Point(252, 494);
        btnProduction.Name = "btnProduction";
        btnProduction.Size = new Size(230, 34);
        btnProduction.TabIndex = 5;
        btnProduction.Text = "↺  Switch to PRODUCTION";
        btnProduction.UseVisualStyleBackColor = false;
        btnProduction.Click += btnProduction_Click;
        //
        // btnReload
        //
        btnReload.Font = new Font("Segoe UI", 9F);
        btnReload.Location = new Point(492, 494);
        btnReload.Name = "btnReload";
        btnReload.Size = new Size(130, 34);
        btnReload.TabIndex = 6;
        btnReload.Text = "⟳  Reload";
        btnReload.UseVisualStyleBackColor = true;
        btnReload.Click += btnReload_Click;
        //
        // rtbLog
        //
        rtbLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        rtbLog.BackColor = Color.FromArgb(30, 30, 30);
        rtbLog.BorderStyle = BorderStyle.None;
        rtbLog.Font = new Font("Consolas", 9F);
        rtbLog.ForeColor = Color.Gainsboro;
        rtbLog.Location = new Point(12, 538);
        rtbLog.Name = "rtbLog";
        rtbLog.ReadOnly = true;
        rtbLog.Size = new Size(816, 150);
        rtbLog.TabIndex = 7;
        rtbLog.Text = "";
        //
        // PaymentGatewaySwitchForm
        //
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        Size = new Size(840, 700);
        Controls.Add(grpService);
        Controls.Add(grpStore);
        Controls.Add(grpEnv);
        Controls.Add(lblProxyCaption);
        Controls.Add(lblProxy);
        Controls.Add(btnProxy);
        Controls.Add(lblWarn);
        Controls.Add(btnStaging);
        Controls.Add(btnProduction);
        Controls.Add(btnReload);
        Controls.Add(rtbLog);
        Font = new Font("Segoe UI", 9F);
        Name = "PaymentGatewaySwitchForm";
        Load += PaymentGatewaySwitchForm_Load;
        grpService.ResumeLayout(false);
        grpService.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)dgvKeys).EndInit();
        grpStore.ResumeLayout(false);
        grpStore.PerformLayout();
        grpEnv.ResumeLayout(false);
        grpEnv.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }
}
