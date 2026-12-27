using FluentPrayerTimes;
using System.Security.Cryptography;
using System.Text.Json;

int checks = 0;
void Check(string name, bool valid) { checks++; Console.WriteLine((valid ? "PASS " : "FAIL ") + name); if (!valid) throw new Exception(name); }
var clock = new Clock();
var retry = new ReloadPolicy(clock);
Check("first load due", retry.Due);
Check("one reload begins", retry.Begin());
Check("overlap blocked", !retry.Begin() && !retry.Due);
retry.Finish(false);
clock.Advance(9); Check("failed retry waits", !retry.Due);
clock.Advance(2); Check("failed retry eventually due", retry.Due);
for (int i = 0; i < 8; i++) { retry.Begin(); retry.Finish(false); clock.Advance(301); Check("bounded backoff " + i, retry.Due); }
// A wall-clock/selected-city change cannot affect a monotonic timestamp.
clock.Wall = DateTimeOffset.UtcNow.AddHours(7); retry.Begin(); retry.Finish(false); Check("east timezone no immediate retry", !retry.Due);
clock.Wall = clock.Wall.AddHours(-14); clock.Advance(301); Check("west timezone cannot suppress retry", retry.Due);

var temp = Path.Combine(Path.GetTempPath(), "fpt-regression-" + Guid.NewGuid()); Directory.CreateDirectory(temp);
try
{
    string file = Path.Combine(temp, "settings.json");
    Storage.Write(file, "{\"Lang\":\"ar\",\"IqamaMin\":[25,0,30,20,15,20]}");
    Storage.Write(file, "{\"Lang\":\"en\"}");
    Check("atomic save replacement", Storage.Read<Settings>(file)?.Lang == "en");
    File.WriteAllText(file, "{broken");
    var recovered = Storage.Read<Settings>(file);
    Check("truncated settings recover backup", recovered?.Lang == "ar" && recovered.IqamaFor(2) == 30);
    Check("corrupt original preserved", Directory.GetFiles(temp, "settings.json.corrupt-*").Length == 1);
    Check("missing settings require first-run detection", Settings.Load().Location != null);
    string installer = Path.Combine(temp, "setup.exe");
    byte[] bytes = new byte[128]; bytes[0] = 77; bytes[1] = 90; File.WriteAllBytes(installer, bytes);
    var asset = new UpdateAsset("https://github.com/Star-Dust-0/fluent-prayer-times/releases/download/v1.3.8/setup.exe", "setup.exe", bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)));
    UpdateInstaller.Verify(installer, asset); Check("valid checksum accepted", true);
    foreach (string? hash in new string?[] { null, "", "xyz", new string('0', 64) })
    {
        bool rejected = false; try { UpdateInstaller.Verify(installer, asset with { Sha256 = hash }); } catch (InvalidDataException) { rejected = true; }
        Check("missing/invalid/mismatched checksum rejected " + hash?.Length, rejected);
    }
    string Release(string assets) => "{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v1.3.8\",\"assets\":" + assets + "}";
    using var empty = JsonDocument.Parse(Release("[]"));
    Check("incomplete release not an exception", UpdateCatalog.Select(empty.RootElement, new Version(1,3,7)) == null);
    foreach (string unfinished in new[] { "{}", "{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v1.4.0\"}", "{\"draft\":false,\"prerelease\":false,\"tag_name\":\"v1.4\",\"assets\":[]}" })
    {
        using var partial = JsonDocument.Parse(unfinished);
        Check("unfinished release metadata rejected safely", UpdateCatalog.Select(partial.RootElement, new Version(1,3,7)) == null);
    }
    string ReleaseAsset(string digest) => "[{\"name\":\"FluentPrayerTimes-v1.3.8-installer-win-x64.exe\",\"size\":128,\"browser_download_url\":\"https://github.com/Star-Dust-0/fluent-prayer-times/releases/download/v1.3.8/setup.exe\"" + digest + "}]";
    using var noDigest = JsonDocument.Parse(Release(ReleaseAsset("")));
    Check("digestless release refused", UpdateCatalog.Select(noDigest.RootElement, new Version(1,3,7)) == null);
    using var good = JsonDocument.Parse(Release(ReleaseAsset(",\"digest\":\"sha256:" + asset.Sha256 + "\"")));
    Check("digest-bearing release selected", UpdateCatalog.Select(good.RootElement, new Version(1,3,7))?.Sha256 == asset.Sha256);
}
finally { Directory.Delete(temp, true); }
foreach (int offset in new[] { -7, -2, 2, 3, 7 })
{
    string zone = "Etc/GMT" + (offset >= 0 ? "-" : "+") + Math.Abs(offset);
    var resolved = Times.ResolveZone(zone)!;
    Check("fixed zone " + zone, resolved.BaseUtcOffset == TimeSpan.FromHours(offset));
    Check("zone resolution cached " + zone, ReferenceEquals(resolved, Times.ResolveZone(zone)));
}
var settings = new Settings { CalculationMethod = 5, Location = new Loc { Tz = "Africa/Cairo" } };
var date = new DateTime(2026, 11, 13);
var local = Times.LocalDay(settings, date, null)!;
Check("offline Egypt has all six times", local.T.Count == 6);
Check("offline preserves accepted formula", local.T.SequenceEqual(SolarCalc.Compute(date, settings.Location.Lat, settings.Location.Lon, 2, 5, null, null, 1, 3)!));
Check("unsupported local method not invented", Times.LocalDay(new Settings { CalculationMethod = 4, Location = settings.Location }, date, null) == null);
Check("unknown timezone not device timezone", Times.LocalDay(new Settings { CalculationMethod = 5, Location = new Loc { Tz = "Missing/Zone" } }, date, null) == null);
settings.CalculationMethod = -1;
Check("auto method retained offline", Times.LocalDay(settings, date, local)?.Method == 5);
var times = new Dictionary<string,string> { ["Fajr"]="04:00", ["Sunrise"]="05:30", ["Dhuhr"]="12:00", ["Asr"]="15:00", ["Maghrib"]="18:00", ["Isha"]="19:00" };
settings.IqamaMin = new[] {20,0,20,20,180,20};
Check("long Maghrib iqama never hides Isha", Times.State(date.AddHours(19), times, times, settings)?.Phase == Times.Phase.Adhan && Times.State(date.AddHours(19), times, times, settings)?.Idx == 5);
var late = new Dictionary<string,string>(times) { ["Isha"]="23:50" };
Check("late Isha iqama survives midnight", Times.State(date.AddDays(1).AddMinutes(2), times, times, settings, late) is { Phase:Times.Phase.Iqama, Idx:5 });
Check("no tomorrow data means no invented next time", Times.Next(date.AddHours(23), times, null) == null);

