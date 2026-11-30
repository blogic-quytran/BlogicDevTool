using System.Data;

namespace BLogicDevTool.HostViewer;

/// <summary>QA support tab: a card transaction in the Merchant DB next to the terminal and host records. Read-only.</summary>
public partial class HostViewerControl : UserControl
{
    private static readonly Color DiffBack = Color.FromArgb(255, 205, 205);
    private static readonly Color NoValueFore = Color.Gray;

    private readonly SqlConnectionProfile? _profile;
    private readonly HostViewerService? _service;
    private readonly HostViewerSettings _settings;
    private readonly RichLogBuffer _log;
    private CancellationTokenSource? _cts;

    public HostViewerControl(SqlConnectionProfile? profile)
    {
        InitializeComponent();
        _profile = profile;
        _service = profile == null ? null : new HostViewerService(profile);
        _settings = HostViewerSettingsStore.Load();
        _log = new RichLogBuffer(rtbLog, ColorOf);
        cboType.SelectedIndex = 0;
        RegisterEvent();
        if (_profile == null)
        {
            SetEnabled(false);
            Log("Log in to a SQL server first (Backup / Restore DB tab), then open Host Viewer again.");
            return;
        }
        txtPaymentServiceUrl.Text = _settings.PaymentServiceUrlByServer != null && _settings.PaymentServiceUrlByServer.TryGetValue(_profile.Server, out string? url)
            ? url : HostViewerService.DefaultPaymentServiceUrl(_profile.Server);
        Log("SQL server '" + _profile.Server + "'. Lookups are read-only; PAX = terminal memory, Sunmi host = Sunbay. TSYS host: not supported.");
    }

    private void Log(string line) => _log.Append(line + Environment.NewLine);

