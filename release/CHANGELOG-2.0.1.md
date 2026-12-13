# Fluent Prayer Times 2.0.1

تحديث إصلاحي يُصلح حساب شريط التقدم بين الصلوات ويضيفه إلى الواجهة الرئيسية للبرنامج.

A maintenance release fixing the inter-prayer progress bar calculation and adding the progress bar to the main window countdown card.

---

## ✨ التحسينات والإصلاحات / What's Changed

- **إصلاح شريط التقدم في الويدجت:** أصبح شريط التقدم يعكس النسبة الحقيقية للوقت المنقضي بين الصلاة السابقة والصلاة القادمة (بما في ذلك الفترة الليلية بين العشاء وفجر الغد، وبعد منتصف الليل بين عشاء الأمس وفجر اليوم، وأثناء الأذان والإقامة) بدل القسمة على مدة ثابتة (6 ساعات).
  - **Fixed widget progress bar:** Progress now reflects the true elapsed fraction between the previous and next prayer times (including overnight Isha-to-Fajr, post-midnight Fajr, Adhan, and Iqama phases) instead of using a fixed 6-hour denominator.
- **إضافة شريط التقدم في الواجهة الرئيسية:** تمت إضافة شريط التقدم أسفل العدّاد مباشرة في بطاقة الصلاة القادمة بالنافذة الرئيسية ليتطابق لحظيًا مع الويدجت.
  - **Added progress bar to main window:** Added a live progress bar directly below the countdown in the main window card, synchronized with the widget.
- **اختبارات تحقق إضافية:** إضافة اختبارات تغطي جميع فترات شريط التقدم بين الصلوات.
  - **Regression tests:** Added unit tests covering inter-prayer progress across daytime, overnight, post-midnight, Adhan, and Iqama intervals.

Prayer calculation formulas and Wathkkir rounding are unchanged.

## Downloads

- **Installer** (`FluentPrayerTimes-v2.0.1-installer-win-x64.exe`): installs in Program Files, migrates previous installations, preserves settings, and offers desktop & startup shortcuts. Administrator approval is required.
- **Portable** (`FluentPrayerTimes-v2.0.1-portable-win-x64.zip`): extract the entire ZIP and run `FluentPrayerTimes.exe`. Keep all files together.
- **Full** (`FluentPrayerTimes-v2.0.1-full-win-x64.zip`): portable app and installer together in one ZIP.

All three downloads include the required .NET, Windows App Runtime, and Visual C++ runtime files. No separate runtime installation is needed. Windows 10 1809+ or Windows 11, x64.

`SHA256SUMS.txt` contains download checksums. The application is not code-signed.

brought to you by Instinct
