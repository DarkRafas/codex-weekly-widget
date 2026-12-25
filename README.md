# Codex Weekly Widget

Keep your weekly Codex usage and reset countdown on your Windows desktop. This unofficial widget reads local Codex session logs. It makes no network requests and needs no API key.

![Widget showing sample usage of 42 percent](preview.png)

## Get started

1. [Download CodexWidget.exe from the latest release](https://github.com/DarkRafas/codex-weekly-widget/releases/latest/download/CodexWidget.exe) and save it in a permanent folder.
2. Run it on Windows 10 or 11 with .NET Framework 4.8. The executable is unsigned. You can compare its SHA-256 hash with the release notes using `Get-FileHash .\CodexWidget.exe` in PowerShell.
3. Use Codex on the same PC. The widget checks for new reports every 15 seconds and updates the countdown every second.

Drag the widget to move it. Open **•••** for always-on-top, startup, refresh, screen recovery, and alerts at 75%, 90% and 95%. Optional features start disabled. Alerts apply to newly reached thresholds. The bar turns orange at 75% and red at 90%.

Click **−** to hide the widget. Click its tray icon or run the executable again to restore it. Right-click the tray icon and choose **Exit** before replacing the executable.

## Data and limitations

The widget reads recent rollout JSONL files under `%USERPROFILE%\.codex\sessions` or `%CODEX_HOME%\sessions`. These files can contain private conversations. Please keep them out of issue reports. The widget saves preferences, window position, alert state and the last weekly reading in `%LOCALAPPDATA%\CodexWeeklyWidget\settings.json`.

It looks for a 10,080-minute Codex limit in either usage window. The reported timestamp shows how fresh the reading is. If the reset passes, the widget waits for a new report. Activity on other devices and account switches can leave an old reading on screen. Only recent logs and the last 4 MiB of each candidate file are checked. Some plans or client versions may omit these events. Changes to Codex log formats may break detection.

To uninstall, disable **Start with Windows**, exit, and delete the executable and settings folder.

## Build and test

From PowerShell on 64-bit Windows with the .NET Framework 4.8 compiler installed, run

```powershell
.\build.ps1
Start-Process .\CodexWidget.exe -ArgumentList '--test' -Wait -PassThru | Select-Object ExitCode
```

The smoke test uses synthetic data, checks weekly parsing, alert thresholds and expiry, and renders preview.png. Exit code 0 indicates success.

[MIT licensed](LICENSE). Independent project, unaffiliated with OpenAI.
