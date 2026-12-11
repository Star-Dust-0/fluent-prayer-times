<p align="center">
  <img src="docs/app-icon.png" alt="Fluent Prayer Times" width="192" height="192">
</p>

# 🕌 Fluent Prayer Times `v2.0.0`
### Prayer times for Windows

**English** · [العربية](README.md) · [v2.0.0 Changelog](release/CHANGELOG-2.0.0.md)

A lightweight, native Windows 11 (WinUI 3) prayer times app that lives in your notification area, reminds you of Adhan, Iqama, and Azkar, and comes with **8 customizable desktop widgets**. Available in 11 languages, automatically following your Windows display language.

*brought to you by app.instinct AI* · Developed by Mohamed Elnaggar

---

## 🎉 Announcing Fluent Prayer Times 2.0.0

Version **2.0.0** is our biggest release yet, overhauling the app, desktop widgets, and installer:

- **🧩 Brand-New Multi-Widget Engine (8 Desktop Widgets):** Run one or multiple widgets simultaneously with **ActiveAcrylic** translucency, 3 display layers (Always on Top, Normal, **Pinned to Desktop behind windows**), **opacity & scale sliders**, **position lock**, **click-through mode**, **free positioning**, and a quick right-click menu.
- **🧭 Qibla Direction & Extra Islamic Times:** View Qibla bearing and distance to the Kaaba, plus **Imsak, Duha, Midnight, and Last Third of the Night**.
- **🎚️ Upgraded Audio & Reminders:** Independent **volume control**, smooth **audio fade-in**, **custom Adhan audio file**, **Pre-Adhan reminder** (5–30 min), and **Friday Surah Al-Kahf reminder**.
- **📿 Digital Tasbih & Enhanced Azkar:** Filter Azkar by category, copy to clipboard, and count with an interactive **Digital Tasbih** (`33 / 100 / ∞`).
- **📅 Interactive Hijri Calendar & CSV Export:** Click any day to preview its prayer times and occasions, and export the full month to `CSV`.
- **⚙️ Flexible Calculation & Locations:** Per-prayer **manual minute offsets**, **Hijri date adjustment (`±2` days)**, **24-hour time format**, and **Saved Favorite Locations** for one-click switching.
- **📦 Improved Installer & In-App Updater:** Preserves previous install directory, supports per-user install without mandatory UAC, multi-language installer UI, optional startup task, portable-edition detection, and release notes preview.
- **🛠️ 15+ Core Bug Fixes & Performance Improvements:** Full details in [CHANGELOG-2.0.0.md](release/CHANGELOG-2.0.0.md).

---

## 🧩 The 8 Desktop Widgets in v2.0

| Widget | Description |
|---|---|
| **1. Enhanced Classic Card** | Next prayer countdown + progress bar + quick Stop Audio button during Adhan |
| **2. Mini Pill** | Ultra-compact single-line capsule (`Asr • 3:42 PM • 01:15`) |
| **3. Full Daily Schedule** | All 6 daily prayers in a sleek card with live active-prayer highlight |
| **4. Solar Arc** | Visual daytime/nighttime arc showing current sun/moon position between Sunrise and Maghrib |
| **5. Islamic Clock & Hijri Date** | Digital clock + Hijri & Gregorian dates + countdown to the next Islamic occasion |
| **6. Dhikr & Tasbih Widget** | Rotating dhikr with interactive `+1` Tasbih counter and progress bar |
| **7. Fasting & Ramadan Widget** | Countdown to Iftar or Imsak with fasting progress bar (Ramadan, Mon/Thu, White Days, Arafah/Ashura) |
| **8. Slim Edge Dock Bar** | Translucent top bar showing Hijri date, next prayer countdown, and short dhikr (auto-hides in fullscreen) |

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