string offlineCache = Path.Combine(Path.GetTempPath(), "fpt-offline-" + Guid.NewGuid() + ".json");
try
{
    int requests = 0;
    Task<Day> Failure(Settings _, DateTime __) { requests++; throw new HttpRequestException("offline"); }
    var offlineSettings = new Settings { CalculationMethod = 5, Location = new Loc { Tz = "Africa/Cairo" } };
    var offlineResult = await Times.LoadCore(offlineSettings, Failure, offlineCache);
    Check("fresh offline load calculates today and tomorrow", offlineResult.Offline && offlineResult.Today != null && offlineResult.Tomorrow != null);
    Check("offline failure has only two attempts", requests == 2);
    var saved = Storage.Read<Dictionary<string,Day>>(offlineCache)!;
    Check("offline cache stores week ahead", saved.Count >= 8);
    requests = 0;
    var online = await Times.LoadCore(offlineSettings, (_, _) => { requests++; return Task.FromResult(offlineResult.Today! with { Local = false }); }, offlineCache);
    Check("returning network replaces local fallback", !online.Offline && requests == 2 && !online.Today!.Local);
}
finally { foreach (var file in Directory.GetFiles(Path.GetDirectoryName(offlineCache)!, Path.GetFileName(offlineCache) + "*")) File.Delete(file); }
var rateLimit = new RateLimit();
using (var limited = new HttpClient(new Network.RetryHandler(rateLimit)))
{
    using var response = await limited.GetAsync("https://rate-limit-test.invalid/test");
    Check("429 returned without retry storm", response.StatusCode == System.Net.HttpStatusCode.TooManyRequests && rateLimit.Requests == 1);
    bool held = false;
    try { await limited.GetAsync("https://rate-limit-test.invalid/test"); } catch (HttpRequestException) { held = true; }
    Check("Retry-After prevents another request", held && rateLimit.Requests == 1);
}

