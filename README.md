# Codex Weekly Widget

[![Windows build](https://github.com/DarkRafas/codex-weekly-widget/actions/workflows/windows.yml/badge.svg?branch=main)](https://github.com/DarkRafas/codex-weekly-widget/actions/workflows/windows.yml)
[Download for Windows](https://github.com/DarkRafas/codex-weekly-widget/releases/latest) · [Privacy policy](#data-and-limitations) · [Code signing policy](#code-signing-policy)

Keep your weekly Codex usage and reset countdown on your Windows desktop. This unofficial widget reads local Codex session logs. Usage tracking works offline and needs no API key. Update checks contact GitHub.

![Widget showing sample usage of 42 percent](preview.png)

## Get started

1. [Download CodexWidget.exe from the latest release](https://github.com/DarkRafas/codex-weekly-widget/releases/latest/download/CodexWidget.exe) and save it in a permanent folder.
2. Run it on Windows 10 or 11 with .NET Framework 4.8. The executable is unsigned. You can compare its SHA-256 hash with the release notes using `Get-FileHash .\CodexWidget.exe` in PowerShell.
3. Use Codex on the same PC. The widget checks for new reports every 15 seconds and updates the countdown every second.

Drag the widget to move it. Open **•••** for always-on-top, startup, refresh, screen recovery, and alerts at 75%, 90% and 95%. Alerts, always-on-top and Windows startup start disabled. Alerts apply to newly reached thresholds. The bar turns orange at 75% and red at 90%.

Click **−** to hide the widget. Click its tray icon or run the executable again to restore it. Right-click the tray icon and choose **Exit** before replacing the executable.

## Data and limitations

### Privacy policy

The widget has no telemetry. Update checks send an HTTPS request to the public GitHub releases API with the widget version in the User-Agent. GitHub receives your IP address and request metadata. Approved downloads use GitHub release hosting. See the [GitHub privacy statement](https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement). No Codex logs, usage readings, settings or credentials are uploaded. It processes session files locally to find weekly usage events. Enabling **Start with Windows** adds the executable path to the current user's Windows startup registry entries. Disabling the option removes that entry.

The widget reads recent rollout JSONL files under `%USERPROFILE%\.codex\sessions` or `%CODEX_HOME%\sessions`. These files can contain private conversations. Please keep them out of issue reports. The widget saves preferences, window position, alert state and the last weekly reading in `%LOCALAPPDATA%\CodexWeeklyWidget\settings.json`.

It looks for a 10,080-minute Codex limit in either usage window. The reported timestamp shows how fresh the reading is. If the reset passes, the widget waits for a new report. Activity on other devices and account switches can leave an old reading on screen. Only recent logs and the last 4 MiB of each candidate file are checked. Some plans or client versions may omit these events. Changes to Codex log formats may break detection.

To uninstall, disable **Start with Windows**, exit, and delete the executable and settings folder.

## Updates

Starting with v1.1.0, the widget checks GitHub once per launch for a newer stable release. Use **••• → Check for updates** to check manually or turn off **Check on startup**. If GitHub is unavailable, usage tracking continues offline.

Choose **Yes** to download, verify, install and restart. Choose **No** to keep your current version without downloading the executable. The updater checks file size, the GitHub SHA-256 digest and the embedded version. Only approve updates if you trust this repository. A compromised release could contain both a malicious file and its matching checksum.

Use a folder you can write to. Each upgrade leaves a backup beside the executable ending in .bak. If the new version fails to start, exit the widget, move the new file aside and rename the most recent backup to the original filename. Settings are stored separately.

**Upgrading from v1.0.0?** Exit from the tray menu, replace the executable with the [latest release](https://github.com/DarkRafas/codex-weekly-widget/releases/latest) and start it again. This first upgrade is manual.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Waiting for a report | Use Codex locally, then choose **Refresh** from the widget menu. A weekly usage event must appear in the local logs before a percentage can be shown. |
| Reading looks out of date | Check **Reported**. The countdown runs locally even when usage reports stop. After a reset, the widget waits for a fresh reading. |
| Widget disappeared | Click the tray icon. If your monitor layout changed, right-click the icon and select **Move to primary screen**. |
| No alerts | Enable alerts before the next threshold and check Windows notification settings. Previously crossed thresholds are skipped. |

[Report a problem](https://github.com/DarkRafas/codex-weekly-widget/issues) with the widget version, Windows version and steps to reproduce. Omit logs, settings, account details and private screenshots.

## Code signing policy

**Versions 1.0.0 and 1.1.0 are unsigned.** We are preparing to apply for free code signing through [SignPath.io](https://about.signpath.io/) with a certificate from the [SignPath Foundation](https://signpath.org/). The project has not received approval. No signing integration is active.

[DarkRafas](https://github.com/DarkRafas) is the sole maintainer, committer, reviewer and release approver. There is no independent review step today. See the [privacy policy](#data-and-limitations) for details on local data handling.

### Verify a download

From the folder containing the downloaded executable, run these commands in PowerShell before opening it.

```powershell
Get-FileHash .\CodexWidget.exe -Algorithm SHA256
Get-AuthenticodeSignature .\CodexWidget.exe | Select-Object Status, SignerCertificate
```

Compare the full hash with the [release notes for your version](https://github.com/DarkRafas/codex-weekly-widget/releases). If it differs, do not run the file. A matching checksum confirms the file matches the published hash. It does not establish publisher identity. Expect **NotSigned** for v1.0.0 and v1.1.0.

## Build and test

From PowerShell on 64-bit Windows with the .NET Framework 4.8 compiler installed, run

```powershell
.\build.ps1
Start-Process .\CodexWidget.exe -ArgumentList '--test' -Wait -PassThru | Select-Object ExitCode
```

The smoke test uses synthetic data, checks weekly parsing, alert thresholds, expiry, release selection, checksum rejection and rollback, and renders preview.png. Exit code 0 indicates success.

### Continuous integration

[Windows build](https://github.com/DarkRafas/codex-weekly-widget/actions/workflows/windows.yml) runs on pushes to main, version tags starting with v, pull requests targeting main and manual dispatches. The [workflow](.github/workflows/windows.yml) compiles the widget on Windows Server 2022, runs the smoke test and checks for a newly rendered preview.

Each successful run keeps an unsigned executable, its SHA-256 checksum and the preview for 14 days. These are development builds. The workflow cannot publish releases or sign binaries. The original v1.0.0 release predates this workflow.

[MIT licensed](LICENSE). Independent project, unaffiliated with OpenAI.
