# Fluent Prayer Times 2.1.1

تحديث عاجل (Hotfix) يعالج مشكلتين بعد إصدار 2.1.0:

A hotfix release addressing two issues reported after 2.1.0:

---

## 🛠️ الإصلاحات / Bug Fixes

- **إخفاء بطاقة مشغّل الصوت من مركز التحكم في ويندوز (Windows Control Center / SMTC):**
  - استبدال `Windows.Media.Playback.MediaPlayer` بمحرك الصوت الأصلي **`Windows.Media.Audio.AudioGraph`** (`AudioRenderCategory.Alerts`) حتى لا يُسجّل التطبيق أي جلسة في System Media Transport Controls أو يظهر بعنوان غير مفهوم داخل Quick Settings في ويندوز 11.
  - Replaced `Windows.Media.Playback.MediaPlayer` with native **`Windows.Media.Audio.AudioGraph`** (`AudioRenderCategory.Alerts`) so Adhan and Iqama alerts never register with SMTC or appear with a raw AUMID GUID in Windows 11 Quick Settings.
- **تثبيت تخطيط الويدجيت الكلاسيكية وإخفاء شريط التقدم عند الأذان والإقامة:**
  - إخفاء شريط التقدم (`ClassicProgress` وكذلك شريط ويدجيت الكبسولة) أثناء عرض جملة «حان وقت الاذان» أو «حان وقت الاقامة».
  - تحويل محتوى البطاقة الكلاسيكية (`PanelInfo`) إلى `Grid` بثلاثة صفوف لتثبيت سطر **الصلاة ووقتها** في الأعلى وسطر **المدينة والتاريخ الهجري** في الأسفل بنفس الموضع، مع توسيط جملة «حان وقت الاذان» وتنسيق حجم الخط واتجاه النص بينهما دون أي تحرك رأسي.
  - Hidden the progress bar (`ClassicProgress` and the pill widget bar) while "Time for the adhan" / "Time for the iqama" is displayed, and converted `PanelInfo` to a 3-row `Grid` so the prayer row stays anchored at the top, the city/Hijri row stays anchored at the bottom, and the alert message centers cleanly between them with balanced sizing and flow direction.
- **تحسين تنسيق ومحاذاة سطر الصلاة في الويدجيت الكلاسيكية:**
  - توحيد حجم الخط والوزن واللون الأساسي بين وقت الصلاة (`TxtTime`) واسم الصلاة (`TxtName`)، مع محاذاة اسم الصلاة لبداية شريط التقدم وموعد الصلاة لنهايته (RTL/LTR).
  - Matched prayer time (`TxtTime`) font size, weight, and primary color to the prayer name (`TxtName`), aligning the prayer name with the start edge and prayer time with the end edge of the progress bar (RTL/LTR).
- **توضيح صياغة العدّاد واتجاه النصوص في جميع الويدجتس:**
  - عرض «متبقي : 4 د للإقامة» أثناء عدّاد الإقامة (أو «متبقي : 04:15 للإقامة» مع الثواني) و«متبقي : 01:57» قبل الأذان في ويدجتس الكبسولة، الجدول، قوس الشمس، الخط الزمني، والشريط العلوي، مع ضبط عزل اتجاه الأوقات (BiDi) وعداد التسبيح (`3 / 33`).
  - Displayed clear localized countdown labels across pill, schedule, solar, timeline, and edgebar widgets (e.g., `"Left: 4 m to Iqama"` / `"متبقي : 4 د للإقامة"` and `"Left: 01:57"` / `"متبقي : 01:57"`), with proper RTL/LTR BiDi isolation for times and the Tasbih counter (`3 / 33`).
- **ضبط ارتفاع ويدجت الأذكار ديناميكيًا:**
  - إعادة حساب وتحديث ارتفاع ويدجت الأذكار تلقائيًا على قدر عدد سطور الذكر المعروض وإظهار أو إخفاء شريط التسبيح دون أي فراغ زائد أسفل النافذة.
  - Dynamically resized the Azkar widget window height to match the exact line count of the displayed dhikr (and Tasbih progress bar visibility), eliminating excess empty bottom space.

Prayer calculation formulas and Wathkkir rounding are unchanged.

## Downloads

- **Installer** (`FluentPrayerTimes-v2.1.1-installer-win-x64.exe`): installs in Program Files, migrates previous installations, preserves settings, and offers desktop & startup shortcuts. Administrator approval is required.
- **Portable** (`FluentPrayerTimes-v2.1.1-portable-win-x64.zip`): extract the entire ZIP and run `FluentPrayerTimes.exe`. Keep all files together.
- **Full** (`FluentPrayerTimes-v2.1.1-full-win-x64.zip`): portable app and installer together in one ZIP.

All three downloads include the required .NET, Windows App Runtime, and Visual C++ runtime files. No separate runtime installation is needed. Windows 10 1809+ or Windows 11, x64.

`SHA256SUMS.txt` contains download checksums. The application is not code-signed.

brought to you by Instinct
