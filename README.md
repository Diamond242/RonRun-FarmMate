# FarmMate for ROB RUN

[راهنمای فارسی و آموزش نصب و استفاده](README.fa.md)

FarmMate is an open-source Windows companion that tracks greenhouse harvests in ROB RUN. Select your grow-table modules, log a harvest, and FarmMate counts down to the next one. It runs in the Windows notification area and can show a compact vertical floating timer while you play.

## Install on Windows

Download the **Setup.exe** installer from [GitHub Releases](https://github.com/Diamond242/RonRun-FarmMate/releases/latest) and run it on Windows x64. The installer includes the .NET runtime. Exit an older copy from the tray before switching versions. Existing settings and the previous timer carry over to the first table.

## Quick start

1. Start FarmMate. The interface opens in Persian by default. Select **English** on the dashboard to switch languages.
2. Use **Add table** to name each group of tables. One timer is enough for tables with identical modules. Select the fan, water pump, and UV lamp installed on your tables. Use **Growth settings** to change the base time, module bonuses, or harvest shortcut.
3. After harvesting the last plant in the group, select **Log harvest** or press **Alt + G** to queue the next cycle. The floating timer shows your shortcut beneath the countdown and a three-second progress bar when you log a harvest. Click the cancellation message before the bar fills to keep the current timer. If a cycle is already underway, use **Adjust timer** to enter the remaining time.
4. Right-click the floating timer or the notification-area icon to open the quick menu. Drag the four-arrow handle at the top of the floating timer to move it. The position is saved when you release the mouse. You can hide the timer from the quick menu. Its window works best in windowed or borderless mode.

FarmMate supports up to 12 named timers. The floating panel shows the earliest harvest first, with unstarted tables last. The shortcut targets the first row, while the dashboard button targets the selected table. Once the reset is confirmed, the rows are sorted again. It calculates the next cycle from a configurable base duration divided by one plus the combined growth bonuses. The defaults use 60 minutes and bonuses of 12%, 14%, and 24%, yielding a 40-minute cycle with all three modules enabled. Changing modules recalculates the remaining time for that table while preserving its growth progress. The next cycle uses the latest settings. The deadline is saved locally and the timer waits for a manual harvest confirmation after it reaches zero.

## Updates

The installed app checks public GitHub Releases on startup and every six hours. A tray notification announces new versions. Open **Updates** to install and restart, or enable automatic installation and restart. The app waits for an active harvest confirmation to finish before applying an update. Source builds open the release page.

## Privacy and game interaction

FarmMate uses the Windows clock and the timing details you enter. It does not read the game's process, memory, files, or screen, send input to the game, or collect personal or system data. Settings and the harvest deadline are stored in `%LOCALAPPDATA%\FarmMate\settings.json`. The configurable shortcut is registered with Windows. Update checks contact GitHub for release metadata and packages. No harvest data is sent. FarmMate is an independent project and is not affiliated with Kefir.

## Build from source

Install the .NET 10 SDK on Windows, then run these commands from the repository root.

```powershell
dotnet build FarmMate.csproj -c Release
dotnet run --project FarmMate.csproj
```

To prepare a self-contained Windows build for Velopack:

```powershell
dotnet publish FarmMate.csproj -c Release -r win-x64 --self-contained -o publish
```

## Publishing a release

Use the same Velopack version as the project package reference. Build into a fresh publish folder, then package with the same ID and Windows channel for every release.

```powershell
dotnet tool install --global vpk --version 1.2.161
$version = ([xml](Get-Content FarmMate.csproj -Raw)).Project.PropertyGroup.Version
vpk pack --packId FarmMate.RobRun --packTitle FarmMate --packAuthors Vahid --packVersion $version --packDir publish --mainExe FarmMate.exe --runtime win-x64 --icon FarmMate.ico --outputDir Releases
```

Create a public, stable GitHub release tagged with the version prefixed by `v`. Attach the installer, full package and `releases.win.json` together. The app reads the Windows feed from GitHub Releases. Keep the package ID and channel consistent across versions.

## Developer and license

Developed by Vahid. [Website](https://vahid.top)

The source code and FarmMate application icon are available under the [MIT License](LICENSE). The ROB RUN module artwork in `modules.png` is game imagery and is excluded from that license.
