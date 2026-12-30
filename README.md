# FarmMate for ROB RUN

**Which greenhouse table is ready next?** FarmMate keeps the answer visible while you play ROB RUN. It’s a free, open-source Windows app that tracks your harvest schedule in a compact floating panel. You choose each table’s equipment and tell FarmMate when you’ve harvested. It calculates the next cycle and keeps the nearest harvest at the top.

[Download for Windows x64](https://github.com/Diamond242/RonRun-FarmMate/releases/latest/download/FarmMate.RobRun-win-Setup.exe) · [Latest release](https://github.com/Diamond242/RonRun-FarmMate/releases/latest) · [راهنمای فارسی](README.fa.md)

## A harvest at a glance

<img src="docs/harvest-timers-en.png" alt="Three greenhouse timers sorted by harvest time. Table 1 has 42 seconds left, Greenhouse 2 12 minutes and Table 3 25 minutes." align="right" width="112">

In this example, **Table 1** is 42 seconds from harvest. The countdown turns yellow in the final minute. When it reaches zero, the timer waits for you to harvest.

After picking the last plant in Table 1, press **Alt + G**. You have three seconds to cancel. Once Table 1 starts its next 30-minute cycle, **Greenhouse 2** moves to the top with just under 12 minutes remaining.

You can see the next harvest without opening the dashboard. If you harvest a different table first, select it in the dashboard and click **Log harvest**.

<br clear="all">

## What FarmMate can do

| Feature | How it helps |
| --- | --- |
| **Up to 12 named timers** | Give each table or group a name and its own harvest time. Tables with identical modules that you harvest together can share one timer. |
| **Equipment-based timing** | Select the fan, water pump and UV lamp for each table. Adjust the shared base time and time reductions to match your game. |
| **Live recalculation** | Change equipment during a cycle and the remaining time adjusts immediately, preserving growth progress. A table that is already ready stays ready. |
| **A slim floating panel** | See all timers in harvest order, with unstarted tables last. Drag the top handle to move the panel, or hide it from the right-click menu. |
| **Quick harvest controls** | Use the configurable shortcut for the first row, click a ready timer, or log a specific table from the dashboard. A three-second progress bar gives you time to cancel. |
| **Local progress** | The app saves each deadline and the panel position. When you reopen it, the remaining time reflects the time that passed while it was closed. |
| **Persian and English** | Switch the interface and built-in guide from the dashboard. Persian is the default. |
| **Updates from GitHub** | The installed app announces new releases. Choose when to install or enable automatic installation and restart. |

### How the timer calculates growth

With the default settings, a cycle takes **60 minutes** without equipment. The fan, water pump and UV lamp reduce the base time by 12%, 14% and 24% respectively. With all three, the total reduction is 50%, so the cycle takes **30 minutes** (60 × 0.5).

If a table is halfway through a 60-minute cycle when you enable all three modules, FarmMate changes the remaining time from 30 to **15 minutes**. You can also enter the remaining time manually to match the game.

FarmMate runs in the Windows notification area and uses the Windows clock. It reads no game data and sends no input to ROB RUN. The shortcut records a harvest in FarmMate after you perform it in the game.

## Install on Windows

Download the **Setup.exe** installer from [GitHub Releases](https://github.com/Diamond242/RonRun-FarmMate/releases/latest) and run it on Windows x64. The installer includes the .NET runtime. Exit an older copy from the tray before switching versions. Existing settings and the previous timer carry over to the first table.

## Quick start

1. Start FarmMate. The interface opens in Persian by default. Select **English** on the dashboard to switch languages.
2. Use **Add table** to name each group of tables. One timer is enough for tables with identical modules. Select the fan, water pump, and UV lamp installed on your tables. Use **Growth settings** to change the base time, module reductions, or harvest shortcut.
3. After harvesting the last plant in the group, select **Log harvest** or press **Alt + G** to queue the next cycle. The floating timer shows your shortcut beneath the countdown and a three-second progress bar when you log a harvest. Click the cancellation message before the bar fills to keep the current timer. If a cycle is already underway, use **Adjust timer** to enter the remaining time.
4. Right-click the floating timer or the notification-area icon to open the quick menu. Drag the four-arrow handle at the top of the floating timer to move it. The position is saved when you release the mouse. You can hide the timer from the quick menu. Its window works best in windowed or borderless mode.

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
