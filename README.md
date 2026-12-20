# Shuffle Memory for Dota 2 · Midway of Madness

Shuffle Memory is a standalone Windows overlay for the **Mystery Shuffle** sideshow in **Midway of Madness**. It remembers prizes while they’re visible, follows the moving lids and keeps a colored square over each tracked box. You choose which boxes to open.

**[Download the Windows beta](https://github.com/wilfredting/shuffle-memory/releases)** · [Report an issue](https://github.com/wilfredting/shuffle-memory/issues)

## Get started

1. Download the **win-x64.zip** under Assets, extract it and open **ShuffleMemory.exe**. The beta is unsigned. You can also build from source.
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

## Compatibility and limits

- Target platform is 64-bit Windows 10 or 11 with .NET Framework 4.8. No installer, account, API key, OCR pack or game configuration is required.
- Start with 16:9 and the standard English HUD. Other aspect ratios, including ultrawide, are experimental. The app uses the client area and checks for a centered 16:9 picture. Exclusive fullscreen can prevent capture or drawing.
- This is a beta. Occlusion, particles, skipped frames, unusual camera settings, custom HUDs and changes to the game can cause missing or misplaced markers. A solid outline cannot guarantee a prize.
- If no squares appear, check the status in the app, turn off other trackers, return to Dota and wait for the next reveal. To report an issue, include the resolution, display mode, HUD language and what happened.

## Privacy and game rules

While Dota is in front, Shuffle Memory checks a small on-screen HUD area for the event. During the event it reads the upper part of the game window. Processing stays in memory. The app saves no screenshots, sends no network requests, reads no game memory and sends no gameplay input.

This is an unofficial community project. Valve has not endorsed it. Review [Steam’s rules on cheating and automation](https://store.steampowered.com/subscriber_agreement/?l=english#4) before use. No guarantee of permission or account safety is made.

## Build and test

In Windows PowerShell, from the repository root, run

```powershell
.\build.ps1
```

The script compiles the source and tests with the .NET Framework compiler on Windows. It runs synthetic reveal, crossing, dropout, exit and resolution checks before producing `build\ShuffleMemory.exe`, a portable ZIP and its SHA-256 checksum in `Release\`. It downloads no dependencies.

Run `.\build.ps1 -WindowTest` on a Windows desktop to also check the dashboard, pause and resume controls, negative monitor coordinates and click-through overlay. This check opens hidden test windows and can report the running Dota window size. It does not capture gameplay.

The [MIT license](LICENSE) covers the project’s code. Dota 2 belongs to Valve. No game artwork is distributed.
