using Microsoft.Data.SqlClient;

namespace BLogicDevTool;

/// <summary>Switches the local BLogic Payment Service between TSYS Staging (UAT) and Production.</summary>
/// <remarks>Staging = license calls through the local <see cref="LicenseProxy"/>, TSYS UAT gateway URLs and a
/// fresh key cache; Production = the values saved before the switch.</remarks>
public partial class PaymentGatewaySwitchForm : UserControl
{
    private const string KeyLicense = "CheckLicenseDomain";
    private const string KeyGateway = "USAePayDomain";
    private const string KeyTransIt = "TransITApiUrl";
    private static readonly string[] SwitchKeys = { KeyLicense, KeyGateway, KeyTransIt };

    private const string KeyCacheFile = "TransactionKeyStore.json";
    private const string KeyCacheBackup = "TransactionKeyStore.json.before-staging";
    private const string PaymentAppPath = "/BLogicPaymentService";
    private const string PosAppPath = "/BLogicService";

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private PaymentGatewaySettings _settings = PaymentGatewayStore.Load();
    private IisAppEntry? _paymentApp;
    private Dictionary<string, string?> _current = new(StringComparer.OrdinalIgnoreCase);
    private bool _busy;

    /// <summary>Raised after a switch with a one-line outcome for the IIS Apps status bar.</summary>
    public event Action<string>? Applied;

    public PaymentGatewaySwitchForm()
    {
        InitializeComponent();
    }

    private bool IsStaging =>
        SameUrl(_current.GetValueOrDefault(KeyLicense), _settings.ProxyDomain);

    private string? ConfigPath => _paymentApp?.ConfigPath;

    // ── Load ──────────────────────────────────────────────────────────────────

    private async void PaymentGatewaySwitchForm_Load(object? sender, EventArgs e) => await ReloadAsync();

    private async void btnReload_Click(object? sender, EventArgs e) => await ReloadAsync();

