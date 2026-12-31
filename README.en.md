<p align="center">
  <img src="docs/app-icon.png" alt="Fluent Prayer Times" width="192" height="192">
</p>

# 🕌 Fluent Prayer Times `v2.1.1`
### Prayer times for Windows

[🌐 Official Website](https://star-dust-0.github.io/fluent-prayer-times/) · **English** · [العربية](README.md) · [v2.1.1 Changelog](release/CHANGELOG-2.1.1.md)

A lightweight, native Windows 11 (WinUI 3) prayer times app that lives in your notification area, reminds you of Adhan, Iqama, and Azkar via native Windows notifications, and comes with **10 customizable desktop widgets**. Available in 12 languages, automatically following your Windows display language.

*brought to you by app.instinct AI* · Developed by Mohamed Elnaggar

---

## 🛠️ Hotfix v2.1.1

- **No more Windows Control Center media card:** Replaced `MediaPlayer` with native `Windows.Media.Audio.AudioGraph` (`AudioRenderCategory.Alerts`) so prayer audio alerts never register with SMTC or appear with a GUID title in Windows 11 Quick Settings.
- **Balanced Classic Widget alert layout & prayer row alignment:** Hidden the progress bar during "Time for the adhan" / "Time for the iqama", anchored the top prayer row and bottom city/Hijri row in fixed positions with the message centered between them, and matched prayer time typography to the prayer name aligned to the start and end edges of the progress bar (see [CHANGELOG-2.1.1.md](release/CHANGELOG-2.1.1.md)).
- **Clearer widget countdown labels & BiDi fixes:** All secondary widgets now show `"Left: 4 m to Iqama"` (`متبقي : 4 د للإقامة`) and `"Left: HH:MM"` (`متبقي : 01:57`) instead of bare numbers, with proper RTL/LTR BiDi isolation for times and the Tasbih counter.
- **Dynamic Azkar widget height:** Automatically sizes the Azkar widget window to fit the exact number of lines of the current dhikr without extra empty space at the bottom.

## 🎉 What's New in v2.1.0

- **🪟 Deeper Windows Native API Integration:** Native Windows 10/11 App Notifications (`AppNotificationManager`) with a direct **"Stop Audio"** action button, live **Windows System Accent Color sync** (`UISettings`), instant reaction to **wake from sleep, clock/timezone changes, and monitor changes** (`WM_POWERBROADCAST`, `WM_TIMECHANGE`, `WM_DISPLAYCHANGE`), optional **Focus Assist** respect, native `FileOpenPicker` / `FileSavePicker` dialogs, optional **`Ctrl+Alt+P`** global hotkey, and DWM Immersive Dark Mode.
- **🧩 10 Desktop Widgets & Richer Customization:** Added **Extra Times & Qibla Compass** and **Daily Timeline Strip** widgets, one-click **Widget Presets** (Minimal / Full Desktop / Ramadan), widget backdrop selection (Acrylic / Mica Alt / Solid), optional seconds countdown (`HH:MM:SS`), real inter-prayer progress bar in both the main window and widgets, accent border ring, 8-position snap menu, and multi-monitor `DisplayId` persistence.
- **⚡ Stability & Performance:** Eliminated per-second brush & `UISettings` allocations, skipped widget snapshot building when widgets are hidden, cached Hijri occasions and offset tables, synced Tasbih with debounced saves, and resolved all compiler warnings (details in [CHANGELOG-2.1.0.md](release/CHANGELOG-2.1.0.md)).

---

## 🧩 The 10 Desktop Widgets in v2.1

| Widget | Description |
|---|---|
| **1. Enhanced Classic Card** | Next prayer countdown (optional seconds) + real progress bar + city/Hijri line + Stop Audio button |
| **2. Mini Pill** | Ultra-compact single-line capsule with live inter-prayer progress strip underneath |
| **3. Full Daily Schedule** | All 6 daily prayers in a sleek card with accent highlight, progress bar, and optional city/Hijri |
| **4. Solar Arc** | Visual daytime/nighttime arc showing current sun/moon position between Sunrise and Maghrib |
| **5. Islamic Clock & Hijri Date** | Digital clock + Hijri & Gregorian dates + countdown to the next Islamic occasion |
| **6. Dhikr & Tasbih Widget** | Rotating dhikr with interactive `+1` Tasbih counter synced live with the main Azkar page |
| **7. Fasting & Ramadan Widget** | Countdown to Iftar or Imsak with fasting progress bar (Ramadan, Mon/Thu, White Days, Arafah/Ashura) |
| **8. Slim Edge Dock Bar** | Translucent top bar showing Hijri date, next prayer time & countdown, and short dhikr |
| **9. Extra Times & Qibla (New)** | Imsak, Duha, Midnight, and Last Third of Night + live rotated Qibla compass & distance to Kaaba |
| **10. Daily Timeline Strip (New)** | Wide horizontal 6-prayer desktop strip with active highlight, progress bar, and Hijri/Gregorian date |

---

## Screenshots

<p align="center">
<strong>Main window in dark theme</strong><br><br>
<img src="docs/screenshots/1-main-dark.jpg" alt="Main window in dark theme: daily prayer times and the countdown to the next prayer." width="450"><br><br>
Daily prayer times, extra Islamic times, Qibla direction, and countdown.
</p>

<table>
<tr>
<td align="center" valign="top" width="50%">
<strong>Azkar & Digital Tasbih</strong><br><br>
<img src="docs/screenshots/2-azkar.png" alt="azkar" width="280"><br><br>
Categorized dhikr, interactive Tasbih counter, and reminder interval.
</td>
<td align="center" valign="top" width="50%">
<strong>Date converter</strong><br><br>
<img src="docs/screenshots/3-date-converter.jpg" alt="Date converter: Hijri to Gregorian." width="280"><br><br>
Convert between Hijri and Gregorian dates.
</td>
</tr>
<tr>
<td align="center" valign="top" width="50%">
<strong>Hijri calendar</strong><br><br>
<img src="docs/screenshots/4-hijri-calendar.jpg" alt="Hijri calendar: days of the month and Islamic occasions, with month arrows." width="280"><br><br>
Interactive monthly calendar with day prayer preview and CSV export.
</td>
<td align="center" valign="top" width="50%">
<strong>Settings</strong><br><br>
<img src="docs/screenshots/5-settings.png" alt="settings" width="280"><br><br>
Language, appearance, accent color, widget gallery, audio, and calculation settings.
</td>
</tr>
<tr>
<td colspan="2" align="center">
<strong>Tray hover card</strong><br><br>
<img src="docs/screenshots/7-hover.png" alt="hover" width="280"><br><br>
Time left to the next prayer, with the city and prayer time.
</td>
</tr>
<tr>
<td colspan="2" align="center">
<strong>Desktop widgets</strong><br><br>
<img src="docs/screenshots/6-widget.png" alt="widget" width="280"><br><br>
One of 8 customizable floating desktop widgets.
</td>
</tr>
</table>

## 📦 Installation
1. Download `FluentPrayerTimes-v2.0.0-installer-win-x64.exe` from the [Releases](../../releases/latest) page and run it.
2. If SmartScreen appears, click **More info** then **Run anyway** (the app is not code-signed).

- **Installer**: Modern multi-language installer supporting per-user or all-users installation, optional desktop shortcut, and optional Windows startup.
- **Portable**: Extract the entire ZIP and run `FluentPrayerTimes.exe`. Keep the files together.
- **Full**: Portable app and installer in one download.

**Requirements:** Windows 10 (1809 or later) / Windows 11, x64.

## 🕋 Prayer times source
Times are calculated inside the app, with seconds, for angle-based methods (Egyptian General Authority of Survey, Muslim World League, Karachi, ISNA, Kuwait and custom angles). Prayers are then rounded to the nearest minute and sunrise is rounded down. Other methods, polar places, the Hijri date and the time zone come from the [Aladhan API](https://aladhan.com/prayer-times-api).

## 📄 License
[MIT](LICENSE) © Mohamed Elnaggar · brought to you by app.instinct AI

## Privacy
Your settings and selected location are stored locally on your device. There is no user account or advertising tracking.
- Aladhan receives coordinates, date and calculation settings to fetch prayer times and time zone.
- BigDataCloud receives coordinates and interface language to find place names.
- Open-Meteo receives city search text, interface language and optional country filter.
- Windows requests location permission. If unavailable, ipwho.is then ipinfo.io estimate location from your IP address.
- GitHub checks releases and downloads updates.
