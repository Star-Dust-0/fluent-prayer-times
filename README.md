<div align="center">

<img src="docs/app-icon.png" alt="Fluent Prayer Times icon" width="96" height="96">

# Fluent Prayer Times

**Prayer times, the Hijri calendar and adhkar, in a native Windows 11 app.**

![Platform](https://img.shields.io/badge/platform-Windows%2011-blue)
![Version](https://img.shields.io/badge/version-2.1.1-orange)
![License](https://img.shields.io/badge/license-MIT-green)

[Website](https://star-dust-0.github.io/fluent-prayer-times/) · [Download](https://github.com/Star-Dust-0/fluent-prayer-times/releases/latest) · [Features](#features) · [Screenshots](#screenshots) · [Install](#download-and-install)

</div>

A native Windows 10/11 prayer companion built with WinUI 3 and .NET 10: today's prayer times with a real inter-prayer progress bar, 10 customizable desktop widgets, native Windows 11 notifications with quick Stop Audio actions, the Hijri calendar with CSV export, a date converter, adhkar and electronic Tasbih. It works offline once your city is set, and follows the system theme and Windows accent color.

## Features

| Feature | What it does |
| --- | --- |
| **Today at a glance** | All prayers with real inter-prayer progress bar, extra times (Imsak, Duha, Midnight, Last Third), and Qibla direction & distance. |
| **Calculation methods** | The Egyptian, Umm al-Qura, Muslim World League and 20+ methods, with Asr, high-latitude rules, and per-prayer minute offsets. |
| **Location** | Native Windows Geolocation API, built-in city directory, global search, and saved favorite cities. |
| **10 Desktop widgets** | Classic, Mini Pill, Full Schedule, Solar Arc, Islamic Clock, Dhikr & Tasbih, Fasting & Ramadan, Slim Edge Bar, Extra Times & Qibla Compass, and Daily Timeline Strip — with presets, opacity, scale, seconds, layers, and multi-monitor support. |
| **Native Windows APIs** | Windows 11 App Notifications with Stop Audio action, live System Accent sync, Focus Assist respect, wake/time/display event recovery, native FilePickers, DWM dark mode, and optional `Ctrl+Alt+P` global hotkey. |
| **Hijri calendar** | Umm al-Qura monthly view with Islamic occasions, day prayer previews, Hijri offset, and native CSV export. |
| **Date converter** | Gregorian to Hijri and Hijri to Gregorian, in both directions, offline. |
| **Adhkar & Tasbih** | Curated Hisn Al-Muslim library with category filter, copy, periodic reminders, and electronic Tasbih synced with the desktop widget. |
| **Audio & reminders** | Volume control, fade-in, custom Adhan/Iqama audio files, pre-Adhan reminder, and Friday Surah Al-Kahf reminder. |
| **Look and language** | 12 languages with full RTL/LTR, Mica / Mica Alt / Acrylic, light and dark, following the system. |

## Screenshots

<div align="center">

| Main window | Adhkar | Date converter |
| --- | --- | --- |
| <img src="docs/screenshots/1-main-dark.jpg" width="240"> | <img src="docs/screenshots/2-azkar.png" width="240"> | <img src="docs/screenshots/3-date-converter.jpg" width="240"> |
| **Hijri calendar** | **Settings** | **Widget** |
| <img src="docs/screenshots/4-hijri-calendar.jpg" width="240"> | <img src="docs/screenshots/5-settings.png" width="240"> | <img src="docs/screenshots/6-widget.png" width="240"> |

</div>

## Download and install

The current version is **2.1.1**. Three Windows x64 downloads are on the [releases page](https://github.com/Star-Dust-0/fluent-prayer-times/releases/latest) (or via the [official website](https://star-dust-0.github.io/fluent-prayer-times/)):

| File | Use it when |
| --- | --- |
| Portable ZIP | You want to unzip and run the app without installing anything. |
| Installer | You want it installed with the runtime files included. |
| Full offline ZIP | You want the installer plus Microsoft's own offline runtime installers. |

## Requirements

- Windows 10 (1809+) or Windows 11 x64.
- An internet connection only to look up a city the first time; the times themselves are calculated on the machine.

## Project structure

```
fluent-prayer-times/
├── src/FluentPrayerTimes/        the app, in WinUI 3
├── tests/                        calculation, location, parity and resilience tests
├── docs/
│   ├── index.html                GitHub Pages showcase website
│   ├── app-icon.png              the app icon used by this README
│   └── screenshots/              the screenshots above
├── installer/                    the installer script
└── .dockur-test/                 the real Windows 11 VM test
```

## Branches and releases

`main` is the only branch, and every change lands on it. Releases are cut from `main` as signed packages published on the [releases page](https://github.com/Star-Dust-0/fluent-prayer-times/releases), and the notes for each one live in `RELEASE_NOTES.md`, not in this file.

## License

MIT. See [LICENSE](LICENSE).

<div align="center">

**brought to you by [Instinct](https://instinct.com)**

</div>
