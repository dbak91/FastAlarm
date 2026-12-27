# Fast Alarm (`uk.co.dbak91.fastalarm`)

A lightweight, dark-themed Android alarm app built with .NET 10 MAUI and native Android APIs (`AlarmManager`, `ForegroundService`, `RemoteViews`, `TileService`), built specifically to fix the biggest daily annoyances in stock Google Clock on Pixel devices.

## Key Improvements over Stock Google Clock

* **Instant 0ms Stop (No 0.5–2s Lag)**
  Tapping **STOP** on the ringing notification synchronously kills `MediaPlayer` and `Vibrator` directly inside `AlarmReceiver.OnReceive` *before* tearing down the foreground service or notification — eliminating the 0.5–2 second audio tail/delay in Google Clock.
  Includes a custom notification layout with a full-width **STOP** button on top and a smaller **Snooze (9 min)** button directly underneath.
* **Better Clock Dial — Bigger Outer Ring for AM (`00–11`) + Instant Snap**
  In 24-hour mode, morning **AM hours (`00–11`) sit on the larger, easier-to-hit outer ring** (with `12–23` on the inner ring) rather than burying morning alarms inside. Selecting an hour **instantly snaps (0ms)** to the minute dial with zero radial sweep animation, fully dark-themed, with an optional direct keypad toggle (`⌨`).
* **Select / Delete All + Automatic Deduplication**
  Adding an alarm for an existing time and repeat schedule updates and re-enables it instead of stacking hundreds of duplicate alarms. Tap **Select** in the top bar for multi-select checkboxes, **Select All**, **Delete Selected**, and **Delete All**.
* **Default Custom MP3 Support**
  Set your own `.mp3` once under **Defaults** (persisted across reboots via Android's `TakePersistableUriPermission`) so every new alarm automatically uses it, with optional per-alarm overrides inside each expandable alarm card.
* **Pixel Quick Settings Tile**
  Includes a native `TileService` (**Fast Alarm**) for the Pixel top dropdown panel that shows the next alarm and lets you stop a ringing alarm in one tap.

## Replacing Pixel's Stock "Alarm" Quick Settings Tile

Android's built-in **Alarm** tile opens whichever app owns the next scheduled alarm (`AlarmManager.getNextAlarmClock()`), but **falls back to Google Clock whenever no alarm is currently enabled**.

To make your Pixel Quick Settings dropdown **always** open **Fast Alarm** (even when zero alarms are set — and let you tap the tile to stop a ringing alarm):

1. **Swipe down twice** from the top of your screen to open the full Quick Settings panel.
2. Tap the **Pencil (Edit)** icon in the bottom-right corner of the tiles grid.
3. **Remove the stock tile:** Press, hold, and drag Google's built-in **Alarm** tile down into the *"Hold and drag to add tiles"* section.
4. **Add Fast Alarm:** Scroll down the inactive tiles list, find **Fast Alarm** (custom alarm clock icon), and drag it up into your active tiles.
   * *Tip:* Place **Fast Alarm** in the **top 4 tiles** so it's visible on a single swipe down.
5. Tap **← Back** to save.

*(Optional: If you never use Google Clock at all, you can also go to **Settings → Apps → See all apps → Clock → Disable** so Android never falls back to it.)*

## Download & Install

Grab `FastAlarm-Signed.apk` (and `FastAlarm-Signed.apk.sha256`) from the [GitHub Releases](https://github.com/dbak91/FastAlarm/releases) page and sideload on any ARM64 Android device (Android 7.0+ / tested on Pixel 8a).

## Build from Source

```powershell
# Run unit tests
dotnet test Tests\FastAlarm.Tests.csproj

# Initialize local DPAPI-protected release keystore (first time only)
.\scripts\Initialize-ReleaseSigning.ps1

# Build signed ARM64 Release APK
.\scripts\Publish-Sideload.ps1 -RuntimeIdentifier android-arm64
```

## License

This project is licensed under the [MIT License](LICENSE) — free for anyone to use, modify, and distribute.
