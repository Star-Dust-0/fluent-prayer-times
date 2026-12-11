namespace FluentPrayerTimes;

internal sealed record UpdateAsset(string Url, string Name, long Size, string? Sha256, string ReleaseNotes = "");
