using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class PanelForm
{
    readonly Dictionary<GrowTable, (Label Title, Button Timer)> rows = new();
    const int TitleHeight = 19;
    const int FloatingWidth = 112;
    const int GripHeight = 20;
    const int CountdownHeight = 31;
    const int ShortcutHeight = 21;
    const int ProgressHeight = 4;
    const int FloatingHeight = GripHeight + CountdownHeight + ShortcutHeight + ProgressHeight;

    void AddRow(GrowTable table)
    {
        var title = Put(bar, new Label { AutoEllipsis = true, BackColor = card }, "", 0, 0,
            FloatingWidth, TitleHeight, 8);
        var button = Put(bar, new Button { Padding = Padding.Empty }, "", 0, 0,
            FloatingWidth, CountdownHeight, 12);
        title.ContextMenuStrip = button.ContextMenuStrip = menu;
        button.Click += (_, _) =>
        {
            if (pendingTable == table) CancelReset();
            else if (pendingTable == null && table.Left(DateTime.UtcNow) <= 0) Record(table);
        };
        rows.Add(table, (title, button));
    }

    void RefreshOverlay(DateTime now)
    {
        foreach (var stale in rows.Keys.Except(f.Tables).ToArray())
        {
            rows[stale].Title.Dispose();
            rows[stale].Timer.Dispose();
            rows.Remove(stale);
        }
        bool multiple = f.Tables.Count > 1;
        int y = GripHeight;
        foreach (var table in f.Ordered())
        {
            if (!rows.ContainsKey(table)) AddRow(table);
            var (title, button) = rows[table];
            if (multiple)
            {
                title.Top = y;
                title.Text = TableTitle(table);
                title.RightToLeft = ReadingDirection;
                y += TitleHeight;
            }
            title.Visible = multiple;
            int left = table.Left(now);
            bool pending = pendingTable == table;
            bool active = pending || left <= 0;
            button.Top = y;
            button.Height = pending ? 48 : CountdownHeight;
            button.Font = active ? compactOverlayFont : countdownOverlayFont;
            button.Text = pending ? T("برای لغو ریست\nکلیک کنید", "Click to cancel\ntimer reset")
                : left < 0 ? T("شروع", "Start") : left == 0 ? T("برداشت کردم", "Log harvest") : Clock(left);
            button.AccessibleName = TableTitle(table) + " " + button.Text;
            button.ForeColor = active ? ink : left <= 60 ? Color.Gold : mint;
            button.BackColor = active ? mint : ink;
            y += button.Height;
            if (pending && resetAt is DateTime deadline)
            {
                resetTrack.Top = y;
                double progress = 1 - (deadline - now).TotalMilliseconds / ResetDelay.TotalMilliseconds;
                resetFill.Width = (int)Math.Round(resetTrack.Width * Math.Clamp(progress, 0, 1));
                resetFill.Left = f.English ? 0 : resetTrack.Width - resetFill.Width;
                y += ProgressHeight;
            }
        }
        resetTrack.Visible = pendingTable != null;
        shortcutBadge.Visible = registered && pendingTable == null;
        if (registered && pendingTable == null)
        {
            shortcutBadge.Top = y;
            shortcutBadge.Text = HotkeyChord;
            y += ShortcutHeight;
        }
        if (bar.Height != y)
        {
            bar.ClientSize = new Size(FloatingWidth, y);
            bar.Location = ClampBarLocation(bar.Location, Screen.FromRectangle(bar.Bounds).WorkingArea);
        }
        if (!f.Floating || !Enabled || (!multiple && f.Tables[0].End == null && pendingTable == null))
            bar.Hide();
        else if (!bar.Visible) bar.Show();
    }
}