var afterMidnight = new Dictionary<string,string>(times) { ["Isha"] = "00:12" };
Check("00:12 Isha belongs to next civil day", Times.PrayerAt(date, afterMidnight, 5) == date.AddDays(1).AddMinutes(12));
Check("late-night next prayer is Isha before tomorrow Fajr", Times.Next(date.AddHours(23), afterMidnight, times)?.idx == 5);
Check("00:12 Isha adhan after midnight", Times.State(date.AddDays(1).AddMinutes(12), times, times, settings, afterMidnight) is { Phase: Times.Phase.Adhan, Idx: 5 });

// v2.0 feature regression checks
double cairoQibla = IslamicCalc.QiblaAngle(30.0444, 31.2357);
Check("Cairo Qibla angle ~136 deg", cairoQibla > 134 && cairoQibla < 138);
double nyQibla = IslamicCalc.QiblaAngle(40.7128, -74.006);
Check("New York Qibla angle ~58 deg", nyQibla > 56 && nyQibla < 61);
Check("Cairo distance to Kaaba ~1286 km", IslamicCalc.DistanceToKaabaKm(30.0444, 31.2357) is > 1200 and < 1350);
var extras = IslamicCalc.ComputeExtraTimes(date, times, times)!;
Check("Imsak is 10 min before Fajr", extras.Imsak == "03:50");
Check("Duha is 15 min after Sunrise", extras.Duha == "05:45");
Check("Midnight between Maghrib and Fajr", extras.Midnight == "23:00");
Check("Last third of night", extras.LastThird == "00:40");
var (dayProg, isDay) = IslamicCalc.SolarProgress(date.AddHours(11.75), times);
Check("Midday solar progress ~0.5", isDay && dayProg > 0.45 && dayProg < 0.55);
var fasting = IslamicCalc.GetFastingInfo(date.AddHours(12), times, times, 0)!;
Check("Fasting progress at noon", fasting.IsFastingNow && fasting.Progress > 0.4 && fasting.Progress < 0.7 && fasting.Imsak == "03:50" && fasting.Iftar == "18:00");
Check("Next occasion found", IslamicCalc.NextOccasion(date, 0) != null);
var offsetSettings = new Settings { PrayerOffsets = new[] { 5, 0, -3, 0, 2, 0 } };
var shifted = Times.ApplyOffsets(times, offsetSettings);
Check("Manual offsets applied accurately", shifted["Fajr"] == "04:05" && shifted["Dhuhr"] == "11:57" && shifted["Maghrib"] == "18:02");
Check("24h formatting", Times.FormatTime("15:30", true) == "15:30" && Times.FormatTime("15:30", false) == "3:30 PM");

// Real inter-prayer progress calculation checks
var progSettings = new Settings();
var winter = new Dictionary<string, string> { ["Fajr"] = "05:18", ["Sunrise"] = "06:48", ["Dhuhr"] = "11:55", ["Asr"] = "14:40", ["Maghrib"] = "17:00", ["Isha"] = "18:24" };
var beforeIsha = date.AddHours(18).AddMinutes(4); // 20 min left of 84 min (Maghrib 17:00 -> Isha 18:24) => 64/84 = 0.7619
var dispIsha = Times.State(beforeIsha, winter, winter, progSettings, winter)!;
double progIsha = Times.PrayerProgress(beforeIsha, dispIsha, winter, winter, progSettings);
Check("Maghrib-to-Isha progress reflects actual 84m interval (~76%)", dispIsha.Phase == Times.Phase.Next && Math.Abs(progIsha - (64.0 / 84.0)) < 0.005);

var lateNight = date.AddHours(23).AddMinutes(30); // 5h48m left of 10h54m (Isha 18:24 -> tomorrow Fajr 05:18) => 306/654 = 0.4679
var dispTomFajr = Times.State(lateNight, winter, winter, progSettings, winter)!;
double progTomFajr = Times.PrayerProgress(lateNight, dispTomFajr, winter, winter, progSettings);
Check("Isha-to-tomorrow-Fajr progress reflects full night (~46.8%)", dispTomFajr.Phase == Times.Phase.Next && Math.Abs(progTomFajr - (306.0 / 654.0)) < 0.005);

var preFajr = date.AddHours(2).AddMinutes(0); // yesterday Isha 18:24 -> today Fajr 05:18 (654m); elapsed 7h36m (456m) => 456/654 = 0.6972
var dispTodayFajr = Times.State(preFajr, winter, winter, progSettings, winter)!;
double progTodayFajr = Times.PrayerProgress(preFajr, dispTodayFajr, winter, winter, progSettings);
Check("Yesterday-Isha-to-today-Fajr progress after midnight (~69.7%)", dispTodayFajr.Phase == Times.Phase.Next && Math.Abs(progTodayFajr - (456.0 / 654.0)) < 0.005);