    private void RegisterEvent()
    {
        Load += async (_, _) => await LoadDatabasesAsync();
        btnRefreshDatabases.Click += async (_, _) => await LoadDatabasesAsync();
        btnFind.Click += async (_, _) => await FindAsync();
        txtKey.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await FindAsync(); } };
        btnCheck.Click += async (_, _) => await CheckAsync();
        dgvRows.SelectionChanged += (_, _) => ShowMerchantOnly();
        dgvRows.CellDoubleClick += async (_, e) => { if (e.RowIndex >= 0) await CheckAsync(); };
        flpCompareActions.Resize += (_, _) => lblSources.Width = Math.Max(100, flpCompareActions.ClientSize.Width - 6);
        txtPaymentServiceUrl.Leave += (_, _) => SaveSettings();
    }

    private static Color ColorOf(string line) =>
        line.Contains("ERROR", StringComparison.OrdinalIgnoreCase) || line.Contains("DIFF", StringComparison.Ordinal) ? Color.FromArgb(255, 120, 120)
        : line.StartsWith("OK", StringComparison.Ordinal) ? Color.FromArgb(120, 220, 120) : Color.Gainsboro;

    private void SetEnabled(bool enabled)
    {
        foreach (Control c in new Control[] { cboDatabase, btnRefreshDatabases, txtKey, btnFind, txtPaymentServiceUrl, btnCheck, cboType, dgvRows })
            c.Enabled = enabled;
    }

    // Busy = one lookup at a time; navigation is locked by Form1 while AppBusyState is set.
    private async Task RunBusyAsync(Func<CancellationToken, Task> work)
    {
        if (AppBusyState.IsBusy) return;
        AppBusyState.IsBusy = true;
        SetEnabled(false);
        Cursor = Cursors.WaitCursor;
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        try
        {
            await work(_cts.Token);
        }
        catch (Exception ex)
        {
            // A tab closed mid-call cancels it: nothing left to report to.
            if (!IsDisposed)
                Log("ERROR " + (ex is OperationCanceledException ? "timed out / cancelled" : ex.GetType().Name + ": " + ex.Message));
        }
        finally
        {
            if (!IsDisposed)
            {
                Cursor = Cursors.Default;
                SetEnabled(_profile != null);
            }
            AppBusyState.IsBusy = false;
        }
    }

    private Task LoadDatabasesAsync() => _service == null ? Task.CompletedTask : RunBusyAsync(async ct =>
    {
        List<string> dbs = await _service.GetMerchantDatabasesAsync(ct);
        string keep = cboDatabase.Text.Length > 0 ? cboDatabase.Text : _settings.LastDatabase ?? "";
        cboDatabase.Items.Clear();
        cboDatabase.Items.AddRange(dbs.Cast<object>().ToArray());
        cboDatabase.Text = dbs.Contains(keep) ? keep : dbs.FirstOrDefault() ?? "";
        Log("Databases with dbo.TransactionDetail: " + (dbs.Count == 0 ? "(none)" : string.Join(", ", dbs)));
    });

    private Task FindAsync() => _service == null ? Task.CompletedTask : RunBusyAsync(async ct =>
    {
        string db = cboDatabase.Text.Trim(), key = txtKey.Text.Trim();
        if (db.Length == 0 || key.Length == 0)
        {
            Log("Pick a Merchant DB and type a RefNo / ticket # / invoice # / host txn ID / order ID.");
            return;
        }
        DataTable rows = await _service.SearchAsync(db, key, ct);
        dgvRows.DataSource = rows;
        foreach (DataGridViewColumn c in dgvRows.Columns)
        {
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
            if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "0.00";
            if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "yyyy-MM-dd HH:mm:ss";
        }
        Log($"{db}: {rows.Rows.Count} row(s) for '{key}'.");
        _settings.LastDatabase = db;
        SaveSettings();
        ShowMerchantOnly();
    });

    private DataRow? SelectedRow() =>
        dgvRows.CurrentRow?.DataBoundItem is DataRowView v ? v.Row : null;

    private void ShowMerchantOnly()
    {
        DataRow? row = SelectedRow();
        FillCompare(row == null ? null : HostViewerService.FromMerchantRow(row), null, null);
        lblSources.Text = row == null ? "Select a row, then Check. Red = values differ, grey = source has no value."
            : "Serial " + HostViewerService.Text(row, "RegisterID") + " @ " + HostViewerService.Text(row, "TerminalIpAddress") + " - press Check.";
    }

    private Task CheckAsync() => _service == null ? Task.CompletedTask : RunBusyAsync(async ct =>
    {
        DataRow? row = SelectedRow();
        if (row == null)
        {
            Log("Select a Merchant DB row first.");
            return;
        }
        string serial = HostViewerService.Text(row, "RegisterID"), ip = HostViewerService.Text(row, "TerminalIpAddress");
        string refNo = HostViewerService.Text(row, "RefNo");
        bool sunmi = cboType.Text == "Sunmi" || (cboType.Text == "Auto" && HostViewerService.IsSunmiSerial(serial));
        if (ip.Length == 0 || refNo.Length == 0)
        {
            Log("ERROR the row has no TerminalIpAddress / RefNo: nothing to ask the terminal.");
            return;
        }
        if (MessageBox.Show(this, $"Ask the {(sunmi ? "Sunmi" : "PAX")} terminal {serial} @ {ip}?\r\n\r\nThe terminal is busy for a few seconds: do not use it while a payment is running on it.",
                "Host Viewer", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            return;

        SourceResult merchant = HostViewerService.FromMerchantRow(row);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        SourceResult result;
        if (sunmi)
        {
            result = await _service.CheckSunmiAsync(ip, refNo, HostViewerService.Text(row, "BankTransactionID"), ct);
            FillCompare(merchant, null, result);
            lblSources.Text = "Host = Sunbay (BlogicConnect query): " + result.Message + ". Sunmi keeps no separate terminal report.";
        }
        else
        {
            string url = txtPaymentServiceUrl.Text.Trim();
            SaveSettings();
            result = await _service.CheckPaxAsync(url, refNo, ip, HostViewerService.Text(row, "OrderID"), ct);
            FillCompare(merchant, result, null);
            lblSources.Text = "Terminal = PAX memory (LOCALDETAILREPORT): " + result.Message + ". Host (TSYS): not supported.";
        }
        int diffs = CountDiffs();
        Log($"{(diffs == 0 && result.Found ? "OK" : "DIFF")} {result.Source} RefNo {refNo}: {result.Message} - {diffs} field(s) differ ({watch.ElapsedMilliseconds} ms).");
    });

    private void FillCompare(SourceResult? merchant, SourceResult? terminal, SourceResult? host)
    {
        dgvCompare.Rows.Clear();
        if (merchant == null) return;
        foreach (string name in HostViewerService.CompareFieldNames)
        {
            string? Value(SourceResult? s) => s == null ? null : s.Fields.TryGetValue(name, out string? v) ? v : "";
            var f = new CompareField(name, Value(merchant), Value(terminal), Value(host));
            bool asked = terminal != null || host != null;
            bool compared = asked && HostViewerService.IsCompared(name);
            bool ok = !compared || HostViewerService.Matches(f);
            int i = dgvCompare.Rows.Add(name, f.Merchant, f.Terminal ?? "n/a", f.Host ?? (terminal != null ? "not supported" : "n/a"), compared ? (ok ? "✓" : "✗") : "");
            DataGridViewRow r = dgvCompare.Rows[i];
            if (!ok) r.DefaultCellStyle.BackColor = DiffBack;
            if (f.Terminal == null) r.Cells[colTerminal.Index].Style.ForeColor = NoValueFore;
            if (f.Host == null) r.Cells[colHost.Index].Style.ForeColor = NoValueFore;
        }
        dgvCompare.ClearSelection();
    }

    private int CountDiffs() =>
        dgvCompare.Rows.Cast<DataGridViewRow>().Count(r => Convert.ToString(r.Cells[colResult.Index].Value) == "✗");

    private void SaveSettings()
    {
        if (_profile == null) return;
        _settings.PaymentServiceUrlByServer ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _settings.PaymentServiceUrlByServer[_profile.Server] = txtPaymentServiceUrl.Text.Trim();
        HostViewerSettingsStore.Save(_settings);
    }
}