    public async Task ReloadAsync()
    {
        SetBusy(true);
        try
        {
            _settings = PaymentGatewayStore.Load();
            var apps = await Task.Run(IisHelper.GetApplications);
            _paymentApp = FindPaymentApp(apps);
            ShowService();
            await LoadStoresAsync(apps.FirstOrDefault(a => a.AppPath.Equals(PosAppPath, StringComparison.OrdinalIgnoreCase)));
            UpdateProxyStatus();
            if (cboStore.Text.Length > 0) await CheckStoreAsync();
        }
        catch (Exception ex)
        {
            Log("✘ Load failed: " + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private static IisAppEntry? FindPaymentApp(List<IisAppEntry> apps)
    {
        var exact = apps.FirstOrDefault(a => a.AppPath.Equals(PaymentAppPath, StringComparison.OrdinalIgnoreCase) && a.ConfigPath != null);
        if (exact != null) return exact;

        // A renamed app is still recognised by the gateway keys in its Web.config.
        foreach (var app in apps.Where(a => a.ConfigPath != null))
        {
            try
            {
                if (WebConfigAppSettings.Read(app.ConfigPath!, new[] { KeyGateway })[KeyGateway] != null) return app;
            }
            catch
            {
                // Unreadable config: not ours.
            }
        }
        return null;
    }

    private void ShowService()
    {
        dgvKeys.Rows.Clear();
        _current = SwitchKeys.ToDictionary(k => k, _ => (string?)null, StringComparer.OrdinalIgnoreCase);

        if (_paymentApp == null || ConfigPath == null)
        {
            txtConfig.Text = "BLogic Payment Service not found in IIS";
            SetMode("NOT FOUND", Color.Red);
            Log($"✘ IIS app {PaymentAppPath} not found on this PC.");
            ShowServerEnv();
            return;
        }

        txtConfig.Text = ConfigPath;
        _current = WebConfigAppSettings.Read(ConfigPath, SwitchKeys);
        foreach (var key in SwitchKeys)
            dgvKeys.Rows.Add(key, _current[key] ?? "(missing)", StagingValue(key));
        dgvKeys.ClearSelection();
        dgvKeys.CurrentCell = null;

        if (_current[KeyLicense] == null || _current[KeyGateway] == null)
            SetMode("UNKNOWN — gateway keys missing", Color.Red);
        else if (IsStaging)
            SetMode("STAGING  (TSYS UAT)", Color.FromArgb(214, 120, 40));
        else
            SetMode("PRODUCTION", Color.FromArgb(0, 140, 110));

        if (_current[KeyTransIt] == null)
            Log("⚠ No TransITApiUrl: this Payment Service is not the BPOS-37 (TransIT) build.");
        ShowServerEnv();
    }

    private bool HasGatewayKeys =>
        ConfigPath != null && _current.GetValueOrDefault(KeyLicense) != null && _current.GetValueOrDefault(KeyGateway) != null;

    /// <summary>Shows BLOGIC_ENVIRONMENT as the server reads it and flags a mismatch with the gateway mode.</summary>
    private void ShowServerEnv()
    {
        string? raw;
        try { raw = BLogicServerEnv.Read(); }
        catch (Exception ex)
        {
            lblEnv.Text = "cannot read: " + ex.Message;
            lblEnv.ForeColor = Color.Red;
            return;
        }

        var effective = BLogicServerEnv.Effective(raw);
        var text = raw == null ? "(not set) → production" : raw;
        if (raw != null && raw != effective)
            text += $"  ⚠ server reads it as {effective} — set it again";
        else if (HasGatewayKeys && (effective == BLogicServerEnv.Staging) != IsStaging)
            text += $"  ⚠ payment gateway is {(IsStaging ? "STAGING" : "PRODUCTION")}";

        lblEnv.Text = text;
        lblEnv.ForeColor = text.Contains('⚠') ? Color.DarkOrange
            : effective == BLogicServerEnv.Staging ? Color.FromArgb(214, 120, 40)
            : Color.FromArgb(0, 140, 110);
    }

    private string StagingValue(string key) => key switch
    {
        KeyLicense => _settings.ProxyDomain + "  → staging license",
        KeyGateway => _settings.StagingUSAePayDomain,
        KeyTransIt => _settings.StagingTransITApiUrl,
        _ => ""
    };

    private async Task LoadStoresAsync(IisAppEntry? posApp)
    {
        cboStore.Items.Clear();
        var entry = posApp == null ? null : WebConfigConnStrings.PickPrimary(posApp.ConnStrings);
        if (entry == null || entry.Raw.Length == 0)
        {
            lblPosDb.Text = $"{PosAppPath} not found — type a StoreID";
            Log($"⚠ IIS app {PosAppPath} or its connection string not found; type the StoreID by hand.");
            return;
        }

        lblPosDb.Text = $"{entry.DataSource} / {entry.Database}";
        try
        {
            var stores = await Task.Run(() => ReadStores(entry.Raw));
            foreach (var s in stores) cboStore.Items.Add(s);
            if (cboStore.Items.Count > 0) cboStore.SelectedIndex = 0;
            Log($"POS DB {entry.DataSource}/{entry.Database}: {stores.Count} store(s).");
        }
        catch (Exception ex)
        {
            Log($"⚠ Cannot read Stores from {entry.Database}: {ex.Message} — type the StoreID by hand.");
        }
    }

    private static List<string> ReadStores(string rawConnectionString)
    {
        var builder = new SqlConnectionStringBuilder(rawConnectionString)
        {
            TrustServerCertificate = true,
            ConnectTimeout = 10
        };
        var list = new List<string>();
        using var conn = new SqlConnection(builder.ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT StoreID, StoreName FROM Stores WITH (NOLOCK) ORDER BY StoreID", conn);
        using var rd = cmd.ExecuteReader();
        while (rd.Read())
        {
            var name = rd.IsDBNull(1) ? "" : rd.GetValue(1).ToString();
            list.Add($"{rd.GetValue(0)}  —  {name}");
        }
        return list;
    }

    // ── Switch ────────────────────────────────────────────────────────────────

    private async void btnStaging_Click(object? sender, EventArgs e)
    {
        if (ConfigPath == null) return;
        var configPath = ConfigPath;

        SetBusy(true);
        try
        {
            Log("── Switch to STAGING ─────────────────────────────");
            if (!await StartProxyAsync()) return;
            Log($"✔ Proxy {_settings.ProxyDomain} → {_settings.StagingLicenseUrl}");

            if (!IsStaging)
            {
                _settings.SavedOriginals[configPath] = _current
                    .Where(kv => kv.Value != null)
                    .ToDictionary(kv => kv.Key, kv => kv.Value!, StringComparer.OrdinalIgnoreCase);
                PaymentGatewayStore.Save(_settings);
                Log($"✔ Production values saved ({PaymentGatewayStore.FilePath})");
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [KeyLicense] = _settings.ProxyDomain,
                [KeyGateway] = _settings.StagingUSAePayDomain
            };
            if (_current[KeyTransIt] != null) values[KeyTransIt] = _settings.StagingTransITApiUrl;

            if (!await WriteValuesAsync(configPath, values)) return;
            MoveKeyCacheAside(Path.GetDirectoryName(configPath)!);
            await RestartAfterSwitchAsync(BLogicServerEnv.Staging);

            const string summary = "✔ Payment Service switched to TSYS STAGING.";
            Log(summary);
            Applied?.Invoke(summary);
            ShowService();
            UpdateProxyStatus();
            await CheckStoreAsync();
        }
        catch (Exception ex)
        {
            Log("✘ " + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void btnProduction_Click(object? sender, EventArgs e)
    {
        if (ConfigPath == null) return;
        var configPath = ConfigPath;

        Dictionary<string, string> values;
        var fromSaved = _settings.SavedOriginals.TryGetValue(configPath, out var saved) && saved.Count > 0;
        if (fromSaved)
        {
            values = new Dictionary<string, string>(saved!, StringComparer.OrdinalIgnoreCase);
        }
        else
        {
            values = _settings.ProductionDefaults
                .Where(kv => kv.Value.Length > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
            var text = "No production values were saved on this PC. Use the presets?\n\n" +
                       string.Join("\n", values.Select(kv => $"{kv.Key} = {kv.Value}")) +
                       $"\n\n(Edit them in {PaymentGatewayStore.FilePath})";
            if (MessageBox.Show(FindForm(), text, "Switch to PRODUCTION", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                return;
        }
        values = values.Where(kv => _current.GetValueOrDefault(kv.Key) != null)
                       .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

        SetBusy(true);
        try
        {
            Log("── Switch to PRODUCTION ──────────────────────────");
            var wasStaging = IsStaging;
            if (!await WriteValuesAsync(configPath, values)) return;
            if (!fromSaved && _current[KeyTransIt] != null && !values.ContainsKey(KeyTransIt))
                Log($"⚠ {KeyTransIt} kept as {_current[KeyTransIt]} (no production preset).");

            Log(await Task.Run(LicenseProxy.Stop) ? "✔ Proxy stopped" : "✔ Proxy was not running");
            RestoreKeyCache(Path.GetDirectoryName(configPath)!, wasStaging);
            if (_settings.SavedOriginals.Remove(configPath)) PaymentGatewayStore.Save(_settings);
            await RestartAfterSwitchAsync(BLogicServerEnv.Production);

            const string summary = "✔ Payment Service switched back to PRODUCTION.";
            Log(summary);
            Applied?.Invoke(summary);
            ShowService();
            UpdateProxyStatus();
        }
        catch (Exception ex)
        {
            Log("✘ " + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task<bool> WriteValuesAsync(string configPath, Dictionary<string, string> values)
    {
        var result = await Task.Run(() => WebConfigAppSettings.Patch(configPath, values, makeBackup: true));
        if (!result.Success)
        {
            Log("✘ Web.config not changed: " + result.Error);
            return false;
        }
        foreach (var kv in values)
            Log($"✔ {kv.Key} = {kv.Value}   (was {result.OldValues.GetValueOrDefault(kv.Key)})");
        if (result.BackupPath != null) Log("   backup: " + result.BackupPath);
        if (!result.Changed) Log("   (already held these values)");
        return true;
    }

    private void MoveKeyCacheAside(string dir)
    {
        var file = Path.Combine(dir, KeyCacheFile);
        var backup = Path.Combine(dir, KeyCacheBackup);
        if (!File.Exists(file)) return;
        if (File.Exists(backup)) File.Delete(file);
        else File.Move(file, backup);
        Log($"✔ Key cache cleared ({KeyCacheFile} → {KeyCacheBackup})");
    }

    private void RestoreKeyCache(string dir, bool wasStaging)
    {
        var file = Path.Combine(dir, KeyCacheFile);
        var backup = Path.Combine(dir, KeyCacheBackup);
        if (File.Exists(backup))
        {
            File.Move(backup, file, overwrite: true);
            Log("✔ Production key cache restored");
        }
        else if (wasStaging && File.Exists(file))
        {
            // Only a key made from the staging credentials can be here.
            File.Delete(file);
            Log("✔ Staging key cache removed");
        }
    }

    // ── Server environment (BLOGIC_ENVIRONMENT) ───────────────────────────────

    private async void btnEnvStaging_Click(object? sender, EventArgs e) => await SwitchServerEnvAsync(BLogicServerEnv.Staging);

    private async void btnEnvProduction_Click(object? sender, EventArgs e) => await SwitchServerEnvAsync(BLogicServerEnv.Production);

    /// <summary>Same as Switch-BLogicEnvironment.ps1: set the variable, then iisreset and restart BLogicReportService.</summary>
    private async Task SwitchServerEnvAsync(string target)
    {
        var text = $"Set {BLogicServerEnv.VariableName} = {target}, then restart IIS (iisreset, all sites) " +
                   $"and {BLogicServerEnv.ReportServiceName}?\n\nThe Payment Service Web.config is not changed.";
        if (MessageBox.Show(FindForm(), text, "Server environment", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            return;

        SetBusy(true);
        try
        {
            Log($"── Server environment → {target.ToUpperInvariant()} ──────────────────");
            if (await SetServerEnvAsync(target) != null)
                await RestartIisAndReportServiceAsync();
            ShowServerEnv();
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>After a gateway switch: when the checkbox is on and the variable changes, a full restart; else a recycle.</summary>
    private async Task RestartAfterSwitchAsync(string env)
    {
        if (chkSyncEnv.Checked && await SetServerEnvAsync(env) == true)
            await RestartIisAndReportServiceAsync();   // iisreset also restarts the Payment Service
        else
            await RecycleAsync();
    }

    /// <returns>True when written, false when it already held the value, null on failure.</returns>
    private async Task<bool?> SetServerEnvAsync(string target)
    {
        try
        {
            var before = BLogicServerEnv.Read();
            if (before == target)
            {
                Log($"✔ {BLogicServerEnv.VariableName} already '{target}'");
                return false;
            }
            // Writing a machine variable broadcasts WM_SETTINGCHANGE, which can block for seconds.
            await Task.Run(() => BLogicServerEnv.Set(target));
            Log($"✔ {BLogicServerEnv.VariableName} = {target}   (was {before ?? "(not set)"})");
            return true;
        }
        catch (Exception ex)
        {
            Log($"✘ {BLogicServerEnv.VariableName} not changed: {ex.Message}");
            return null;
        }
    }

    private async Task RestartIisAndReportServiceAsync()
    {
        Log("iisreset ...");
        try
        {
            await IisHelper.RestartIisAsync();
            Log("✔ IIS restarted");
        }
        catch (Exception ex)
        {
            Log("✘ iisreset failed: " + ex.Message);
        }

        var service = await Task.Run(BLogicServerEnv.FindReportService);
        if (service == null)
        {
            Log($"⚠ {BLogicServerEnv.ReportServiceName} not installed on this PC — skipped");
            return;
        }
        try
        {
            await Task.Run(() => WindowsServiceConfigs.Restart(service));
            Log($"✔ Service '{service}' restarted");
        }
        catch (Exception ex)
        {
            Log($"✘ Service '{service}' not restarted: {ex.Message}");
        }
    }

    private async Task RecycleAsync()
    {
        if (_paymentApp == null || _paymentApp.AppPoolName.Length == 0) return;
        try
        {
            await IisHelper.RecycleAppPoolAsync(_paymentApp.AppPoolName);
            Log($"✔ App pool '{_paymentApp.AppPoolName}' recycled");
        }
        catch (Exception ex)
        {
            // The Web.config change restarts the app anyway.
            Log($"⚠ Recycle of '{_paymentApp.AppPoolName}' failed: {ex.Message}");
        }
    }

    // ── Proxy ─────────────────────────────────────────────────────────────────

    private async void btnProxy_Click(object? sender, EventArgs e)
    {
        SetBusy(true);
        try
        {
            if (LicenseProxy.GetRunning() != null)
            {
                await Task.Run(LicenseProxy.Stop);
                Log("✔ Proxy stopped");
            }
            else if (await StartProxyAsync())
            {
                Log($"✔ Proxy started on {_settings.ProxyDomain}");
            }
        }
        catch (Exception ex)
        {
            Log("✘ " + ex.Message);
        }
        finally
        {
            UpdateProxyStatus();
            SetBusy(false);
        }
    }

    /// <summary>Starts the DevTool proxy. When another program holds the port, names it and offers to stop it.</summary>
    /// <returns>False when the user keeps the other program (nothing changed).</returns>
    private async Task<bool> StartProxyAsync()
    {
        int port = _settings.ProxyPort;
        try
        {
            await Task.Run(() => LicenseProxy.Start(port, _settings.StagingLicenseUrl));
            return true;
        }
        catch (PortBusyException busy) when (busy.Owner != null)
        {
            var owner = busy.Owner;
            Log($"⚠ Port {port} is held by {owner}: {owner.CommandLine ?? "(command line not readable)"}");
            var text = $"Port {port} is held by {owner}, not by this DevTool:\n\n{Shorten(owner.CommandLine, 300)}\n\n" +
                       "Usually an old BPOS37_TsysStaging.cmd window or LicenseProxy.exe left running.\n" +
                       "Stop it and start the DevTool proxy?";
            if (MessageBox.Show(FindForm(), text, "Proxy port in use", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                Log($"✘ Kept {owner}; nothing changed.");
                return false;
            }
            await Task.Run(() => LicenseProxy.StopOwner(owner, port));
            Log($"✔ Stopped {owner}");
            await Task.Run(() => LicenseProxy.Start(port, _settings.StagingLicenseUrl));
            return true;
        }
    }

    private static string Shorten(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return "(command line not readable)";
        return text.Length <= max ? text : text.Substring(0, max) + "…";
    }

    private void UpdateProxyStatus()
    {
        var running = LicenseProxy.GetRunning();
        if (running != null)
        {
            lblProxy.Text = $"running (pid {running.Id})  {_settings.ProxyDomain} → staging license";
            lblProxy.ForeColor = Color.Green;
            btnProxy.Text = "Stop proxy";
            return;
        }

        lblProxy.Text = IsStaging ? "NOT running — Staging cannot reach the license (reboot?) → Start proxy" : "not running";
        lblProxy.ForeColor = IsStaging ? Color.Red : Color.DimGray;
        btnProxy.Text = "Start proxy";
        _ = ShowForeignProxyAsync();
    }

    // The port check and netsh take up to a few seconds, so they run off the UI thread.
    private async Task ShowForeignProxyAsync()
    {
        int port = _settings.ProxyPort;
        var owner = await Task.Run(() => LicenseProxy.IsListening(port) ? LicenseProxy.FindPortOwner(port) ?? new PortOwner(0, "another program", null) : null);
        if (owner == null || IsDisposed || LicenseProxy.GetRunning() != null) return;
        lblProxy.Text = $"not running — port {port} held by {owner} → Start proxy offers to stop it";
        lblProxy.ForeColor = Color.DarkOrange;
    }

    // ── Store check ───────────────────────────────────────────────────────────

    private async void btnCheckStore_Click(object? sender, EventArgs e)
    {
        SetBusy(true);
        try { await CheckStoreAsync(); }
        finally { SetBusy(false); }
    }

    private async Task CheckStoreAsync()
    {
        var storeId = new string((cboStore.Text ?? "").Trim().TakeWhile(char.IsDigit).ToArray());
        if (storeId.Length == 0)
        {
            Log("⚠ Pick or type a StoreID first.");
            return;
        }

        var productionBase = ProductionLicenseBase();
        var prodUrl = productionBase.TrimEnd('/') + $"/api/store/{storeId}/secret";
        var stagingUrl = _settings.StagingLicenseUrl.TrimEnd('/') + $"/store/{storeId}/secret";
        lblCheckProd.Text = "Production license: checking...";
        lblCheckStaging.Text = "Staging license: checking...";

        var prod = ProbeSecretAsync(prodUrl);
        var staging = ProbeSecretAsync(stagingUrl);
        await Task.WhenAll(prod, staging);

        ShowProbe(lblCheckProd, "Production license", prod.Result);
        ShowProbe(lblCheckStaging, "Staging license", staging.Result);
        Log($"Store {storeId}: production = {prod.Result.Text}; staging = {staging.Result.Text}");
    }

    private string ProductionLicenseBase()
    {
        if (ConfigPath != null && _settings.SavedOriginals.TryGetValue(ConfigPath, out var saved)
            && saved.TryGetValue(KeyLicense, out var savedLicense) && savedLicense.Length > 0)
            return savedLicense;
        var current = _current.GetValueOrDefault(KeyLicense);
        return !IsStaging && !string.IsNullOrWhiteSpace(current) ? current : _settings.ProductionLicenseUrl;
    }

    private sealed record ProbeResult(bool HasCredentials, string Text);

    /// <summary>GET of the store secret; only the status and the body length are kept, never the body.</summary>
    private static async Task<ProbeResult> ProbeSecretAsync(string url)
    {
        try
        {
            using var resp = await Http.GetAsync(url);
            var body = await resp.Content.ReadAsStringAsync();
            var length = body.Trim().Length;
            if (resp.IsSuccessStatusCode && length > 0)
                return new ProbeResult(true, $"✔ has TSYS credentials (HTTP {(int)resp.StatusCode}, {length} chars)");
            return new ProbeResult(false, $"✘ EMPTY — no TSYS credentials (HTTP {(int)resp.StatusCode})");
        }
        catch (Exception ex)
        {
            return new ProbeResult(false, "✘ unreachable: " + ex.Message);
        }
    }

    private static void ShowProbe(Label label, string caption, ProbeResult result)
    {
        label.Text = $"{caption}: {result.Text}";
        label.ForeColor = result.HasCredentials ? Color.Green : Color.Red;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SetBusy(bool busy)
    {
        _busy = busy;
        AppBusyState.IsBusy = busy;
        UseWaitCursor = busy;
        var hasService = ConfigPath != null && _current.GetValueOrDefault(KeyLicense) != null && _current.GetValueOrDefault(KeyGateway) != null;
        btnStaging.Enabled = !busy && hasService;
        var canRestore = IsStaging || (ConfigPath != null && _settings.SavedOriginals.ContainsKey(ConfigPath));
        btnProduction.Enabled = !busy && hasService && canRestore;
        // A disabled flat button keeps its BackColor, so grey it out explicitly.
        btnStaging.BackColor = btnStaging.Enabled ? Color.FromArgb(214, 120, 40) : Color.Silver;
        btnProduction.BackColor = btnProduction.Enabled ? Color.FromArgb(0, 140, 110) : Color.Silver;
        foreach (var c in new Control[] { btnReload, btnProxy, btnCheckStore, cboStore, btnEnvStaging, btnEnvProduction, chkSyncEnv })
            c.Enabled = !busy;
    }

    private void SetMode(string text, Color color)
    {
        lblMode.Text = text;
        lblMode.ForeColor = color;
    }

    private void Log(string line)
    {
        var color = line.StartsWith("✔") ? Color.LightGreen
            : line.StartsWith("✘") ? Color.Salmon
            : line.StartsWith("⚠") ? Color.Khaki
            : Color.Gainsboro;
        rtbLog.SelectionStart = rtbLog.TextLength;
        rtbLog.SelectionColor = color;
        rtbLog.AppendText($"{DateTime.Now:HH:mm:ss}  {line}{Environment.NewLine}");
        rtbLog.ScrollToCaret();
    }

    private static bool SameUrl(string? a, string? b) =>
        string.Equals(a?.Trim().TrimEnd('/'), b?.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}
