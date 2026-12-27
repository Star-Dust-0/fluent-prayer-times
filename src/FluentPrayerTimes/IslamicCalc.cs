using System;
using System.Collections.Generic;
using System.Globalization;

namespace FluentPrayerTimes;

public static class IslamicCalc
{
    private const double KaabaLat = 21.422487;
    private const double KaabaLon = 39.826206;
    private const double EarthRadiusKm = 6371.0;

    public record ExtraTimes(string Imsak, string Duha, string Midnight, string LastThird);

    public record FastingInfo(
        bool IsFastingDay,
        string LabelKey,
        bool IsFastingNow,
        DateTime TargetTime,
        TimeSpan Remaining,
        double Progress,
        string Imsak,
        string Iftar);

    public record OccasionInfo(string NameKey, int DaysUntil, int HijriDay, int HijriMonth);

    public static double QiblaAngle(double lat, double lon)
    {
        double lat1 = lat * Math.PI / 180.0;
        double lon1 = lon * Math.PI / 180.0;
        double lat2 = KaabaLat * Math.PI / 180.0;
        double lon2 = KaabaLon * Math.PI / 180.0;
        double dLon = lon2 - lon1;
        double y = Math.Sin(dLon) * Math.Cos(lat2);
        double x = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLon);
        double deg = Math.Atan2(y, x) * 180.0 / Math.PI;
        return (deg + 360.0) % 360.0;
    }

    public static double DistanceToKaabaKm(double lat, double lon)
    {
        double lat1 = lat * Math.PI / 180.0;
        double lat2 = KaabaLat * Math.PI / 180.0;
        double dLat = (KaabaLat - lat) * Math.PI / 180.0;
        double dLon = (KaabaLon - lon) * Math.PI / 180.0;
        double a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0) +
                   Math.Cos(lat1) * Math.Cos(lat2) * Math.Sin(dLon / 2.0) * Math.Sin(dLon / 2.0);
        double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0.0, 1.0 - a)));
        return EarthRadiusKm * c;
    }

    public static string CardinalKey(double bearing)
    {
        string[] dirs = { "شمال", "شمال شرق", "شرق", "جنوب شرق", "جنوب", "جنوب غرب", "غرب", "شمال غرب" };
        int idx = (int)Math.Round(((bearing % 360.0) + 360.0) % 360.0 / 45.0) % 8;
        return dirs[idx];
    }

    public static ExtraTimes? ComputeExtraTimes(DateTime date, Dictionary<string, string>? today, Dictionary<string, string>? tomorrow = null)
    {
        if (today == null || !today.ContainsKey("Fajr") || !today.ContainsKey("Sunrise") || !today.ContainsKey("Maghrib"))
            return null;
        try
        {
            DateTime fajr = Times.At(date, today["Fajr"]);
            DateTime sunrise = Times.At(date, today["Sunrise"]);
            DateTime maghrib = Times.At(date, today["Maghrib"]);
            DateTime nextFajr = tomorrow != null && tomorrow.TryGetValue("Fajr", out var tf)
                ? Times.At(date, tf, 1)
                : fajr.AddDays(1);

            TimeSpan night = nextFajr - maghrib;
            if (night <= TimeSpan.Zero) night = TimeSpan.FromHours(12);

            DateTime imsak = fajr.AddMinutes(-10);
            DateTime duha = sunrise.AddMinutes(15);
            DateTime midnight = maghrib.AddMinutes(night.TotalMinutes / 2.0);
            DateTime lastThird = maghrib.AddMinutes(night.TotalMinutes * 2.0 / 3.0);

            CultureInfo inv = CultureInfo.InvariantCulture;
            return new ExtraTimes(
                imsak.ToString("HH:mm", inv),
                duha.ToString("HH:mm", inv),
                midnight.ToString("HH:mm", inv),
                lastThird.ToString("HH:mm", inv));
        }
        catch
        {
            return null;
        }
    }

    public static (double progress, bool isDay) SolarProgress(DateTime now, Dictionary<string, string>? today)
    {
        if (today == null || !today.ContainsKey("Sunrise") || !today.ContainsKey("Maghrib"))
            return (0.5, true);
        try
        {
            DateTime sunrise = Times.At(now, today["Sunrise"]);
            DateTime maghrib = Times.At(now, today["Maghrib"]);
            if (now >= sunrise && now <= maghrib)
            {
                double total = Math.Max(1.0, (maghrib - sunrise).TotalSeconds);
                return (Math.Clamp((now - sunrise).TotalSeconds / total, 0.0, 1.0), true);
            }
            if (now > maghrib)
            {
                DateTime nextSunrise = sunrise.AddDays(1);
                double total = Math.Max(1.0, (nextSunrise - maghrib).TotalSeconds);
                return (Math.Clamp((now - maghrib).TotalSeconds / total, 0.0, 1.0), false);
            }
            DateTime prevMaghrib = maghrib.AddDays(-1);
            double totalNight = Math.Max(1.0, (sunrise - prevMaghrib).TotalSeconds);
            return (Math.Clamp((now - prevMaghrib).TotalSeconds / totalNight, 0.0, 1.0), false);
        }
        catch
        {
            return (0.5, true);
        }
    }

    private static readonly UmAlQuraCalendar SharedUmAlQura = new UmAlQuraCalendar();
    private static readonly object OccasionCacheLock = new();
    private static (DateTime day, int offset, OccasionInfo? info)? _occasionCache;

    public static (int y, int m, int d) AdjustedHijri(DateTime dt, int offsetDays)
    {
        DateTime shifted = dt.Date.AddDays(Math.Clamp(offsetDays, -2, 2));
        if (shifted < SharedUmAlQura.MinSupportedDateTime) shifted = SharedUmAlQura.MinSupportedDateTime;
        if (shifted > SharedUmAlQura.MaxSupportedDateTime) shifted = SharedUmAlQura.MaxSupportedDateTime;
        return (SharedUmAlQura.GetYear(shifted), SharedUmAlQura.GetMonth(shifted), SharedUmAlQura.GetDayOfMonth(shifted));
    }

    public static FastingInfo? GetFastingInfo(DateTime now, Dictionary<string, string>? today, Dictionary<string, string>? tomorrow, int hijriOffset)
    {
        if (today == null || !today.ContainsKey("Fajr") || !today.ContainsKey("Maghrib"))
            return null;
        try
        {
            var (_, hm, hd) = AdjustedHijri(now, hijriOffset);
            string label = "";
            if (hm == 9) label = "صيام رمضان";
            else if (hm == 12 && hd == 9) label = "صيام يوم عرفة";
            else if (hm == 1 && hd == 10) label = "صيام يوم عاشوراء";
            else if (hm == 1 && hd == 9) label = "صيام يوم تاسوعاء";
            else if (hm != 9 && (hm != 12 || hd != 13) && hd >= 13 && hd <= 15) label = "صيام أيام البيض";
            else if (now.DayOfWeek == DayOfWeek.Monday || now.DayOfWeek == DayOfWeek.Thursday) label = "صيام الاثنين والخميس";

            bool isFastingDay = !string.IsNullOrEmpty(label);
            DateTime fajr = Times.At(now, today["Fajr"]);
            DateTime imsak = fajr.AddMinutes(-10);
            DateTime maghrib = Times.At(now, today["Maghrib"]);
            DateTime nextFajr = tomorrow != null && tomorrow.TryGetValue("Fajr", out var tf)
                ? Times.At(now, tf, 1)
                : fajr.AddDays(1);
            DateTime nextImsak = nextFajr.AddMinutes(-10);

            bool isFastingNow = now >= fajr && now < maghrib;
            DateTime target = isFastingNow ? maghrib : (now < fajr ? imsak : nextImsak);
            if (target < now) target = now < fajr ? fajr : nextFajr;
            TimeSpan remaining = target > now ? target - now : TimeSpan.Zero;

            double progress = 0.0;
            if (isFastingNow)
            {
                double total = Math.Max(1.0, (maghrib - fajr).TotalSeconds);
                progress = Math.Clamp((now - fajr).TotalSeconds / total, 0.0, 1.0);
            }

            CultureInfo inv = CultureInfo.InvariantCulture;
            return new FastingInfo(
                isFastingDay,
                isFastingDay ? label : "صيام التطوع",
                isFastingNow,
                target,
                remaining,
                progress,
                imsak.ToString("HH:mm", inv),
                maghrib.ToString("HH:mm", inv));
        }
        catch
        {
            return null;
        }
    }

    public static OccasionInfo? NextOccasion(DateTime now, int hijriOffset)
    {
        int clamped = Math.Clamp(hijriOffset, -2, 2);
        lock (OccasionCacheLock)
        {
            if (_occasionCache.HasValue && _occasionCache.Value.day == now.Date && _occasionCache.Value.offset == clamped)
                return _occasionCache.Value.info;
        }
        try
        {
            var (y, _, _) = AdjustedHijri(now, clamped);
            (int m, int d, string key)[] major =
            {
                (1, 1, "رأس السنة الهجرية"),
                (1, 10, "يوم عاشوراء"),
                (3, 12, "المولد النبوي الشريف"),
                (7, 27, "ذكرى الإسراء والمعراج"),
                (8, 15, "ليلة النصف من شعبان"),
                (9, 1, "أول أيام شهر رمضان المبارك"),
                (10, 1, "عيد الفطر المبارك"),
                (12, 9, "يوم عرفة"),
                (12, 10, "عيد الأضحى المبارك")
            };

            DateTime baseDay = now.Date.AddDays(clamped);
            int maxYear = SharedUmAlQura.GetYear(SharedUmAlQura.MaxSupportedDateTime) - 1;
            OccasionInfo? best = null;
            for (int yr = y; yr <= y + 1; yr++)
            {
                foreach (var (m, d, key) in major)
                {
                    if (yr > maxYear) continue;
                    DateTime g = SharedUmAlQura.ToDateTime(yr, m, d, 0, 0, 0, 0);
                    int diff = (g.Date - baseDay).Days;
                    if (diff >= 0 && (best == null || diff < best.DaysUntil))
                    {
                        best = new OccasionInfo(key, diff, d, m);
                    }
                }
            }
            lock (OccasionCacheLock)
            {
                _occasionCache = (now.Date, clamped, best);
            }
            return best;
        }
        catch
        {
            return null;
        }
    }
}
