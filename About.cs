using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

partial class PanelForm
{
    private const string DeveloperWebsite = "https://vahid.top";
    private const string SourceRepository = "https://github.com/Diamond242/RonRun-FarmMate";

    private void ShowAbout()
    {
        using var about = CreateAbout();
        about.ShowDialog(this);
    }

    private Form CreateAbout()
    {
        var about = new Form
        {
            Text = T("راهنما و دربارهٔ FarmMate", "FarmMate Help and About"),
            Icon = Icon,
            BackColor = ink,
            ClientSize = new Size(526, 583),
            RightToLeft = ReadingDirection,
            RightToLeftLayout = !f.English,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false
        };

        var image = Put(about, new PictureBox(), "", 24, 20, 48, 48);
        image.Image = Icon.ToBitmap();
        image.SizeMode = PictureBoxSizeMode.Zoom;
        about.Disposed += (_, _) => image.Image.Dispose();

        var version = typeof(PanelForm).Assembly.GetName().Version.ToString(3);
        var title = Put(about, new Label(), $"FarmMate  {version}", 84, 16, 416, 30, 16);
        title.TextAlign = ContentAlignment.MiddleLeft;
        var subtitle = Put(about, new Label(), T("تایمر متن‌باز گلخانه برای ROB RUN   •   توسعه‌دهنده وحید",
            "Open-source greenhouse timer for ROB RUN   •   Vahid"), 84, 48, 416, 30, 10);
        subtitle.TextAlign = ContentAlignment.MiddleLeft;

        AddLink(about, "vahid.top", DeveloperWebsite, 24);
        AddLink(about, T("سورس در GitHub", "Source on GitHub"), SourceRepository, 153);

        var instructions = Put(about, new Label { RightToLeft = ReadingDirection },
            T("شروع کار", "Getting started"), 24, 124, 478, 30, 12);
        instructions.ForeColor = mint;
        instructions.TextAlign = ContentAlignment.MiddleLeft;

        AddAboutText(about, 159, 189, T(
            "۱. ماژول‌های نصب‌شده را انتخاب کنید. زمان پایه و درصدها از «تنظیمات رشد» قابل تغییرند.\n" +
            "۲. پس از برداشت آخرین گل، «برداشت کردم» را بزنید یا از میان‌بر استفاده کنید. برای چرخه‌ای که از قبل شروع شده، «اصلاح زمان» را بزنید.\n" +
            "۳. میان‌بر زیر تایمر دیده می‌شود. بعد از ثبت برداشت، نوار سه‌ثانیه‌ای پر می‌شود. برای لغو ریست، قبل از پر شدن نوار روی پیام کلیک کنید.\n" +
            "۴. دستگیرهٔ چهارجهتهٔ بالای تایمر شناور را بکشید. موقعیت با رها کردن ماوس ذخیره می‌شود. برای دیدن منوی سریع، روی تایمر یا آیکون کنار ساعت راست‌کلیک کنید.",
            "1. Select the installed modules. Use Growth settings to adjust the base time or bonuses.\n" +
            "2. Log the harvest after picking the last plant. Use Adjust timer to match a cycle already in progress.\n" +
            "3. The shortcut is shown beneath the timer. Logging a harvest starts a three-second bar. Click the message before the bar fills to cancel the reset.\n" +
            "4. Drag the four-arrow handle at the top to move the floating timer. Its position is saved when you release the mouse. Right-click the timer or tray icon for the quick menu."));

        var privacy = Put(about, new Label { RightToLeft = ReadingDirection },
            T("حریم خصوصی و نحوهٔ کار", "Privacy and game integration"), 24, 356, 478, 30, 12);
        privacy.ForeColor = mint;
        privacy.TextAlign = ContentAlignment.MiddleLeft;

        AddAboutText(about, 394, 120, T(
            "FarmMate با ساعت ویندوز و زمان‌هایی که وارد می‌کنید کار می‌کند. به پردازش، حافظه، فایل‌ها یا تصویر بازی دسترسی ندارد، ورودی به بازی نمی‌فرستد و دادهٔ شخصی یا سیستمی جمع‌آوری نمی‌کند. فقط تنظیمات و زمان برداشت روی همین دستگاه ذخیره می‌شوند.",
            "FarmMate uses the Windows clock and the timing details you enter. It does not read the game's process, memory, files, or screen, send input to the game, or collect personal or system data. Settings and the harvest deadline stay on this device."));

        var close = Put(about, new Button { DialogResult = DialogResult.OK }, T("بستن", "Close"), 24, 528, 478, 36);
        about.AcceptButton = close;
        about.CancelButton = close;
        return about;
    }

    private void AddAboutText(Form about, int y, int height, string text)
    {
        var label = Put(about, new Label { RightToLeft = ReadingDirection }, text, 24, y, 478, height, 10);
        label.Font = new Font("Segoe UI", 10, FontStyle.Regular);
        label.TextAlign = ContentAlignment.TopLeft;
    }

    private static void AddLink(Form about, string title, string url, int x)
    {
        var link = Put(about, new LinkLabel { LinkColor = mint, ActiveLinkColor = Color.White }, title, x, 82, 123, 30, 10);
        link.TextAlign = ContentAlignment.MiddleLeft;
        if (url == DeveloperWebsite)
            link.RightToLeft = RightToLeft.No;
        link.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                MessageBox.Show(about, url, title);
            }
        };
    }
}
