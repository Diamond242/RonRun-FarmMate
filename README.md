# FarmMate for ROB RUN

FarmMate is an open-source Windows companion that tracks greenhouse harvests in ROB RUN. Select your grow-table modules, log a harvest, and FarmMate counts down to the next one. It runs in the Windows notification area and can show a compact vertical floating timer while you play.

## Quick start

1. Start FarmMate. The interface opens in Persian by default. Select **English** on the dashboard to switch languages.
2. Select the fan, water pump, and UV lamp installed on your tables. Use **Growth settings** to change the base time, module bonuses, or harvest shortcut.
3. After harvesting the last plant in the group, select **Log harvest** or press **Alt + G** to queue the next cycle. The floating timer shows your shortcut beneath the countdown and a three-second progress bar when you log a harvest. Click the cancellation message before the bar fills to keep the current timer. If a cycle is already underway, use **Adjust timer** to enter the remaining time.
4. Right-click the floating timer or the notification-area icon to open the quick menu. Drag the four-arrow handle at the top of the floating timer to move it. The position is saved when you release the mouse. You can hide the timer from the quick menu. Its window works best in windowed or borderless mode.

FarmMate uses one shared timer for tables with the same setup. It calculates the next cycle from a configurable base duration divided by one plus the combined growth bonuses. The defaults use 60 minutes and bonuses of 12%, 14%, and 24%, yielding a 40-minute cycle with all three modules enabled. The deadline is saved locally and the timer waits for a manual harvest confirmation after it reaches zero.

## Privacy and game interaction

FarmMate uses the Windows clock and the timing details you enter. It does not read the game's process, memory, files, or screen, send input to the game, or collect personal or system data. Settings and the harvest deadline are stored in `%LOCALAPPDATA%\FarmMate\settings.json`. The configurable shortcut is registered with Windows. FarmMate is an independent project and is not affiliated with Kefir.

## Build from source

Install the .NET 10 SDK on Windows, then run these commands from the repository root.

```powershell
dotnet build FarmMate.csproj -c Release
dotnet run --project FarmMate.csproj
```

To package the application for machines with the .NET 10 Windows Desktop Runtime:

```powershell
dotnet publish FarmMate.csproj -c Release -o publish
```

## Developer and license

Developed by Vahid. [Website](https://vahid.top)

The source code and FarmMate application icon are available under the [MIT License](LICENSE). The ROB RUN module artwork in `modules.png` is game imagery and is excluded from that license.
