<div align="center">

<img src="docs/app-icon.png" alt="Fluent Prayer Times icon" width="96" height="96">

# Fluent Prayer Times

**Prayer times, the Hijri calendar and adhkar, in a native Windows 11 app.**

![Platform](https://img.shields.io/badge/platform-Windows%2011-blue)
![Version](https://img.shields.io/badge/version-2.0.1-orange)
![License](https://img.shields.io/badge/license-MIT-green)

[Download](https://github.com/Star-Dust-0/fluent-prayer-times/releases/latest) · [Features](#features) · [Screenshots](#screenshots) · [Install](#download-and-install)

</div>

A Windows prayer companion built with WinUI 3: today's prayer times and a countdown to the next one, the Hijri calendar with its occasions, a date converter, adhkar and Hisn Al-Muslim, reminders and a desktop widget. It works offline once your city is set, and follows the system theme in light and dark.

## Features

| Feature | What it does |
| --- | --- |
| **Today at a glance** | The five prayers with their times, and a countdown to the next one. |
| **Calculation methods** | The Egyptian, Umm al-Qura, Muslim World League and other methods, with Asr and high-latitude rules you can set. |
| **Location** | Detect the city from the system, or pick one from a built-in list of more than 70,000 cities. |
| **Hijri calendar** | The month at a glance, with the Islamic occasions marked and arrows to move between months. |
| **Date converter** | Gregorian to Hijri and Hijri to Gregorian, in both directions. |
| **Adhkar and Hisn Al-Muslim** | The adhkar library with search and favourites. |
| **Reminders** | Reminder times you choose, with a time picker for each one. |
| **Fajr alarm** | A separate alarm for Fajr with its own sound and options. |
| **Desktop widget** | The next prayer and the countdown on the desktop. |
| **Look and language** | Arabic and English, right-to-left and left-to-right, light and dark, following the system. |

## Screenshots

<div align="center">

| Main window | Adhkar | Date converter |
| --- | --- | --- |
| <img src="docs/screenshots/1-main-dark.jpg" width="240"> | <img src="docs/screenshots/2-azkar.png" width="240"> | <img src="docs/screenshots/3-date-converter.jpg" width="240"> |
| **Hijri calendar** | **Settings** | **Widget** |
| <img src="docs/screenshots/4-hijri-calendar.jpg" width="240"> | <img src="docs/screenshots/5-settings.png" width="240"> | <img src="docs/screenshots/6-widget.png" width="240"> |

</div>

## Download and install

The current version is **2.0.1**. Three Windows x64 downloads are on the [releases page](https://github.com/Star-Dust-0/fluent-prayer-times/releases/latest):

| File | Use it when |
| --- | --- |
| Portable ZIP | You want to unzip and run the app without installing anything. |
| Installer | You want it installed with the runtime files included. |
| Full offline ZIP | You want the installer plus Microsoft's own offline runtime installers. |

## Requirements

- Windows 11 x64.
- An internet connection only to look up a city the first time; the times themselves are calculated on the machine.

## Project structure

```
fluent-prayer-times/
├── src/FluentPrayerTimes/        the app, in WinUI 3
├── tests/                        calculation, location, parity and resilience tests
├── docs/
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
