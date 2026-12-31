using System;
using System.Collections.Generic;
using Windows.UI;

namespace FluentPrayerTimes;

internal sealed record WidgetSnapshot(
    string Name,
    string Time,
    string Count,
    string Header,
    Color? Color,
    bool IsMessage,
    string Unit,
    double PrayerProgress,
    DateTime CityNow,
    string HijriDate,
    string GregDate,
    string CityDisplay,
    Dictionary<string, string>? TodayTimes,
    int ActiveIndex,
    bool Use24Hour,
    bool AudioPlaying,
    IslamicCalc.FastingInfo? Fasting,
    IslamicCalc.OccasionInfo? NextOccasion,
    double SolarProgress,
    bool IsDay,
    string CountWithSeconds = "",
    IslamicCalc.ExtraTimes? Extras = null,
    double QiblaAngle = 0.0,
    string QiblaDirection = "",
    double DistanceKm = 0.0,
    Times.Phase Phase = Times.Phase.Next);
