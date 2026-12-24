<p align="center"><img src="docs/logo.png" width="88" alt="Salah icon: a gold crescent on night blue"></p>

<h1 align="center">Salah (صلاة)</h1>

<p align="center"><b>A prayer reminder for Windows that you can't miss, and that won't leave until you answer it.</b></p>

![The full-screen alert for Asr: 9 minutes left until Maghrib, go and pray now](docs/alert-asr.png)

When you're deep in work, a normal notification slides in, slides out, and the prayer is gone. Salah lives quietly in the tray, and when a prayer's time is about to run out and you haven't prayed, it fills the whole screen. It stays there until you click a button.

It's made for Egypt, the interface is in Egyptian Arabic, and it's tiny: one 50 KB `.exe`, about 25 MB of memory, next to no CPU, no internet.

## How it reminds you

**1. At the adhan**, a small card appears in the corner. Choose **هقوم أصلي** (I'm going to pray) and you're done for this prayer, or **فكّرني بعدين** (remind me later).

<img src="docs/adhan.png" width="380" alt="Small card at the Maghrib adhan with two buttons">

**2. Before the time runs out**, if you haven't marked the prayer, the full-screen alert appears on every monitor with a live countdown. Its sun sets as the minutes run out. At Fajr it rises instead, because sunrise is what ends Fajr, and at Isha it's the moon.

**3. Five minutes before the end**, if you closed that alert but still haven't marked the prayer, it comes back one last time. Now it's red, and the countdown is the biggest thing on the screen.

![Final alert: red, with a huge 4:32 countdown and "Asr is about to pass you by, go and pray now"](docs/alert-final.png)

| Fajr | Maghrib | Isha |
|---|---|---|
| ![Fajr alert](docs/alert-fajr.png) | ![Maghrib alert](docs/alert-maghrib.png) | ![Isha alert](docs/alert-isha.png) |

They all stay until you click. They don't take the keyboard, so you can't dismiss one by accident while typing, and Alt+F4 doesn't close them.

## The window

<img src="docs/window.png" width="340" align="right" alt="Main window: Asr, the sun's path across the day, and the five prayer times">

Click the crescent in the tray to open it.

- **The current prayer** and how much time is left.
- **The sun's real path today**, with the five prayers on it.
- **Today's times.** Tick a prayer when you've prayed it, and Salah won't remind you about it.

The colors follow the current prayer, from the blue of Fajr to the red of Maghrib. Closing the window keeps Salah running. To quit, right-click the crescent and choose **اقفل البرنامج**.

<br clear="right">

## Install

You need Windows 10 or 11. There's nothing else to download: Salah is built on your PC, in a few seconds, by the C# compiler that comes with Windows.

1. On this page, click **Code → Download ZIP** and extract it (or clone the repo).
2. Open PowerShell in that folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1
```

This installs Salah for your user only, with no admin rights, adds it to the Start menu, and starts it with Windows. If you don't see the crescent near the clock, click **^**.

To remove it, run `uninstall.ps1` the same way.

## Settings

<img src="docs/settings.png" width="340" align="right" alt="Settings: city, alert time, adhan reminder, start with Windows">

Click **الإعدادات** at the bottom of the window.

| Setting | Options | Default |
|---|---|---|
| **المدينة** (city) | 27 cities across Egypt | Cairo |
| **التنبيه الكبير** (full-screen alert) | 5, 10, 15, 20 or 30 minutes before the time ends | 20 minutes |
| **فكّرني أول ما الأذان يأذن** (card at the adhan) | on or off | on |
| **شغّله مع ويندوز** (start with Windows) | on or off | on after installing |

Pick the city closest to you. Even El Shorouk and central Cairo are more than a minute apart.

<br clear="right">

## Prayer times

Times are calculated on your PC with the Egyptian General Authority of Survey method: Fajr at 19.5° and Isha at 17.5° below the horizon, with the standard (Shafi'i) Asr. Egypt's summer time comes from Windows.

| Prayer | Salah counts its time until |
|---|---|
| Fajr | sunrise |
| Dhuhr (Jumu'ah on Fridays) | Asr |
| Asr | Maghrib |
| Maghrib | Isha |
| Isha | Fajr |

Calculated times can differ by a minute or so from your local mosque. If you're unsure, follow the mosque.

## Privacy

Salah never connects to the internet. Your settings and the last week of ticks are two small text files in `%APPDATA%\Salah`.

## Development

There are no dependencies and no SDK. `build.ps1` writes `dist\Salah.exe`.

```
src/
  App.cs        tray icon, timer, saved settings and answers
  Times.cs      sun position, prayer times, and which reminder is due
  MainForm.cs   the window
  AlertForm.cs  the adhan card and the full-screen alert
  Ui.cs         colors, text, buttons, icon
test/
  Tests.cs      all tests, and the pictures in this README
  expected.csv  reference times for 20 cities, 2026 to 2028
```

To run the tests:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
dist\Tests.exe times test\expected.csv   # times match the adhan library to the minute
dist\Tests.exe rules                     # the right reminder at the right moment
dist\Tests.exe ui last shots             # the real alert with a pretend clock (also: again, over, adhan)
dist\Tests.exe idle                      # memory and CPU in the background
dist\Tests.exe docs docs                 # retake the README pictures
```

The text uses the Dubai font if you have it (it comes with Microsoft Office), and Segoe UI if you don't.

## Credits

The astronomy in `Times.cs` is ported from [adhan-js](https://github.com/batoulapps/adhan-js) by Batoul Apps (MIT), based on Jean Meeus' *Astronomical Algorithms*. The one change: Dhuhr doesn't get the library's extra safety minute.

## License

[MIT](LICENSE)
