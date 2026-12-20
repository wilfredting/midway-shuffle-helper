# Midway Shuffle Helper

Midway Shuffle Helper is a standalone Windows overlay for the **Mystery Shuffle** sideshow in **Dota 2’s Midway of Madness**. It remembers prizes while they’re visible, follows the moving lids and keeps a colored square over each tracked box. You choose which boxes to open.

**[Download the Windows beta](https://github.com/wilfredting/midway-shuffle-helper/releases)** · [Report an issue](https://github.com/wilfredting/midway-shuffle-helper/issues)

## Requirements

- A PC running **64-bit Windows 10 or 11**.
- [Steam for Windows](https://store.steampowered.com/about/) and [Dota 2](https://store.steampowered.com/app/570/Dota_2/) with **Midway of Madness** available.
- **.NET Framework 4.8 or later**. If Windows already has it, skip this step. Otherwise use [Microsoft’s 4.8 runtime installer](https://dotnet.microsoft.com/en-us/download/dotnet-framework/thank-you/net48-web-installer).

Midway Shuffle Helper needs no separate guide app, developer tools, API key or OCR downloads.

## Get started

1. Under **Assets**, download **Midway-Shuffle-Helper-…-win-x64.zip**. Extract all files to a permanent folder you can write to, such as `Documents\Midway Shuffle Helper`. Open **MidwayShuffleHelper.exe** from that folder. Running it inside a ZIP can put it in a temporary directory. This beta is unsigned. You can also build from source.
2. Set Dota 2 to **borderless** or **windowed** and use the default camera. The app detects the game window and its resolution automatically. You can minimize the app.
3. Focus Dota before **Remember…** appears. Keep the entire board visible from the reveal through your last pick. The squares appear automatically and let clicks pass through.
4. Use **Pause tracking** or the shortcut shown in the app to clear the squares. The shortcut is **Ctrl + Alt + F11**, with **Ctrl + Shift + F11** as a fallback. Close the app to exit.

| Marker | Meaning |
| --- | --- |
| 🟨 Yellow | Big coin |
| 🟦 Blue | Book |
| 🟥 Pink-red | Heart |
| Dashed outline | The tracker may have missed part of a swap. |
| No marker | Small coin or a prize the tracker could not identify. |

**If the reveal was missed, the tracker cannot recover prizes from closed boxes.** Switching away from Dota, moving or resizing its window, or pausing clears the board. For replays, use the player camera at 1× and start before the reveal.

## Updates

**On Beta 3 or earlier?** Close the old app and follow step 1 once to get the updater.

**On Beta 4?** Use **Check for updates** to get the renamed app. The extra `Shuffle-Memory-…` download is for Beta 4's updater. In-place updates keep the old filename so existing shortcuts still work. For the new filename and Windows product name, follow step 1.

From Beta 4, select **Check for updates**. Enable **Check GitHub at startup** for an automatic check when you open the app. This is off by default. Beta builds include newer beta releases in their checks.

When a newer version is available, choose **Install update**. Midway Shuffle Helper checks the ZIP against GitHub’s SHA-256 digest and verifies the executable’s product and version before replacing it. It keeps a copy of the previous executable ending in `.bak` alongside the new one. Click **Restart now** when you're ready, or reopen the app later. You can remove the backup after confirming the new version works.

If the app runs from a temporary folder or cannot replace the executable, use **Save update ZIP…**. Close the app and extract the ZIP into a permanent folder. You can always download the package manually from [Releases](https://github.com/wilfredting/midway-shuffle-helper/releases).

## Compatibility and limits

- Start with 16:9 and the standard English HUD. Other aspect ratios, including ultrawide, are experimental. The app uses the client area and checks for a centered 16:9 picture. Exclusive fullscreen can prevent capture or drawing.
- This is a beta. Occlusion, particles, skipped frames, unusual camera settings, custom HUDs and changes to the game can cause missing or misplaced markers. A solid outline cannot guarantee a prize.
- If no squares appear, check the status in the app, turn off other trackers, return to Dota and wait for the next reveal. To report an issue, include the resolution, display mode, HUD language and what happened.

## Privacy and game rules

While Dota is in front, Midway Shuffle Helper checks a small on-screen HUD area for the event. During the event it reads the upper part of the game window. Processing stays in memory. The app saves no screenshots, reads no game memory and sends no gameplay input.

Tracking works offline. Only update checks and downloads contact GitHub. Those requests include no gameplay data or screenshots. The startup preference is stored locally under `%LOCALAPPDATA%\ShuffleMemory`.

This is an unofficial community project. Valve has not endorsed it. Review [Steam’s rules on cheating and automation](https://store.steampowered.com/subscriber_agreement/?l=english#4) before use. No guarantee of permission or account safety is made.

## Build and test

In Windows PowerShell, from the repository root, run

```powershell
.\build.ps1
```

The script compiles the source and tests with the .NET Framework compiler on Windows. It runs synthetic reveal, crossing, dropout, exit and resolution checks, plus offline tests of release selection, ZIP verification, installation and backup. It produces `build\MidwayShuffleHelper.exe`, a portable ZIP and its SHA-256 checksum in `Release\`. It downloads no dependencies.

For releases that support upgrades from Beta 4, run `.\build.ps1 -Beta4Update` to also package the old filenames and product metadata required by that updater. Upload both packages to the same release.

Run `.\build.ps1 -WindowTest` on a Windows desktop to also check the dashboard, pause and resume controls, negative monitor coordinates and click-through overlay. This check opens hidden test windows and can report the running Dota window size. It does not capture gameplay.

The [MIT license](LICENSE) covers the project’s code. Dota 2 belongs to Valve. No game artwork is distributed.
