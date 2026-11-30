namespace BLogicDevTool;

public partial class IisServiceManagerForm : UserControl
{
    private SqlConnectionProfile? _profile;
    private List<IisAppEntry> _apps = new();
    private IisAppEntry? _selected;

    // Column-header sort; kept across refreshes. null = IIS order.
    private string? _sortColumn;
    private bool _sortAsc = true;

    // Sub-tabs: pages are created on first open and kept, so their state survives a tab switch.
    private static readonly Color TabIdleBack = Color.Transparent;
    private static readonly Color TabIdleFore = Color.FromArgb(70, 70, 90);
    private IisTroubleshootForm? _pageTroubleshoot;
    private IisEnvironmentSwitchForm? _pageSwitchEnv;
    private PaymentGatewaySwitchForm? _pagePayment;
    private Control? _activePage;
    private readonly HashSet<Control> _stalePages = new();
    private string? _pendingAppsStatus;

    public IisServiceManagerForm(SqlConnectionProfile? profile)
    {
        _profile = profile ?? SqlSessionStore.Current;
        InitializeComponent();
        dgvApps.ColumnHeaderMouseClick += dgvApps_ColumnHeaderMouseClick;
        SqlSessionStore.ProfileChanged += OnSessionProfileChanged;
        AppBusyState.Changed += OnAppBusyChanged;
        Disposed += (_, _) =>
        {
            SqlSessionStore.ProfileChanged -= OnSessionProfileChanged;
            AppBusyState.Changed -= OnAppBusyChanged;
        };
        ActivatePage(pnlPageApps);
    }

    // ── Sub-tabs ──────────────────────────────────────────────────────────────

    private (Button Tab, Color Accent)[] TabButtons => new[]
    {
        (btnTabApps, Color.FromArgb(0, 120, 212)),
        (btnTabTroubleshoot, Color.FromArgb(120, 60, 140)),
        (btnTabSwitchEnv, Color.FromArgb(0, 140, 110)),
        (btnTabPayment, Color.FromArgb(214, 120, 40)),
    };

    private Button TabOf(Control page) =>
        page == _pageTroubleshoot ? btnTabTroubleshoot
        : page == _pageSwitchEnv ? btnTabSwitchEnv
        : page == _pagePayment ? btnTabPayment
        : btnTabApps;

