# Salah

A tiny Windows tray app for prayer times in Egypt. When a prayer's time is about to run out and you haven't marked it as prayed, it fills the screen and stays there until you click a button.

- Last call 5 to 30 minutes before the time ends (20 by default). Fajr ends at sunrise, Isha at Fajr.
- A small reminder at the adhan, which also stays until answered (can be turned off).
- Times are calculated on the PC (Egyptian General Authority of Survey rule). No internet needed.

`build.ps1` builds `dist\Salah.exe` with the C# compiler that ships with Windows. `install.ps1` installs it, `uninstall.ps1` removes it.

Tests: `build.ps1 -Test`, then `dist\Tests.exe times test\expected.csv`, `rules`, `idle`, and `ui last|over|adhan shots`. `test/expected.csv` holds times from the adhan library (MIT), which `src/Times.cs` is ported from, minus the extra safety minute it adds to Dhuhr.
