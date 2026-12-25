using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using Velopack;
using Velopack.Sources;

partial class PanelForm
{
    readonly System.Windows.Forms.Timer updateTimer = new() { Interval = 6 * 60 * 60 * 1000 };
    UpdateManager updater;
    UpdateInfo available;
    Button updates;
    ToolStripMenuItem updateItem;
    bool checking, installing;

    void StartUpdateChecks()
    {
        if (testMode) return;
        updater = new UpdateManager(new GithubSource(SourceRepository, null, false));
        tray.BalloonTipClicked += (_, _) => ShowUpdates();
        if (!updater.IsInstalled) return;
        updateTimer.Tick += async (_, _) => await CheckForUpdates(false);
        updateTimer.Start();
        _ = CheckForUpdates(false);
    }

    void RefreshUpdateLabel()
    {
        updates.Text = updateItem.Text = installing ? T("در حال دریافت…", "Downloading…")
            : available == null ? T("به‌روزرسانی", "Updates")
            : T("نسخهٔ جدید", "Update") + " " + available.TargetFullRelease.Version;
        updates.Enabled = updateItem.Enabled = !installing && !checking;
    }

    async Task CheckForUpdates(bool manual)
    {
        if (checking || installing) return;
        checking = true;
        RefreshUpdateLabel();
        try
        {
            var release = await updater.CheckForUpdatesAsync();
            if (IsDisposed) return;
            if (release == null)
            {
                available = null;
                if (manual) MessageBox.Show(this, T("آخرین نسخه نصب است.", "FarmMate is up to date."));
                return;
            }
            bool newVersion = available?.TargetFullRelease.Version != release.TargetFullRelease.Version;
            available = release;
            if (newVersion)
                tray.ShowBalloonTip(7000, "FarmMate " + release.TargetFullRelease.Version,
                    T("نسخهٔ جدید آماده است. برای جزئیات کلیک کنید.", "Update available. Click for details."), ToolTipIcon.Info);
            if (f.AutoUpdate && !manual) await InstallUpdate();
        }
        catch (Exception)
        {
            if (manual && !IsDisposed) MessageBox.Show(this, T("بررسی نسخه انجام نشد. اتصال به گیت‌هاب را بررسی کنید.",
                "Update check failed. Check your connection to GitHub."));
        }
        finally
        {
            checking = false;
            if (!IsDisposed) RefreshUpdateLabel();
        }
    }

    async void ShowUpdates()
    {
        if (checking || installing || !Enabled) return;
        Open();
        if (!updater.IsInstalled)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                SourceRepository + "/releases/latest") { UseShellExecute = true });
            return;
        }
        using var dialog = Dialog(T("به‌روزرسانی", "Updates"), 232);
        var auto = Put(dialog, new CheckBox { Checked = f.AutoUpdate, RightToLeft = ReadingDirection },
            T("نصب خودکار و اجرای دوبارهٔ برنامه", "Auto-install and restart FarmMate"),
            20, 92, 300, 38, 9);
        bool install = available != null;
        var caption = install ? T("دریافت و نصب نسخهٔ ", "Download and install ") + available.TargetFullRelease.Version
            : T("بررسی نسخهٔ جدید در گیت‌هاب", "Check for updates on GitHub");
        Put(dialog, new Label(), "FarmMate " + updater.CurrentVersion, 20, 10, 300, 28);
        Put(dialog, new Label { RightToLeft = ReadingDirection }, caption, 20, 42, 300, 42, 10);
        ((Button)dialog.AcceptButton).Text = install ? T("نصب", "Install") : T("بررسی", "Check");
        auto.CheckedChanged += (_, _) => { f.AutoUpdate = auto.Checked; Save(); };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!install) await CheckForUpdates(true);
        if (available == null || IsDisposed) return;
        if (install || MessageBox.Show(this, T("نسخهٔ جدید نصب شود؟ برنامه دوباره اجرا می‌شود.",
            "Install the new version and restart FarmMate?"), "FarmMate " + available.TargetFullRelease.Version,
            MessageBoxButtons.YesNo) == DialogResult.Yes)
            await InstallUpdate();
    }

    async Task InstallUpdate()
    {
        if (installing || available == null) return;
        installing = true;
        RefreshUpdateLabel();
        try
        {
            await updater.DownloadUpdatesAsync(available);
            while (!IsDisposed && (pendingTable != null || !Enabled)) await Task.Delay(250);
            if (IsDisposed) return;
            Save();
            tray.Visible = false;
            updater.ApplyUpdatesAndRestart(available.TargetFullRelease);
        }
        catch (Exception)
        {
            installing = false;
            if (IsDisposed) return;
            tray.Visible = true;
            RefreshUpdateLabel();
            tray.ShowBalloonTip(7000, "FarmMate", T("نصب انجام نشد. از منوی به‌روزرسانی دوباره تلاش کنید.",
                "Update failed. Retry from the Updates menu."), ToolTipIcon.Warning);
        }
    }
}
