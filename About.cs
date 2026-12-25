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

        AddAboutText(about, 159, 206, T(
            "۱. برای میزهای با ماژول‌های یکسان، یک میز کافی است. با «افزودن میز» نام و ماژول‌های هر گروه را تعیین کنید.\n" +
            "۲. برای شروع هر میز «برداشت کردم» را بزنید یا زمان باقی‌مانده را از «اصلاح زمان» وارد کنید.\n" +
            "۳. نزدیک‌ترین برداشت بالای فهرست است. میان‌بر همان میز را ثبت می‌کند. برای لغو، تا سه ثانیه روی پیام کلیک کنید.\n" +
            "۴. دستگیرهٔ بالای پنل را بکشید تا موقعیت ذخیره شود. برای منوی سریع روی پنل راست‌کلیک کنید.\n" +
            "۵. در «به‌روزرسانی» می‌توانید نصب خودکار و اجرای دوبارهٔ برنامه را فعال کنید.",
            "1. One timer is enough for tables with identical modules. Use Add table to name each group and select its modules.\n" +
            "2. Select Log harvest to start a table, or Adjust timer to enter its remaining time.\n" +
            "3. The shortcut targets the first table, with the nearest harvest. Click the message within three seconds to cancel.\n" +
            "4. Drag the top handle to move the panel. Right-click for the quick menu.\n" +
            "5. Enable automatic installation and restart in Updates."));

        var privacy = Put(about, new Label { RightToLeft = ReadingDirection },
            T("حریم خصوصی و نحوهٔ کار", "Privacy and game integration"), 24, 368, 478, 30, 12);
        privacy.ForeColor = mint;
        privacy.TextAlign = ContentAlignment.MiddleLeft;

        AddAboutText(about, 404, 118, T(
            "FarmMate با ساعت ویندوز و زمان‌هایی که وارد می‌کنید کار می‌کند. به پردازش، حافظه، فایل‌ها یا تصویر بازی دسترسی ندارد، ورودی به بازی نمی‌فرستد و دادهٔ شخصی یا سیستمی جمع‌آوری نمی‌کند. تنظیمات و زمان‌های برداشت روی دستگاه ذخیره می‌شوند. برنامه برای بررسی نسخهٔ جدید به گیت‌هاب متصل می‌شود.",
            "FarmMate uses the Windows clock and the timing details you enter. It does not read the game's process, memory, files, or screen, send input to the game, or collect personal or system data. Settings and harvest deadlines stay on this device. FarmMate contacts GitHub to check for updates."));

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