    // A running operation owns IIS; switching tabs then could start a second one on top of it.
    private void OnAppBusyChanged(bool busy)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(() => OnAppBusyChanged(busy)); return; }
        foreach (var (tab, _) in TabButtons) tab.Enabled = !busy;
    }

    private void btnTabApps_Click(object? sender, EventArgs e) => ActivatePage(pnlPageApps);

    private void btnTabTroubleshoot_Click(object? sender, EventArgs e) =>
        ActivatePage(_pageTroubleshoot ??= AddPage(new IisTroubleshootForm()));

    private void btnTabSwitchEnv_Click(object? sender, EventArgs e)
    {
        if (_pageSwitchEnv == null)
        {
            // The DB pickers list the server's databases; the page still opens (with a Login button) if cancelled.
            if (SqlSessionStore.Current == null)
            {
                using var login = new SqlLoginForm();
                if (login.ShowDialog(FindForm()) == DialogResult.OK && login.Profile != null)
                    SqlSessionStore.SetProfile(login.Profile);
            }
            _pageSwitchEnv = AddPage(new IisEnvironmentSwitchForm(SqlSessionStore.Current));
            _pageSwitchEnv.Applied += summary =>
            {
                MarkOthersStale(_pageSwitchEnv);
                _pendingAppsStatus = summary;
            };
        }
        ActivatePage(_pageSwitchEnv);
    }

    private void btnTabPayment_Click(object? sender, EventArgs e)
    {
        if (_pagePayment == null)
        {
            _pagePayment = AddPage(new PaymentGatewaySwitchForm());
            _pagePayment.Applied += SetStatus;   // only its own appSettings change: nothing else to reload
        }
        ActivatePage(_pagePayment);
    }

    private T AddPage<T>(T page) where T : Control
    {
        page.Dock = DockStyle.Fill;
        page.Visible = false;
        pnlPages.Controls.Add(page);
        return page;
    }

    private async void ActivatePage(Control page)
    {
        if (AppBusyState.IsBusy && _activePage != null) return;

        foreach (Control c in pnlPages.Controls) c.Visible = c == page;
        _activePage = page;
        var active = TabOf(page);
        foreach (var (tab, accent) in TabButtons)
        {
            tab.BackColor = tab == active ? accent : TabIdleBack;
            tab.ForeColor = tab == active ? Color.White : TabIdleFore;
        }

        // Another tab rewrote IIS configs since this page last loaded.
        if (!_stalePages.Remove(page)) return;
        if (page == pnlPageApps) await ReloadAppsAfterOtherTabAsync();
        else if (page == _pageSwitchEnv) await _pageSwitchEnv.ReloadTargetsAsync();
        else if (page == _pagePayment) await _pagePayment.ReloadAsync();
    }

    private void MarkOthersStale(Control source)
    {
        foreach (var page in new Control?[] { pnlPageApps, _pageSwitchEnv, _pagePayment })
            if (page != null && page != source) _stalePages.Add(page);
    }

    private async Task ReloadAppsAfterOtherTabAsync()
    {
        var summary = _pendingAppsStatus;
        _pendingAppsStatus = null;
        SetBusy(true, "Reloading IIS list...");
        try
        {
            await RefreshSelectedEntry(markOthersStale: false);
            SetStatus(summary ?? "Loaded successfully. Select a row to view details.");
        }
        catch (Exception ex)
        {
            ShowError("Failed to load IIS list:\n" + ex.Message);
            SetStatus("Load failed.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        UpdateLoginButtonText();
        await LoadDbSuggestionsAsync();
    }

    private void OnSessionProfileChanged()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(OnSessionProfileChanged); return; }
        _profile = SqlSessionStore.Current;
        UpdateLoginButtonText();
        _ = LoadDbSuggestionsAsync();
    }

    private void UpdateLoginButtonText() =>
        btnLoginDb.Text = SqlSessionStore.Current == null ? "🔑 Login" : "🔄 Refresh";

    private async void btnLoginDb_Click(object? sender, EventArgs e)
    {
        if (SqlSessionStore.Current == null)
        {
            using var dlg = new SqlLoginForm();
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.Profile == null) return;
            SqlSessionStore.SetProfile(dlg.Profile);
        }
        else
        {
            await LoadDbSuggestionsAsync();
        }
    }

    private async Task LoadDbSuggestionsAsync()
    {
        try
        {
            if (_profile == null) return;
            var helper = _profile.CreateHelper();
            var dbNames = await helper.GetDatabasesAsync();
            txtNewDb.BeginUpdate();
            txtNewDb.Items.Clear();
            txtNewDb.Items.AddRange(dbNames.Cast<object>().ToArray());
            txtNewDb.EndUpdate();
        }
        catch
        {
            // Keep IIS features usable even if SQL suggestions cannot be loaded.
        }
        finally
        {
            // Always load IIS data regardless of SQL availability
            btnRefresh.PerformClick();
        }
    }

    // ── Load / grid ───────────────────────────────────────────────────────────

    private async void btnRefresh_Click(object sender, EventArgs e)
    {
        SetBusy(true, "Loading IIS list...");
        try
        {
            _apps = await Task.Run(IisHelper.GetApplications);
            BindGrid();

            SetStatus("Loaded successfully. Select a row to view details.");

            // Save initial snapshots for entries that have never been recorded
            foreach (var app in _apps)
                IisLocalStore.SaveInitialSnapshot(app);
        }
        catch (Exception ex)
        {
            ShowError("Failed to load IIS list:\n" + ex.Message);
            SetStatus("Load failed.");
        }
        finally { SetBusy(false); }
    }

    private void dgvApps_SelectionChanged(object sender, EventArgs e)
    {
        if (dgvApps.SelectedRows.Count == 0) return;
        var idx = dgvApps.SelectedRows[0].Index;
        if (idx < 0 || idx >= _apps.Count) return;

        _selected = _apps[idx];
        PopulateDetail(_selected);
    }

    private void PopulateDetail(IisAppEntry app)
    {
        lblDetailSite.Text = $"{app.SiteName}{app.AppPath}";
        txtDetailPath.Text = app.PhysicalPath;
        txtDetailDb.Text = app.ConnStrings.Count == 0
            ? (app.ConfigPath == null ? "(no Web.config)" : "(no connection string)")
            : string.Join("   |   ", app.ConnStrings.Select(c => $"{c.Label}={c.Database}"));

        // If DB is empty, suggest the currently selected item or keep previous text
        if (!string.IsNullOrWhiteSpace(app.CurrentDatabase))
            txtNewDb.Text = app.CurrentDatabase;
        // else leave txtNewDb as-is so user's selection is preserved

        txtNewPath.Text = "";

        // show saved snapshot info if any
        var snap = IisLocalStore.GetSnapshot(app.SiteName, app.AppPath);
        if (snap != null)
        {
            lblSnapshot.ForeColor = System.Drawing.Color.DarkBlue;
            lblSnapshot.Text =
                $"Snapshot saved at {snap.SavedAt:dd/MM/yyyy HH:mm} — DB: {snap.Database} | Path: {snap.PhysicalPath}";
        }
        else
        {
            lblSnapshot.ForeColor = System.Drawing.Color.DarkGray;
            lblSnapshot.Text = "No snapshot available.";
        }
    }

    // ── Browse new path ───────────────────────────────────────────────────────

    private void btnBrowseNewPath_Click(object sender, EventArgs e)
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Select new service path",
            SelectedPath = txtNewPath.Text.Trim().Length > 0
                ? txtNewPath.Text.Trim()
                : (_selected?.PhysicalPath ?? "")
        };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            txtNewPath.Text = dlg.SelectedPath;
            // Auto-read DB from new path's web.config
            var db = IisHelper.ReadDatabaseFromWebConfig(dlg.SelectedPath);
            if (!string.IsNullOrWhiteSpace(db))
                txtNewDb.Text = db;
        }
    }

    // ── Update / Restore ─────────────────────────────────────────────────────

    private async void btnChange_Click(object sender, EventArgs e)
    {
        if (_selected == null) { ShowWarn("Please select an application."); return; }

        var newDb = txtNewDb.Text.Trim();
        if (string.IsNullOrWhiteSpace(newDb))
        {
            ShowWarn("Please enter a new DB name.");
            return;
        }

        var primary = WebConfigConnStrings.PickPrimary(_selected.ConnStrings);
        if (primary == null)
        {
            ShowWarn(_selected.ConfigPath == null
                ? $"{_selected.Display} has no Web.config — there is nothing to update."
                : $"{Path.GetFileName(_selected.ConfigPath)} holds no connection string.");
            return;
        }

        // Only the primary entry is rewritten. Anything else needs Switch Environment,
        // where each connection string gets its own target.
        var others = _selected.ConnStrings.Where(c => c != primary).ToList();
        var othersNote = others.Count == 0
            ? ""
            : "\n\nLeft untouched (use Switch Environment for these):\n" +
              string.Join("\n", others.Select(c => $"   • {c.Label} = {c.Database}"));

        var confirmMsg =
            $"Update DB for: {_selected.Display}\n\n" +
            $"• Connection string: {primary.Label}\n" +
            $"• Current DB: {(primary.Database.Length > 0 ? primary.Database : "(none)")}\n" +
            $"• New DB: {newDb}\n" +
            $"• Config: {_selected.ConfigPath}\n" +
            othersNote +
            $"\n\nThe Web.config is backed up first, then app pool '{_selected.AppPoolName}' is recycled. Continue?";

        if (MessageBox.Show(confirmMsg, "Confirm Update DB",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SetBusy(true, "Updating DB...");
        try
        {
            IisLocalStore.SaveSnapshot(_selected);

            var result = await Task.Run(() => IisHelper.SetConnStringInWebConfig(
                _selected.PhysicalPath, primary.Kind, primary.Name, null, newDb));

            if (!result.Success)
            {
                // A silent no-op here used to report success and restart IIS anyway,
                // leaving the service on the old database.
                ShowError("DB was NOT updated:\n\n" + (result.Error ?? "unknown error"));
                SetStatus("✘ DB not updated.");
                return;
            }

            SetStatus($"Recycling app pool '{_selected.AppPoolName}'...");
            var poolLog = await IisHelper.RecycleAppPoolsAsync(new[] { _selected.AppPoolName });

            SetStatus($"✔ DB updated: {result.OldDatabase} → {result.NewDatabase}");
            MessageBox.Show(
                $"DB updated: {result.OldDatabase} → {result.NewDatabase}\n\n" +
                $"Backup: {result.BackupPath}\n" +
                string.Join("\n", poolLog),
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error updating DB:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    private async void btnChangePath_Click(object sender, EventArgs e)
    {
        if (_selected == null) { ShowWarn("Please select an application."); return; }

        var newPath = txtNewPath.Text.Trim();
        if (string.IsNullOrWhiteSpace(newPath))
        {
            ShowWarn("Please select a new path first.");
            return;
        }

        if (newPath.Equals(_selected.PhysicalPath, StringComparison.OrdinalIgnoreCase))
        {
            ShowWarn("New path is the same as the current path.");
            return;
        }

        var confirmMsg =
            $"Update Patch for: {_selected.SiteName}{_selected.AppPath}\n\n" +
            $"• Old path: {_selected.PhysicalPath}\n" +
            $"• New path: {newPath}\n\n" +
            "Will backup current snapshot and restart IIS. Continue?";

        if (MessageBox.Show(confirmMsg, "Confirm Update Patch",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        SetBusy(true, "Updating Patch...");
        try
        {
            IisLocalStore.SaveSnapshot(_selected);

            await Task.Run(() =>
                IisHelper.SetPhysicalPath(_selected.SiteName, _selected.AppPath, newPath));

            SetStatus("Restarting IIS...");
            await IisHelper.RestartIisAsync();

            SetStatus($"✔ Patch updated successfully → {newPath}");
            MessageBox.Show("Patch updated successfully!\nIIS has been restarted.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error updating Patch:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    private async void btnResetDb_Click(object sender, EventArgs e)
    {
        if (_selected == null) { ShowWarn("Please select an application."); return; }

        var snap = IisLocalStore.GetSnapshot(_selected.SiteName, _selected.AppPath);
        if (snap == null)
        {
            ShowWarn("No snapshot found to restore.");
            return;
        }

        // An empty snapshot DB would be written back as "Initial Catalog=", which kills the service.
        if (string.IsNullOrWhiteSpace(snap.Database))
        {
            ShowWarn(
                $"The snapshot for {_selected.Display} recorded no database name, so there is " +
                "nothing to restore. Set the database explicitly instead.");
            return;
        }

        var confirmMsg =
            $"Restore DB from snapshot saved at {snap.SavedAt:dd/MM/yyyy HH:mm}?\n\n" +
            $"• DB: {snap.Database}\n" +
            $"• Snapshot path: {snap.PhysicalPath}\n\n" +
            $"The Web.config is backed up first, then app pool '{_selected.AppPoolName}' is recycled. Continue?";

        if (MessageBox.Show(confirmMsg, "Confirm Restore DB",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        SetBusy(true, "Restoring DB...");
        try
        {
            var result = await Task.Run(() =>
                IisHelper.SetDatabaseInWebConfig(_selected.PhysicalPath, snap.Database));

            if (!result.Success)
            {
                ShowError("DB was NOT restored:\n\n" + (result.Error ?? "unknown error"));
                SetStatus("✘ DB not restored.");
                return;
            }

            SetStatus($"Recycling app pool '{_selected.AppPoolName}'...");
            var poolLog = await IisHelper.RecycleAppPoolsAsync(new[] { _selected.AppPoolName });

            SetStatus($"✔ DB restored: {result.OldDatabase} → {result.NewDatabase}");
            MessageBox.Show(
                $"DB restored: {result.OldDatabase} → {result.NewDatabase}\n\n" +
                $"Backup: {result.BackupPath}\n" +
                string.Join("\n", poolLog),
                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error restoring DB:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    private async void btnResetPath_Click(object sender, EventArgs e)
    {
        if (_selected == null) { ShowWarn("Please select an application."); return; }

        var defPath = IisDefaultPathStore.GetDefaultPath(_selected.SiteName, _selected.AppPath);
        if (string.IsNullOrWhiteSpace(defPath))
        {
            ShowWarn($"No default path defined for {_selected.SiteName}{_selected.AppPath}.");
            return;
        }

        static string Norm(string p) => p.TrimEnd('\\', '/');
        if (Norm(defPath).Equals(Norm(_selected.PhysicalPath), StringComparison.OrdinalIgnoreCase))
        {
            ShowWarn("Current path already matches the default.");
            return;
        }

        var confirmMsg =
            $"Reset path to DEFAULT for: {_selected.SiteName}{_selected.AppPath}\n\n" +
            $"• Current path: {_selected.PhysicalPath}\n" +
            $"• Default path: {defPath}\n\n" +
            "Will backup current snapshot and restart IIS. Continue?";

        if (MessageBox.Show(confirmMsg, "Confirm Reset Path",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        SetBusy(true, "Resetting path to default...");
        try
        {
            IisLocalStore.SaveSnapshot(_selected);

            await Task.Run(() =>
                IisHelper.SetPhysicalPath(_selected.SiteName, _selected.AppPath, defPath));

            SetStatus("Restarting IIS...");
            await IisHelper.RestartIisAsync();

            SetStatus($"✔ Path reset to default → {defPath}");
            MessageBox.Show("Path reset to default successfully!\nIIS has been restarted.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error resetting path:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    private async void btnRestorePatch_Click(object sender, EventArgs e)
    {
        if (_selected == null) { ShowWarn("Please select an application."); return; }

        var snap = IisLocalStore.GetSnapshot(_selected.SiteName, _selected.AppPath);
        if (snap == null)
        {
            ShowWarn("No snapshot found to restore.");
            return;
        }

        if (snap.PhysicalPath.Equals(_selected.PhysicalPath, StringComparison.OrdinalIgnoreCase))
        {
            ShowWarn("Current path already matches the snapshot.");
            return;
        }

        var confirmMsg =
            $"Restore Patch from snapshot saved at {snap.SavedAt:dd/MM/yyyy HH:mm}?\n\n" +
            $"• Current path: {_selected.PhysicalPath}\n" +
            $"• Snapshot path: {snap.PhysicalPath}\n\n" +
            "Will restart IIS. Continue?";

        if (MessageBox.Show(confirmMsg, "Confirm Restore Patch",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        SetBusy(true, "Restoring Patch...");
        try
        {
            await Task.Run(() =>
                IisHelper.SetPhysicalPath(snap.SiteName, snap.AppPath, snap.PhysicalPath));

            SetStatus("Restarting IIS...");
            await IisHelper.RestartIisAsync();

            SetStatus($"✔ Patch restored successfully → {snap.PhysicalPath}");
            MessageBox.Show("Patch restored successfully!\nIIS has been restarted.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error restoring Patch:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    private async void btnRestartIis_Click(object sender, EventArgs e)
    {
        var confirmMsg =
            "Restart IIS now?\n\n" +
            "All IIS applications on this machine will be temporarily affected.";

        if (MessageBox.Show(confirmMsg, "Confirm Restart IIS",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        SetBusy(true, "Restarting IIS...");
        try
        {
            await IisHelper.RestartIisAsync();
            SetStatus("✔ IIS restarted successfully.");
            MessageBox.Show("IIS restarted successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await RefreshSelectedEntry();
        }
        catch (Exception ex)
        {
            ShowError("Error restarting IIS:\n" + ex.Message);
            SetStatus("Error.");
        }
        finally { SetBusy(false); refreshDgv(); }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Reloads after a write; the other tabs then reload too when next opened.</summary>
    private async Task RefreshSelectedEntry(bool markOthersStale = true)
    {
        if (markOthersStale) MarkOthersStale(pnlPageApps);
        _apps = await Task.Run(IisHelper.GetApplications);
        BindGrid();

        if (_selected != null)
        {
            var refreshed = _apps.FirstOrDefault(a =>
                a.SiteName == _selected.SiteName && a.AppPath == _selected.AppPath);
            if (refreshed != null)
            {
                _selected = refreshed;
                PopulateDetail(_selected);
            }
        }
    }

    private void SetBusy(bool busy, string? msg = null)
    {
        AppBusyState.IsBusy = busy;
        progressBar.Visible = busy;
        btnRefresh.Enabled = !busy;
        btnChange.Enabled = !busy;
        btnResetDb.Enabled = !busy;
        btnChangePath.Enabled = !busy;
        btnResetPath.Enabled = !busy;
        btnRestorePatch.Enabled = !busy;
        btnRestartIis.Enabled = !busy;
        if (msg != null) SetStatus(msg);
    }

    private void SetStatus(string msg)
    {
        lblStatus.Text = msg;
        lblStatus.ForeColor = msg.StartsWith("✔")
            ? System.Drawing.Color.Green
            : msg.StartsWith("Error") || msg.StartsWith("✘")
                ? System.Drawing.Color.Red
                : System.Drawing.Color.DarkGray;
    }

    /// <summary>Rebinds the grid and applies the column widths. Database lists EVERY connection
    /// string of the app, so a second one cannot sit there unnoticed.</summary>
    private void BindGrid()
    {
        // Rebinding fires SelectionChanged (selects row 0) — remember the real selection first.
        var keep = _selected;

        if (_sortColumn != null)
        {
            Func<IisAppEntry, string> key = _sortColumn switch
            {
                "Site"         => a => a.SiteName,
                "App"          => a => a.AppPath,
                "AppPoolName"  => a => a.AppPoolName,
                "PhysicalPath" => a => a.PhysicalPath,
                "Database"     => a => a.DatabaseSummary,
                _              => a => a.SiteName
            };
            _apps = (_sortAsc
                    ? _apps.OrderBy(a => key(a) ?? "", StringComparer.OrdinalIgnoreCase)
                    : _apps.OrderByDescending(a => key(a) ?? "", StringComparer.OrdinalIgnoreCase))
                .ToList();
        }

        dgvApps.DataSource = null;
        dgvApps.DataSource = _apps.Select(a => new
        {
            Site = a.SiteName,
            App = a.AppPath,
            a.AppPoolName,
            PhysicalPath = a.PhysicalPath,
            Database = a.DatabaseSummary
        }).ToList();

        refreshDgv();

        // Sort arrows (Programmatic = header click is handled by us, glyph shown).
        foreach (DataGridViewColumn col in dgvApps.Columns)
        {
            col.SortMode = DataGridViewColumnSortMode.Programmatic;
            col.HeaderCell.SortGlyphDirection = col.Name == _sortColumn
                ? (_sortAsc ? SortOrder.Ascending : SortOrder.Descending)
                : SortOrder.None;
        }

        // Put the selection back on the same app (by site + path), not on whatever row 0 is now.
        if (keep != null)
        {
            var idx = _apps.FindIndex(a => a.SiteName == keep.SiteName && a.AppPath == keep.AppPath);
            if (idx >= 0 && idx < dgvApps.Rows.Count)
            {
                dgvApps.ClearSelection();
                dgvApps.Rows[idx].Selected = true;
                dgvApps.CurrentCell = dgvApps.Rows[idx].Cells[0];
                _selected = _apps[idx];
            }
        }
    }

    /// <summary>Header click: sort by that column; clicking the same column again flips direction.</summary>
    private void dgvApps_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.ColumnIndex < 0) return;
        var name = dgvApps.Columns[e.ColumnIndex].Name;
        _sortAsc = name == _sortColumn ? !_sortAsc : true;
        _sortColumn = name;
        BindGrid();
    }

    private void refreshDgv()
    {
        if (dgvApps.Columns.Count == 0) return;

        dgvApps.Columns["Site"].Width = 160;
        dgvApps.Columns["App"].Width = 100;
        dgvApps.Columns["AppPoolName"].Width = 150;
        dgvApps.Columns["PhysicalPath"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        dgvApps.Columns["Database"].Width = 200;
    }

    private static void ShowError(string msg) =>
        MessageBox.Show(msg, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private static void ShowWarn(string msg) =>
        MessageBox.Show(msg, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
