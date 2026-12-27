# Fluent Prayer Times 2.1.0

تحديث رئيسي يرفع مستوى التكامل الأصلي مع نظام ويندوز 10 و11، ويعزز الأداء والاستقرار، ويوسّع محرّك الويدجتس إلى 10 ويدجتس مع خيارات تخصيص ومعلومات أوسع.

A major update deepening native Windows 10/11 API integration, boosting runtime stability and performance, and expanding the desktop widget suite to 10 widgets with richer information and customization.

---

## ✨ أبرز الإضافات والتحسينات / What's New

### 🪟 تكامل أعمق مع Windows Native APIs
- **إشعارات ويندوز الأصلية (Windows App Notifications):** استبدال إشعارات البالون القديمة بإشعارات Windows 10/11 Toast الأصلية مع **زر «إيقاف الصوت» مباشرة داخل الإشعار** عند الأذان والإقامة (مع رجوع تلقائي آمن عند عدم التوفر).
- **اتّباع لون نظام ويندوز تلقائيًا (System Accent Color):** خيار لمزامنة لون التطبيق والويدجتس لحظيًا مع لون السمة المختار في ويندوز عبر `UISettings.ColorValuesChanged`.
- **الاستجابة الفورية لأحداث النظام:** التقاط رسائل ويندوز الأصلية عند **الاستيقاظ من السكون (`WM_POWERBROADCAST`)**، **تغيير الساعة أو المنطقة الزمنية (`WM_TIMECHANGE`)**، و**تغيير الشاشات أو الدقة (`WM_DISPLAYCHANGE`)** لتحديث المواقيت وإعادة تموضع الويدجتس تلقائيًا.
- **احترام وضع عدم الإزعاج وملء الشاشة (Focus Assist):** خيار لاكتشاف وضع Focus Assist / العروض التقديمية عبر `SHQueryUserNotificationState` وإسكات الأذان والإشعارات تلقائيًا أثناء الاجتماعات أو الألعاب.
- **نوافذ اختيار الملفات الأصلية (`FileOpenPicker` / `FileSavePicker`):** زر **«استعراض…»** لاختيار ملفات الأذان والإقامة المخصصة، ونافذة حفظ أصلية عند تصدير جدول الشهر بصيغة CSV.
- **اختصار لوحة مفاتيح عالمي (`Ctrl+Alt+P`):** تسجيل اختصار ويندوز أصلي عبر `RegisterHotKey` لفتح وإغلاق قائمة المواقيت من أي تطبيق.
- **تصنيف الصوت الأصلي (`MediaPlayerAudioCategory.Alerts`):** تصنيف صوت الأذان والإقامة بشكل صحيح في نظام صوت ويندوز مع تحديث فوري لزر إيقاف الصوت عبر حدث `PlayingChanged`.
- **مزامنة الوضع الداكن مع DWM (`DWMWA_USE_IMMERSIVE_DARK_MODE`):** مظهر متناسق لإطارات وقوائم ويندوز الأصلية في الوضعين الداكن والفاتح.

### 🧩 محرّك الويدجتس المطوّر (10 ويدجتس + خيارات أغنى)
- **ويدجتان جديدان كليًا:**
  - **الأوقات الإضافية والقبلة (Extra Times & Qibla):** يعرض الإمساك، الضحى، منتصف الليل، والثلث الأخير مع **بوصلة قبلة مرئية دوّارة** والدرجة والمسافة إلى الكعبة المشرفة.
  - **الخط الزمني لليوم (Daily Timeline Strip):** شريط أفقي عريض يعرض الصلوات الست جنبًا إلى جنب مع تمييز الصلاة القادمة وشريط التقدم الفعلي والتاريخ الهجري والميلادي.
- **خيارات تخصيص ومعلومات جديدة للويدجتس:**
  - **قوالب سريعة بنقرة واحدة:** *الوضع البسيط*، *لوحة متكاملة*، و*وضع رمضان*.
  - **عرض الثواني في العدّاد (`HH:MM:SS`)** على الويدجتس.
  - **شريط التقدم الحقيقي** في ويدجت الكبسولة والجدول والخط الزمني بجانب البطاقة الكلاسيكية.
  - **عرض المدينة والتاريخ الهجري** في البطاقة الكلاسيكية وويدجت الجدول.
  - **اختيار خلفية الويدجت:** Acrylic شفاف مموّه، Mica Alt، أو بطاقة معتمة أنيقة.
  - **إطار بلون السمة حول الويدجت** وخيار **الإخفاء التلقائي عند ملء الشاشة**.
  - **قائمة كليك يمين موسّعة:** اختيار موضع الالتصاق من 8 مواضع على الشاشة، طبقة الظهور، عرض الثواني، القفل، والتبديل بين الـ 10 أشكال.
  - **دعم الشاشات المتعددة (`DisplayId`):** تذكّر الشاشة التي وُضع عليها كل ويدجت وزر **إعادة ضبط مواقع الويدجتس**.

### ⚡ الاستقرار والأداء وإصلاح الأخطاء
- **إلغاء إنشاء كائنات `SolidColorBrush` و`UISettings` المتكرر كل ثانية:** تقليل ملحوظ في استهلاك المعالج والذاكرة (GC) خاصة عند تشغيل عدة ويدجتس.
- **إيقاف بناء `WidgetSnapshot` تمامًا عند إغلاق الويدجتس**، مع تخزين مؤقت (Caching) لتعديلات الدقائق والمناسبات الهجرية وتقويم أم القرى.
- **مزامنة السبحة الإلكترونية** لحظيًا بين صفحة الأذكار وويدجت الأذكار مع تقليل الكتابة على القرص (Debounced Save).
- **إصلاح جميع تحذيرات المترجم (0 Compiler Warnings)** واستكمال ترجمة جميع النصوص الجديدة إلى اللغات الـ 12.

Prayer calculation formulas and Wathkkir rounding are unchanged.

## Downloads

- **Installer** (`FluentPrayerTimes-v2.1.0-installer-win-x64.exe`): installs in Program Files, migrates previous installations, preserves settings, and offers desktop & startup shortcuts. Administrator approval is required.
- **Portable** (`FluentPrayerTimes-v2.1.0-portable-win-x64.zip`): extract the entire ZIP and run `FluentPrayerTimes.exe`. Keep all files together.
- **Full** (`FluentPrayerTimes-v2.1.0-full-win-x64.zip`): portable app and installer together in one ZIP.

All three downloads include the required .NET, Windows App Runtime, and Visual C++ runtime files. No separate runtime installation is needed. Windows 10 1809+ or Windows 11, x64.

`SHA256SUMS.txt` contains download checksums. The application is not code-signed.

brought to you by Instinct