var midDhuhrAsr = date.AddHours(13).AddMinutes(17).AddSeconds(30); // midpoint of Dhuhr 11:55 -> Asr 14:40 (165m) => 0.5
var dispAsr = Times.State(midDhuhrAsr, winter, winter, progSettings, winter)!;
double progAsr = Times.PrayerProgress(midDhuhrAsr, dispAsr, winter, winter, progSettings);
Check("Dhuhr-to-Asr midpoint progress is 50%", dispAsr.Phase == Times.Phase.Next && Math.Abs(progAsr - 0.5) < 0.005);

var atAdhan = date.AddHours(17).AddMinutes(0).AddSeconds(15);
var dispAdhan = Times.State(atAdhan, winter, winter, progSettings, winter)!;
Check("Adhan phase progress is 100%", Times.PrayerProgress(atAdhan, dispAdhan, winter, winter, progSettings) == 1.0);

var inIqama = date.AddHours(17).AddMinutes(5); // Maghrib iqama default 10 min -> 5m elapsed = 50%
var dispIqama = Times.State(inIqama, winter, winter, progSettings, winter)!;
double progIqama = Times.PrayerProgress(inIqama, dispIqama, winter, winter, progSettings);
Check("Iqama phase progress reflects elapsed iqama time", dispIqama.Phase == Times.Phase.Iqama && Math.Abs(progIqama - (5.0 / progSettings.IqamaFor(4))) < 0.01);

// v2.1 native & widget regression checks
var resetClock = new Clock();
var resetPolicy = new ReloadPolicy(resetClock);
resetPolicy.Begin();
resetPolicy.Finish(false);
Check("policy waits after failure before reset", !resetPolicy.Due);
resetPolicy.Reset();
Check("policy immediately due after wake/time Reset()", resetPolicy.Due);

var v21Settings = new Settings
{
    WidgetShowSeconds = true,
    WidgetShowMeta = true,
    WidgetShowProgress = false,
    WidgetBackdrop = "micaalt",
    WidgetAccentBorder = true,
    WidgetHideFullscreen = false,
    UseSystemAccent = true,
    RespectFocusAssist = true,
    GlobalHotkeyEnabled = true
};
var v21RoundTrip = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(v21Settings))!;
Check("v2.1 widget & native settings round-trip",
    v21RoundTrip.WidgetShowSeconds && v21RoundTrip.WidgetShowMeta && !v21RoundTrip.WidgetShowProgress &&
    v21RoundTrip.WidgetBackdrop == "micaalt" && v21RoundTrip.WidgetAccentBorder && !v21RoundTrip.WidgetHideFullscreen &&
    v21RoundTrip.UseSystemAccent && v21RoundTrip.RespectFocusAssist && v21RoundTrip.GlobalHotkeyEnabled);
var v21Default = new Settings();
Check("v2.1 default settings safe for existing users & CI",
    !v21Default.WidgetShowSeconds && !v21Default.WidgetShowMeta && v21Default.WidgetShowProgress &&
    v21Default.WidgetBackdrop == "acrylic" && !v21Default.WidgetAccentBorder && v21Default.WidgetHideFullscreen &&
    !v21Default.UseSystemAccent && !v21Default.RespectFocusAssist && !v21Default.GlobalHotkeyEnabled);

var occ1 = IslamicCalc.NextOccasion(date, 0);
var occ2 = IslamicCalc.NextOccasion(date.AddHours(6), 0);
Check("NextOccasion cached consistently within same day", occ1 != null && occ2 != null && occ1 == occ2);

Console.WriteLine($"{checks} resilience checks passed");

sealed class Clock : TimeProvider
{
    private long seconds;
    internal DateTimeOffset Wall = DateTimeOffset.UtcNow;
    public override long TimestampFrequency => 1;
    public override long GetTimestamp() => seconds;
    public override DateTimeOffset GetUtcNow() => Wall;
    internal void Advance(long value) => seconds += value;
}

sealed class RateLimit : HttpMessageHandler
{
    internal int Requests;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        Requests++;
        var response = new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(2));
        return Task.FromResult(response);
    }
}
