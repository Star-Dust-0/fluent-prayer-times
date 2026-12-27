(function () {
  'use strict';

  var currentLang = 'ar';
  var arText = new Map();
  var activeWidgetIdx = 0;
  var demoTasbih = 14;
  var demoDhikrIdx = 0;
  var demoDhikrs = [
    'سُبْحَانَ اللَّهِ وَبِحَمْدِهِ، سُبْحَانَ اللَّهِ الْعَظِيمِ',
    'لَا حَوْلَ وَلَا قُوَّةَ إِلَّا بِاللَّهِ الْعَلِيِّ الْعَظِيمِ',
    'أَسْتَغْفِرُ اللَّهَ الْعَظِيمَ وَأَتُوبُ إِلَيْهِ',
    'اللَّهُمَّ صَلِّ وَسَلِّمْ عَلَى نَبِيِّنَا مُحَمَّدٍ'
  ];

  var EN = {
    'brand': 'Fluent Prayer Times',
    'nav.features': 'Features',
    'nav.widgets': 'Widgets',
    'nav.native': 'Windows Native',
    'nav.gallery': 'Screenshots',
    'nav.download': 'Download',
    'nav.faq': 'FAQ',
    'nav.cta': 'Download',
    'hero.eyebrow': 'Open-source Windows app · Version 2.1.0',
    'hero.title': 'Fluent Prayer Times',
    'hero.tag': 'Prayer times on your Windows desktop, calm and truly native.',
    'hero.sub': 'Built natively with WinUI 3 and .NET 10 for Windows 10 & 11. Features 10 desktop widgets, native Windows Adhan & Iqama notifications, Hijri calendar, Azkar & Tasbih, and full offline calculation in 12 languages.',
    'hero.cta1': 'Download Version 2.1.0',
    'hero.cta2': 'Source on GitHub',
    'hero.chip1': 'Windows 10 & 11 (x64)',
    'hero.chip2': 'WinUI 3 · Mica / Acrylic',
    'hero.chip3': '10 Desktop Widgets',
    'hero.chip4': '12 Languages · Full RTL',
    'fw.next': 'Next Prayer',
    'fw.asr': 'Asr',
    'stat1': 'Desktop Widgets',
    'stat2': 'Native Languages',
    'stat3': 'Calculation Methods',
    'stat4': 'Offline & Open Source',
    'feat.eyebrow': 'Features',
    'feat.title': 'Everything for your daily prayers in one serene flyout',
    'feat.sub': 'Lives quietly in your Windows taskbar without getting in the way, delivering astronomical precision and rich tools whenever you need them.',
    'f1.t': 'Accurate timings & real inter-prayer progress bar',
    'f1.d': 'Live countdown to the next prayer with a progress bar reflecting the true elapsed interval between consecutive prayers, plus Imsak, Duha, Midnight, Last Third of Night, Qibla bearing & distance, and quick city switching.',
    'f2.t': '10 desktop widgets that run side by side',
    'f2.d': 'Choose from ten independent desktop widgets with one-click presets, opacity, scale, backdrop (Acrylic, Mica Alt, or Solid), 3 display layers including behind windows, click-through, seconds countdown, and multi-monitor awareness.',
    'f3.t': 'Interactive Hijri calendar & CSV export',
    'f3.d': 'Full Umm al-Qura calendar highlighting White Days and Islamic occasions, click any day for its prayer times, Hijri offset (-2 to +2 days), and monthly CSV export through the native Windows save dialog.',
    'f4.t': 'Azkar reminders & electronic Tasbih',
    'f4.d': 'Curated Hisn al-Muslim adhkar with category filtering and copy button, customizable periodic reminders, and an electronic Tasbih counter (33 / 100 / ∞) synced live with the desktop Azkar widget.',
    'f5.t': 'Two-way Hijri & Gregorian date converter',
    'f5.d': 'Instant bidirectional conversion between Umm al-Qura Hijri and Gregorian dates with weekday display, working completely offline.',
    'f6.t': 'Quick taskbar hover card & global shortcut',
    'f6.d': 'Hover over the tray icon near the clock for an instant translucent Acrylic countdown card, or press Ctrl+Alt+P from any app to toggle the prayer flyout.',
    'f7.t': 'Deep audio, Iqama & Fluent customization',
    'f7.d': 'Adhan volume slider and smooth fade-in, custom Adhan/Iqama audio via native file picker, pre-Adhan reminders, Friday Surah Al-Kahf reminder, per-prayer minute offsets, and Windows System Accent sync.',
    'w.eyebrow': 'Widget Gallery',
    'w.title': 'Ten desktop widgets — preview them live',
    'w.sub': 'Enable a single minimalist widget or combine several across multiple monitors, with instant presets and full control over opacity, scale, and display layers.',
    'nat.eyebrow': 'Built Native for Windows',
    'nat.title': 'Deep integration with Windows 10 & 11 Native APIs',
    'nat.sub': 'Not a wrapped web browser — a lightweight native WinUI 3 application engineered directly on Windows platform APIs.',
    'nat.c1t': 'Native Windows 11 App Notifications',
    'nat.c1d': 'Interactive Notification Center toasts with a direct "Stop Audio" action button during Adhan & Iqama, plus optional Windows Focus Assist awareness.',
    'nat.c2t': 'Fluent Materials & System Accent Sync',
    'nat.c2d': 'Mica, Mica Alt, and ActiveAcrylic backdrops with DWM Dark Mode and real-time Windows Accent Color sync via UISettings.ColorValuesChanged.',
    'nat.c3t': 'Instant System Event Response',
    'nat.c3d': 'Automatically refreshes prayer schedules upon wake from sleep, system clock/timezone changes, and repositions widgets across monitor changes.',
    'nat.c4t': 'Native Geolocation & Offline SolarCalc',
    'nat.c4d': 'Uses Windows Geolocation API with fast fallback plus a built-in SolarCalc astronomical engine and weekly cache for uninterrupted offline operation.',
    'nat.c5t': 'Native File Pickers & Global Hotkey',
    'nat.c5d': 'Native FileOpenPicker and FileSavePicker dialogs for custom Adhan audio and CSV export, plus optional Ctrl+Alt+P global shortcut via RegisterHotKey.',
    'nat.c6t': 'Self-Contained .NET 10 & Safe Updates',
    'nat.c6d': 'Includes .NET 10 and Windows App Runtime out of the box, with atomic settings storage and an in-app updater verifying SHA-256 checksums.',
    'gal.eyebrow': 'Screenshots',
    'gal.title': 'A closer look at the interface',
    'gal.c1': 'Main window & countdown (Dark mode)',
    'gal.c2': 'Hijri calendar & Islamic occasions',
    'gal.c3': 'Azkar reminders & electronic Tasbih',
    'gal.c4': 'Hijri / Gregorian date converter',
    'gal.c5': 'Appearance, accent & location settings',
    'gal.c6': 'Taskbar hover countdown card',
    'open.eyebrow': 'Open Source & Transparent',
    'open.title': 'Completely free, zero ads, zero tracking',
    'open.sub': 'All source code, release builds, and automated Windows UI verification tests are public on GitHub under the MIT license, with SHA-256 checksums for every build.',
    'open.cta': 'Open Repository on GitHub',
    'langs.eyebrow': 'Languages',
    'langs.title': 'Twelve languages with native Arabic RTL',
    'langs.sub': 'Full RTL and LTR support with instant switching across the main window, tray menu, hover card, country names, and all 10 widgets.',
    'dl.eyebrow': 'Download',
    'dl.title': 'Version 2.1.0',
    'dl.published': 'Published 27 December 2026',
    'dl.installer': 'Official Installer (Recommended)',
    'dl.installerSize': '~70 MB · Windows 10/11 x64',
    'dl.portable': 'Portable Edition (ZIP)',
    'dl.portableSize': '~102 MB · Extract & run immediately',
    'dl.full': 'Full Bundle (ZIP)',
    'dl.fullSize': '~172 MB · Installer + Portable together',
    'dl.get': 'Download',
    'dl.installTitle': 'Requirements & verification',
    'dl.installText': 'Requires Windows 10 (1809+) or Windows 11 (x64). No separate .NET or runtime download is required. Because the open-source binary is not code-signed, Windows SmartScreen may show a one-time notice — click "More info" then "Run anyway".',
    'dl.allReleases': 'All releases & changelogs on GitHub',
    'dl.checksums': 'SHA256SUMS.txt checksums',
    'faq.eyebrow': 'FAQ',
    'faq.title': 'Frequently asked questions',
    'faq.q1': 'Is Fluent Prayer Times free and open source?',
    'faq.a1': 'Yes. It is 100% free, ad-free, and open source under the MIT license on GitHub.',
    'faq.q2': 'Does it work completely offline?',
    'faq.a2': 'Yes. It caches a full week of prayer schedules and includes an offline astronomical calculation engine (SolarCalc) so timings keep working without internet.',
    'faq.q3': 'Do I need to install .NET or Windows App Runtime?',
    'faq.a3': 'No. All three packages (Installer, Portable, and Full) are self-contained with all required runtimes bundled.',
    'faq.q4': 'How do I pin a widget to the desktop behind windows?',
    'faq.a4': 'Open Settings → Desktop Widget (or right-click any widget), open Display Layer, and select "Pinned to desktop (behind windows)".',
    'faq.q5': 'How do updates work?',
    'faq.a5': 'The app checks GitHub Releases automatically and shows an in-app update card that downloads, verifies the SHA-256 digest, and runs the installer with one click.',
    'foot.tag': 'Native Windows prayer times, crafted with care',
    'foot.releases': 'Releases',
    'foot.license': 'MIT License',
    'foot.credit': 'Built natively for Windows · brought to you by Instinct — Mohamed Elnaggar'
  };

  var WIDGETS = [
    {
      id: 'classic',
      arName: 'البطاقة الكلاسيكية',
      enName: 'Classic Card',
      arDesc: 'البطاقة المدمجة الأكثر شهرة: تعرض الصلاة القادمة وموعدها والعدّاد الحي (مع خيار الثواني) وشريط التقدم الفعلي بين الصلاتين وسطر اختياري للمدينة والتاريخ الهجري وزر إيقاف الأذان.',
      enDesc: 'Our signature compact card showing the next prayer, scheduled time, live countdown (with optional seconds), real inter-prayer progress bar, optional city & Hijri footer, and instant Stop Audio button.',
      arCaps: ['شريط تقدم حقيقي', 'ثواني اختيارية', 'مدينة وتاريخ هجري', 'إيقاف الأذان'],
      enCaps: ['Real progress bar', 'Optional seconds', 'City & Hijri line', 'Stop Adhan button']
    },
    {
      id: 'pill',
      arName: 'الكبسولة المصغّرة',
      enName: 'Mini Pill',
      arDesc: 'شريط أفقي رشيق بسطر واحد يناسب زاوية الشاشة أو فوق شريط المهام مع شريط تقدم نحيف بالأسفل.',
      enDesc: 'A sleek single-row capsule crafted for screen corners or just above the taskbar, complete with a subtle live progress strip underneath.',
      arCaps: ['حجم مضغوط', 'شريط تقدم نحيف', 'عرض الثواني'],
      enCaps: ['Ultra compact', 'Slim progress strip', 'Optional seconds']
    },
    {
      id: 'schedule',
      arName: 'جدول اليوم الكامل',
      enName: 'Full Daily Schedule',
      arDesc: 'يعرض الصلوات الست في بطاقة واحدة مرتبة مع تمييز الصلاة القادمة بلون السمة، عدّاد حي بالأعلى، شريط تقدم، وبيانات المدينة والهجري.',
      enDesc: 'Displays all six daily prayers in one crisp card with your accent color highlighting the upcoming prayer, live header countdown, progress bar, and Hijri footer.',
      arCaps: ['الصلوات الست', 'تمييز بلون السمة', 'شريط تقدم'],
      enCaps: ['All 6 prayers', 'Accent highlight', 'Live progress bar']
    },
    {
      id: 'timeline',
      arName: 'الخط الزمني لليوم',
      enName: 'Daily Timeline Strip',
      arDesc: 'جديد في 2.1 — شريط أفقي عريض للشاشات الواسعة يعرض الصلوات الست جنبًا إلى جنب مع شريط التقدم والتاريخ الهجري والميلادي.',
      enDesc: 'New in 2.1 — A wide horizontal strip for desktop monitors displaying all six prayers side by side with active highlight, progress bar, and Hijri/Gregorian date.',
      arCaps: ['جديد في 2.1', 'تخطيط أفقي عريض', 'شريط تقدم متكامل'],
      enCaps: ['New in 2.1', 'Wide horizontal strip', 'Integrated progress']
    },
    {
      id: 'extras',
      arName: 'الأوقات الإضافية والقبلة',
      enName: 'Extra Times & Qibla',
      arDesc: 'جديد في 2.1 — بطاقة تعرض الإمساك والضحى ومنتصف الليل والثلث الأخير من الليل مع بوصلة قبلة دوّارة تشير لاتجاه الكعبة والمسافة بالكيلومتر.',
      enDesc: 'New in 2.1 — Shows Imsak, Duha, Midnight, and Last Third of Night in a crisp 2×2 grid alongside a rotated Qibla compass indicator, bearing, and distance to Kaaba.',
      arCaps: ['جديد في 2.1', 'بوصلة قبلة مرئية', 'الإمساك والضحى والثلث الأخير'],
      enCaps: ['New in 2.1', 'Visual Qibla compass', 'Imsak, Duha & Last Third']
    },
    {
      id: 'solar',
      arName: 'قوس الشمس',
      enName: 'Solar Arc',
      arDesc: 'رسم بصري حي لمسار الشمس بين الشروق والمغرب (ومسار القمر ليلًا) مع موقعها اللحظي والصلاة القادمة.',
      enDesc: 'A live astronomical visualization tracing the sun between Sunrise and Maghrib (and moon at night) alongside the next prayer countdown.',
      arCaps: ['رسم مسار الشمس والليل', 'تحديث لحظي', 'الشروق والمغرب'],
      enCaps: ['Sun & night arc', 'Real-time position', 'Sunrise & Maghrib']
    },
    {
      id: 'clock',
      arName: 'الساعة والهجري',
      enName: 'Islamic Clock',
      arDesc: 'ساعة رقمية بالثواني حسب توقيت المدينة، مع التاريخ الهجري والعد التنازلي للمناسبة الإسلامية القادمة (رمضان، العيد، عرفة...).',
      enDesc: 'Live digital clock in your city timezone paired with the Hijri date and days remaining until the next Islamic occasion.',
      arCaps: ['ساعة بالثواني', 'التاريخ الهجري', 'المناسبة القادمة'],
      enCaps: ['Live seconds clock', 'Hijri date', 'Next occasion countdown']
    },
    {
      id: 'azkar',
      arName: 'الأذكار والسبحة',
      enName: 'Dhikr & Tasbih',
      arDesc: 'ذكر قصير متجدد مع سبحة إلكترونية تفاعلية (+1) وشريط هدف متزامن لحظيًا مع صفحة الأذكار داخل البرنامج.',
      enDesc: 'Rotating short adhkar paired with an interactive (+1) Tasbih counter and goal progress bar synced live with the main app.',
      arCaps: ['تسبيح تفاعلي +1', 'تجدد تلقائي', 'مزامنة مع البرنامج'],
      enCaps: ['Interactive +1 Tasbih', 'Auto-rotating dhikr', 'Synced with app']
    },
    {
      id: 'fasting',
      arName: 'الصيام ورمضان',
      enName: 'Fasting & Ramadan',
      arDesc: 'يكتشف تلقائيًا رمضان، الاثنين والخميس، الأيام البيض، عرفة وعاشوراء، ويعرض العدّاد والشريط حتى الإفطار أو الإمساك.',
      enDesc: 'Automatically detects Ramadan, Mondays & Thursdays, White Days, Arafah, and Ashura with a live Iftar/Imsak countdown and progress bar.',
      arCaps: ['رمضان والأيام البيض', 'عداد الإفطار والإمساك', 'شريط تقدم الصيام'],
      enCaps: ['Ramadan & Sunnah days', 'Iftar / Imsak countdown', 'Fasting progress bar']
    },
    {
      id: 'edgebar',
      arName: 'الشريط العلوي النحيف',
      enName: 'Slim Edge Dock Bar',
      arDesc: 'شريط علوي شفاف رفيع يجمع التاريخ الهجري وموعد الصلاة القادمة والعدّاد وذكرًا قصيرًا في سطر واحد أنيق.',
      enDesc: 'A whisper-thin translucent top bar combining the Hijri date, next prayer time, countdown, and a short dhikr in one calm line.',
      arCaps: ['شريط علوي رفيع', 'معلومات متكاملة', 'بلا تشويش بصري'],
      enCaps: ['Ultra-slim top bar', 'All-in-one strip', 'Distraction-free']
    }
  ];

  function pad2(n) { return n < 10 ? '0' + n : '' + n; }

  function getDemoTimes() {
    var now = new Date();
    var sec = now.getSeconds();
    var remSec = 59 - sec;
    var remMin = 24 - (now.getMinutes() % 5);
    var hm = '01:' + pad2(remMin);
    var hms = '01:' + pad2(remMin) + ':' + pad2(remSec);
    var clock = pad2(now.getHours()) + ':' + pad2(now.getMinutes()) + ':' + pad2(sec);
    var pct = 64 + (sec / 60) * 6;
    return { hm: hm, hms: hms, clock: clock, pct: pct };
  }

  function renderWidgetPreview() {
    var canvas = document.getElementById('widgetCanvas');
    var titleEl = document.getElementById('widgetInfoTitle');
    var descEl = document.getElementById('widgetInfoDesc');
    var capsEl = document.getElementById('widgetInfoCaps');
    if (!canvas) return;

    var w = WIDGETS[activeWidgetIdx];
    var isAr = currentLang === 'ar';
    var t = getDemoTimes();

    titleEl.textContent = isAr ? w.arName : w.enName;
    descEl.textContent = isAr ? w.arDesc : w.enDesc;
    capsEl.innerHTML = (isAr ? w.arCaps : w.enCaps).map(function (c) { return '<li>' + c + '</li>'; }).join('');

    var html = '';
    var prayers = isAr
      ? [['الفجر', '5:18 AM'], ['الشروق', '6:48 AM'], ['الظهر', '11:55 AM'], ['العصر', '2:45 PM'], ['المغرب', '5:04 PM'], ['العشاء', '6:26 PM']]
      : [['Fajr', '5:18 AM'], ['Sunrise', '6:48 AM'], ['Dhuhr', '11:55 AM'], ['Asr', '2:45 PM'], ['Maghrib', '5:04 PM'], ['Isha', '6:26 PM']];

    switch (w.id) {
      case 'classic':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'الصلاة القادمة' : 'Next prayer') + '</span></div>' +
          '<div class="fw-prayer"><b>' + (isAr ? 'العصر' : 'Asr') + '</b><span>2:45 PM</span></div>' +
          '<div class="sim-big" data-live="hms">' + t.hms + '</div>' +
          '<div class="fw-bar" style="margin:8px 0 6px"><i style="width:' + t.pct.toFixed(1) + '%"></i></div>' +
          '<div style="text-align:center;font-size:0.75rem;opacity:0.7">' + (isAr ? 'القاهرة، مصر • 17 رجب 1448 هـ' : 'Cairo, Egypt • 17 Rajab 1448 AH') + '</div>' +
          '</div>';
        break;
      case 'pill':
        html = '<div class="sim-widget">' +
          '<div style="display:flex;align-items:center;justify-content:space-between;gap:14px;margin-bottom:6px">' +
          '<span style="font-weight:600;font-size:0.92rem">' + (isAr ? 'العصر • 2:45 PM' : 'Asr • 2:45 PM') + '</span>' +
          '<span style="font-family:var(--font-mono);font-weight:700;font-size:1.15rem;color:var(--teal-bright);direction:ltr" data-live="hms">' + t.hms + '</span>' +
          '</div><div class="fw-bar"><i style="width:' + t.pct.toFixed(1) + '%"></i></div></div>';
        break;
      case 'schedule':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'مواقيت اليوم' : 'Today\'s times') + '</span></div>' +
          '<div style="text-align:center;font-family:var(--font-mono);font-size:1.15rem;font-weight:700;color:var(--teal-bright);margin-bottom:6px">' + (isAr ? 'العصر  ' : 'Asr  ') + '<span data-live="hms">' + t.hms + '</span></div>' +
          '<div class="fw-bar" style="margin-bottom:8px"><i style="width:' + t.pct.toFixed(1) + '%"></i></div>' +
          prayers.map(function (p, i) {
            return '<div class="sim-row' + (i === 3 ? ' active' : '') + '"><span>' + p[0] + '</span><span style="direction:ltr;font-family:var(--font-mono);font-size:0.82rem">' + p[1] + '</span></div>';
          }).join('') +
          '</div>';
        break;
      case 'timeline':
        html = '<div class="sim-widget wide">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'القاهرة • العصر (' + t.hm + ')' : 'Cairo • Asr (' + t.hm + ')') + '</span></div>' +
          '<div class="sim-tl">' +
          prayers.map(function (p, i) {
            return '<div class="sim-tl-cell' + (i === 3 ? ' active' : '') + '"><span>' + p[0] + '</span><b>' + p[1].replace(' AM','').replace(' PM','') + '</b></div>';
          }).join('') +
          '</div>' +
          '<div class="fw-bar" style="margin-bottom:6px"><i style="width:' + t.pct.toFixed(1) + '%"></i></div>' +
          '<div style="text-align:center;font-size:0.75rem;opacity:0.72">' + (isAr ? '17 رجب 1448 هـ • الأحد 27 ديسمبر 2026' : '17 Rajab 1448 AH • Sunday 27 Dec 2026') + '</div>' +
          '</div>';
        break;
      case 'extras':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'الأوقات الإضافية والقبلة' : 'Extra Times & Qibla') + '</span></div>' +
          '<div class="sim-grid-2">' +
          '<div class="sim-mini-box"><small>' + (isAr ? 'الإمساك' : 'Imsak') + '</small><b>5:08 AM</b></div>' +
          '<div class="sim-mini-box"><small>' + (isAr ? 'الضحى' : 'Duha') + '</small><b>7:03 AM</b></div>' +
          '<div class="sim-mini-box"><small>' + (isAr ? 'منتصف الليل' : 'Midnight') + '</small><b>11:11 PM</b></div>' +
          '<div class="sim-mini-box"><small>' + (isAr ? 'الثلث الأخير' : 'Last Third') + '</small><b>1:13 AM</b></div>' +
          '</div>' +
          '<div style="display:flex;align-items:center;gap:10px">' +
          '<svg width="34" height="34" viewBox="0 0 34 34" style="flex-shrink:0"><circle cx="17" cy="17" r="15" fill="none" stroke="rgba(160,160,160,0.45)" stroke-width="1.5"/><polygon points="17,4 21,19 17,16 13,19" fill="#00c4cc" transform="rotate(136 17 17)"/></svg>' +
          '<span style="font-size:0.84rem;font-weight:600">' + (isAr ? 'القبلة: 136° (جنوب شرق) • 1,286 كم' : 'Qibla: 136° (SE) • 1,286 km') + '</span>' +
          '</div></div>';
        break;
      case 'solar':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'قوس الشمس' : 'Solar Arc') + '</span></div>' +
          '<svg viewBox="0 0 240 66" width="100%" style="max-width:240px;margin:0 auto 6px;display:block">' +
          '<line x1="10" y1="54" x2="230" y2="54" stroke="rgba(160,160,160,0.35)" stroke-width="1.2"/>' +
          '<path d="M16 54 Q120 -18 224 54" fill="none" stroke="rgba(234,179,8,0.65)" stroke-width="2.2"/>' +
          '<circle cx="152" cy="24" r="7" fill="#ffc400"/><circle cx="152" cy="24" r="13" fill="rgba(255,196,0,0.2)"/>' +
          '</svg>' +
          '<div style="text-align:center;font-weight:600;margin-bottom:3px">' + (isAr ? 'العصر • ' : 'Asr • ') + '<span data-live="hms">' + t.hms + '</span></div>' +
          '<div style="text-align:center;font-size:0.76rem;opacity:0.72;direction:ltr">' + (isAr ? 'الشروق 6:48 AM  •  المغرب 5:04 PM' : 'Sunrise 6:48 AM  •  Maghrib 5:04 PM') + '</div>' +
          '</div>';
        break;
      case 'clock':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'القاهرة، مصر' : 'Cairo, Egypt') + '</span></div>' +
          '<div class="sim-big" data-live="clock">' + t.clock + '</div>' +
          '<div style="text-align:center;font-weight:600;margin-top:4px">' + (isAr ? '17 رجب 1448 هـ' : '17 Rajab 1448 AH') + '</div>' +
          '<div style="text-align:center;font-size:0.78rem;opacity:0.72;margin-top:2px">' + (isAr ? 'أول أيام شهر رمضان المبارك (43 يوم)' : 'First day of Ramadan (43 days)') + '</div>' +
          '</div>';
        break;
      case 'azkar':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'منبه الأذكار' : 'Dhikr & Tasbih') + '</span></div>' +
          '<div style="text-align:center;font-family:var(--font-editorial);font-size:1.1rem;line-height:1.65;margin-bottom:10px" id="demoDhikrText">' + demoDhikrs[demoDhikrIdx] + '</div>' +
          '<div class="fw-bar" style="margin-bottom:10px"><i id="demoTasbihBar" style="width:' + Math.min(100, (demoTasbih / 33) * 100).toFixed(1) + '%"></i></div>' +
          '<div style="display:flex;align-items:center;justify-content:space-between;gap:8px">' +
          '<span style="font-family:var(--font-mono);font-weight:600" id="demoTasbihVal">' + demoTasbih + ' / 33</span>' +
          '<div style="display:flex;gap:6px">' +
          '<button type="button" class="pill-btn" id="demoTasbihBtn" style="height:30px;padding:0 12px">+1</button>' +
          '<button type="button" class="pill-btn" id="demoDhikrNext" style="height:30px;padding:0 10px">↻</button>' +
          '</div></div></div>';
        break;
      case 'fasting':
        html = '<div class="sim-widget">' +
          '<div class="sim-top"><div class="sim-dots"><span>📌</span><span>×</span></div><span>' + (isAr ? 'الصيام' : 'Fasting') + '</span></div>' +
          '<div style="text-align:center;font-size:0.84rem;font-weight:600;margin-bottom:2px">' + (isAr ? 'صيام الاثنين والخميس • باقي على الإفطار' : 'Monday/Thursday Fast • Until Iftar') + '</div>' +
          '<div class="sim-big">03:18:42</div>' +
          '<div class="fw-bar" style="margin:8px 0 6px"><i style="width:72%"></i></div>' +
          '<div style="text-align:center;font-size:0.75rem;opacity:0.72;direction:ltr">' + (isAr ? 'الإمساك 5:08 AM  •  المغرب 5:04 PM' : 'Imsak 5:08 AM  •  Maghrib 5:04 PM') + '</div>' +
          '</div>';
        break;
      case 'edgebar':
        html = '<div class="sim-widget wide" style="padding:10px 16px">' +
          '<div style="text-align:center;font-size:0.84rem;font-weight:600;white-space:nowrap;overflow:hidden;text-overflow:ellipsis">' +
          (isAr
            ? '17 رجب 1448 هـ  •  العصر 2:45 PM (<span data-live="hms">' + t.hms + '</span>)  •  سبحان الله وبحمده'
            : '17 Rajab 1448 AH  •  Asr 2:45 PM (<span data-live="hms">' + t.hms + '</span>)  •  SubhanAllah wa bihamdihi') +
          '</div></div>';
        break;
    }

    canvas.innerHTML = html;

    var tasbihBtn = document.getElementById('demoTasbihBtn');
    if (tasbihBtn) {
      tasbihBtn.addEventListener('click', function () {
        demoTasbih = demoTasbih >= 33 ? 1 : demoTasbih + 1;
        var val = document.getElementById('demoTasbihVal');
        var bar = document.getElementById('demoTasbihBar');
        if (val) val.textContent = demoTasbih + ' / 33';
        if (bar) bar.style.width = ((demoTasbih / 33) * 100).toFixed(1) + '%';
      });
    }
    var dhikrBtn = document.getElementById('demoDhikrNext');
    if (dhikrBtn) {
      dhikrBtn.addEventListener('click', function () {
        demoDhikrIdx = (demoDhikrIdx + 1) % demoDhikrs.length;
        var dt = document.getElementById('demoDhikrText');
        if (dt) dt.textContent = demoDhikrs[demoDhikrIdx];
      });
    }
  }

  function renderWidgetTabs() {
    var host = document.getElementById('widgetTabs');
    if (!host) return;
    var isAr = currentLang === 'ar';
    host.innerHTML = WIDGETS.map(function (w, idx) {
      return '<button type="button" role="tab" class="w-tab' + (idx === activeWidgetIdx ? ' active' : '') + '" aria-selected="' + (idx === activeWidgetIdx) + '" data-widx="' + idx + '">' + (isAr ? w.arName : w.enName) + '</button>';
    }).join('');
    host.querySelectorAll('.w-tab').forEach(function (btn) {
      btn.addEventListener('click', function () {
        activeWidgetIdx = parseInt(btn.getAttribute('data-widx'), 10) || 0;
        renderWidgetTabs();
        renderWidgetPreview();
      });
    });
  }

  function startLiveClock() {
    setInterval(function () {
      var t = getDemoTimes();
      var heroC = document.getElementById('heroLiveCount');
      var heroB = document.getElementById('heroLiveBar');
      if (heroC) heroC.textContent = t.hms;
      if (heroB) heroB.style.width = t.pct.toFixed(1) + '%';
      document.querySelectorAll('[data-live="hms"]').forEach(function (el) { el.textContent = t.hms; });
      document.querySelectorAll('[data-live="clock"]').forEach(function (el) { el.textContent = t.clock; });
    }, 1000);
  }

  /* Theme */
  function applyTheme(theme) {
    document.documentElement.setAttribute('data-theme', theme);
    var icon = document.getElementById('themeIcon');
    if (icon) {
      icon.innerHTML = theme === 'dark'
        ? '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41"/>'
        : '<path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z"/>';
    }
    try { localStorage.setItem('fpt-theme', theme); } catch (e) {}
  }

  function initTheme() {
    var saved = null;
    try { saved = localStorage.getItem('fpt-theme'); } catch (e) {}
    var initial = saved || (window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark');
    applyTheme(initial);
    var btn = document.getElementById('themeToggle');
    if (btn) {
      btn.addEventListener('click', function () {
        var next = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
        applyTheme(next);
      });
    }
  }

  /* Language */
  function setLang(lang) {
    currentLang = lang;
    document.documentElement.lang = lang;
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
    document.title = lang === 'ar'
      ? 'Fluent Prayer Times — مواقيت الصلاة لويندوز 11'
      : 'Fluent Prayer Times — Native Prayer Times for Windows 11';

    document.querySelectorAll('[data-i18n]').forEach(function (el) {
      var key = el.getAttribute('data-i18n');
      if (!arText.has(el)) arText.set(el, el.textContent);
      el.textContent = lang === 'en' && EN[key] ? EN[key] : arText.get(el);
    });
    var toggle = document.getElementById('langToggle');
    if (toggle) toggle.textContent = lang === 'ar' ? 'EN' : 'عربي';
    try { localStorage.setItem('fpt-lang', lang); } catch (e) {}
    renderWidgetTabs();
    renderWidgetPreview();
    updateStageCounter();
  }

  function initLang() {
    var saved = null;
    try { saved = localStorage.getItem('fpt-lang'); } catch (e) {}
    var btn = document.getElementById('langToggle');
    if (btn) {
      btn.addEventListener('click', function () {
        setLang(currentLang === 'ar' ? 'en' : 'ar');
      });
    }
    if (saved === 'en') setLang('en');
    else {
      renderWidgetTabs();
      renderWidgetPreview();
    }
  }

  /* Mobile Nav */
  function initMobileNav() {
    var burger = document.getElementById('burgerBtn');
    var drawer = document.getElementById('mobileNav');
    if (!burger || !drawer) return;
    burger.addEventListener('click', function () {
      var open = drawer.classList.toggle('open');
      burger.setAttribute('aria-expanded', String(open));
    });
    drawer.querySelectorAll('a').forEach(function (a) {
      a.addEventListener('click', function () {
        drawer.classList.remove('open');
        burger.setAttribute('aria-expanded', 'false');
      });
    });
  }

  /* Feature Stage */
  var stageTabs = [];
  var stageIdx = 0;

  function toArabicDigits(n) {
    return String(n).replace(/\d/g, function (d) { return '٠١٢٣٤٥٦٧٨٩'[d]; });
  }

  function updateStageCounter() {
    var counter = document.getElementById('stageCounter');
    if (!counter || !stageTabs.length) return;
    var a = pad2(stageIdx + 1);
    var b = pad2(stageTabs.length);
    counter.textContent = currentLang === 'ar' ? (toArabicDigits(a) + ' / ' + toArabicDigits(b)) : (a + ' / ' + b);
  }

  function selectStage(idx) {
    if (!stageTabs.length) return;
    stageIdx = (idx + stageTabs.length) % stageTabs.length;
    stageTabs.forEach(function (tab, i) {
      tab.setAttribute('aria-selected', i === stageIdx ? 'true' : 'false');
    });
    var img = document.getElementById('stageImg');
    var shot = stageTabs[stageIdx].getAttribute('data-shot');
    if (img && shot) img.src = shot;
    updateStageCounter();
  }

  function initFeatureStage() {
    stageTabs = Array.prototype.slice.call(document.querySelectorAll('.feat-item'));
    stageTabs.forEach(function (tab, i) {
      tab.addEventListener('click', function () { selectStage(i); });
    });
    var prev = document.getElementById('stagePrev');
    var next = document.getElementById('stageNext');
    if (prev) prev.addEventListener('click', function () { selectStage(stageIdx - 1); });
    if (next) next.addEventListener('click', function () { selectStage(stageIdx + 1); });
    updateStageCounter();
  }

  /* Gallery & Lightbox */
  var galleryCards = [];
  var lbIdx = 0;

  function showLightbox(idx) {
    var dlg = document.getElementById('lightbox');
    var img = document.getElementById('lbImg');
    var cap = document.getElementById('lbCap');
    if (!dlg || !galleryCards.length) return;
    lbIdx = (idx + galleryCards.length) % galleryCards.length;
    var card = galleryCards[lbIdx];
    var cardImg = card.querySelector('img');
    var cardCap = card.querySelector('figcaption');
    if (img && cardImg) img.src = cardImg.src;
    if (cap && cardCap) cap.textContent = cardCap.textContent;
    if (!dlg.open) dlg.showModal();
  }

  function initLightbox() {
    galleryCards = Array.prototype.slice.call(document.querySelectorAll('.shot-card'));
    galleryCards.forEach(function (c, i) {
      c.addEventListener('click', function () { showLightbox(i); });
    });
    var dlg = document.getElementById('lightbox');
    var closeBtn = document.getElementById('lbClose');
    var prevBtn = document.getElementById('lbPrev');
    var nextBtn = document.getElementById('lbNext');
    if (closeBtn && dlg) closeBtn.addEventListener('click', function () { dlg.close(); });
    if (prevBtn) prevBtn.addEventListener('click', function () { showLightbox(lbIdx - 1); });
    if (nextBtn) nextBtn.addEventListener('click', function () { showLightbox(lbIdx + 1); });
    if (dlg) {
      dlg.addEventListener('click', function (e) { if (e.target === dlg) dlg.close(); });
    }
    window.addEventListener('keydown', function (e) {
      if (!dlg || !dlg.open) return;
      if (e.key === 'ArrowLeft') showLightbox(lbIdx + (currentLang === 'ar' ? 1 : -1));
      if (e.key === 'ArrowRight') showLightbox(lbIdx + (currentLang === 'ar' ? -1 : 1));
    });
  }

  /* Reveal on Scroll */
  var revealEls = [];
  function checkReveal() {
    var vh = window.innerHeight || 800;
    for (var i = revealEls.length - 1; i >= 0; i--) {
      if (revealEls[i].getBoundingClientRect().top < vh * 0.94) {
        revealEls[i].classList.add('in');
        revealEls.splice(i, 1);
      }
    }
  }

  function initReveal() {
    document.documentElement.classList.add('js');
    revealEls = Array.prototype.slice.call(document.querySelectorAll('.reveal'));
    checkReveal();
    window.addEventListener('scroll', checkReveal, { passive: true });
    window.addEventListener('resize', checkReveal);
    setTimeout(checkReveal, 300);
  }

  /* Scroll Chrome */
  function initScroll() {
    var bar = document.getElementById('progress');
    var nav = document.getElementById('nav');
    function onScroll() {
      var h = document.documentElement;
      var max = h.scrollHeight - h.clientHeight;
      var pct = max > 0 ? (h.scrollTop / max) * 100 : 0;
      if (bar) bar.style.width = pct.toFixed(2) + '%';
      if (nav) nav.classList.toggle('solid', h.scrollTop > 16);
    }
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();
  }

  /* Live GitHub Release Sync */
  function applyReleaseData(data) {
    if (!data || !data.version) return;
    var v = data.version;
    var arValues = {
      'hero.eyebrow': 'تطبيق ويندوز مفتوح المصدر · الإصدار ' + v,
      'hero.cta1': 'حمّل الإصدار ' + v,
      'dl.title': 'الإصدار ' + v,
      'dl.published': data.publishedAr || ''
    };
    EN['hero.eyebrow'] = 'Open-source Windows app · Version ' + v;
    EN['hero.cta1'] = 'Download Version ' + v;
    EN['dl.title'] = 'Version ' + v;
    if (data.publishedEn) EN['dl.published'] = data.publishedEn;

    if (data.installer && data.installer.sizeMb) {
      arValues['dl.installerSize'] = data.installer.sizeMb + ' ميجابايت · Windows 10/11 x64';
      EN['dl.installerSize'] = data.installer.sizeMb + ' MB · Windows 10/11 x64';
    }
    if (data.portable && data.portable.sizeMb) {
      arValues['dl.portableSize'] = data.portable.sizeMb + ' ميجابايت · فك الضغط والتشغيل فورًا';
      EN['dl.portableSize'] = data.portable.sizeMb + ' MB · Extract & run immediately';
    }
    if (data.full && data.full.sizeMb) {
      arValues['dl.fullSize'] = data.full.sizeMb + ' ميجابايت · المثبّت + النسخة المحمولة';
      EN['dl.fullSize'] = data.full.sizeMb + ' MB · Installer + Portable together';
    }

    Object.keys(arValues).forEach(function (key) {
      if (!arValues[key]) return;
      document.querySelectorAll('[data-i18n="' + key + '"]').forEach(function (el) {
        arText.set(el, arValues[key]);
        el.textContent = currentLang === 'en' ? EN[key] : arValues[key];
      });
    });

    var tagEl = document.getElementById('releaseTag');
    if (tagEl && data.tag) tagEl.textContent = data.tag;

    function wireDl(id, asset) {
      var el = document.getElementById(id);
      if (!el || !asset) return;
      if (asset.url) el.href = asset.url;
      var b = el.querySelector('b');
      if (b && asset.name) b.textContent = asset.name;
    }
    wireDl('dlInstaller', data.installer);
    wireDl('dlPortable', data.portable);
    wireDl('dlFull', data.full);

    var relLink = document.getElementById('allReleasesLink');
    if (relLink && data.releaseUrl) relLink.href = data.releaseUrl;
    var sumLink = document.getElementById('checksumsLink');
    if (sumLink && data.checksumsUrl) sumLink.href = data.checksumsUrl;
  }

  function parseGithubRelease(rel) {
    if (!rel || !rel.assets) return null;
    var tag = rel.tag_name || '';
    var ver = tag.replace(/^v/i, '');
    var inst = rel.assets.find(function (a) { return /installer-win-x64\.exe$/i.test(a.name); });
    var port = rel.assets.find(function (a) { return /portable-win-x64\.zip$/i.test(a.name); });
    var full = rel.assets.find(function (a) { return /full-win-x64\.zip$/i.test(a.name); });
    var sums = rel.assets.find(function (a) { return /^SHA256SUMS\.txt$/i.test(a.name); });
    if (!inst) return null;
    var dt = new Date(rel.published_at || rel.created_at || Date.now());
    var arM = ['يناير','فبراير','مارس','أبريل','مايو','يونيو','يوليو','أغسطس','سبتمبر','أكتوبر','نوفمبر','ديسمبر'];
    var enM = ['January','February','March','April','May','June','July','August','September','October','November','December'];
    function pack(a) {
      return a ? { name: a.name, url: a.browser_download_url, sizeMb: (a.size / 1000000).toFixed(1) } : null;
    }
    return {
      tag: tag,
      version: ver,
      releaseUrl: rel.html_url,
      publishedAr: 'نُشر في ' + dt.getUTCDate() + ' ' + arM[dt.getUTCMonth()] + ' ' + dt.getUTCFullYear(),
      publishedEn: 'Published ' + dt.getUTCDate() + ' ' + enM[dt.getUTCMonth()] + ' ' + dt.getUTCFullYear(),
      installer: pack(inst),
      portable: pack(port),
      full: pack(full),
      checksumsUrl: sums ? sums.browser_download_url : rel.html_url
    };
  }

  function syncLatestRelease() {
    if (typeof fetch !== 'function') return;
    fetch('https://api.github.com/repos/Star-Dust-0/fluent-prayer-times/releases/latest')
      .then(function (r) { return r.ok ? r.json() : Promise.reject(); })
      .then(function (rel) {
        var parsed = parseGithubRelease(rel);
        if (parsed) applyReleaseData(parsed);
        else return Promise.reject();
      })
      .catch(function () {
        return fetch('release.json', { cache: 'no-store' })
          .then(function (r) { return r.ok ? r.json() : null; })
          .then(function (d) { if (d) applyReleaseData(d); })
          .catch(function () {});
      });
  }

  function boot() {
    initTheme();
    initLang();
    syncLatestRelease();
    initMobileNav();
    initFeatureStage();
    initLightbox();
    initReveal();
    initScroll();
    startLiveClock();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }
})();
