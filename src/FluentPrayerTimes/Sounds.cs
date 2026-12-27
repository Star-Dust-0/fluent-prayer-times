using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace FluentPrayerTimes;

internal static class Sounds
{
    private static readonly object Gate = new();
    private static MediaPlayer? _player;
    private static CancellationTokenSource? _fadeCts;
    private static readonly string[] Extensions = { ".mp3", ".wav", ".m4a", ".wma", ".aac" };
    internal static bool Playing { get { lock (Gate) return _player != null; } }
    internal static event Action<bool>? PlayingChanged;
    public static string Dir => Path.Combine(AppContext.BaseDirectory, "Audio");

    private static string? FindFile(string name)
    {
        foreach (string extension in Extensions)
        {
            string path = Path.Combine(Dir, name + extension);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public static (string path, bool trim)? Find(string kind, string mode, string? customPath = null)
    {
        if (mode == "custom" && !string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
        {
            return (customPath, false);
        }
        string? path = mode == "full" ? FindFile(kind + "-full")
            : mode == "short" ? FindFile(kind + "-short") ?? FindFile(kind + "-full")
            : null;
        return path == null ? null : (path, false);
    }

    public static bool Available(string kind, string mode, string? customPath = null) => Find(kind, mode, customPath).HasValue;

    public static bool Play(string kind, string mode, double volume = 1.0, bool fadeIn = false, string? customPath = null)
    {
        var source = Find(kind, mode, customPath);
        if (!source.HasValue) return false;
        double targetVol = Math.Clamp(volume, 0.0, 1.0);
        try
        {
            MediaPlayer player;
            CancellationToken fadeToken;
            lock (Gate)
            {
                Stop();
                player = new MediaPlayer
                {
                    Source = MediaSource.CreateFromUri(new Uri(source.Value.path)),
                    AudioCategory = MediaPlayerAudioCategory.Alerts,
                    AudioDeviceType = MediaPlayerAudioDeviceType.Multimedia,
                    Volume = fadeIn && targetVol > 0.05 ? 0.05 : targetVol
                };
                _player = player;
                _fadeCts = new CancellationTokenSource();
                fadeToken = _fadeCts.Token;
                player.CommandManager.IsEnabled = false;
                player.MediaEnded += (_, _) => Release(player);
                player.MediaFailed += (_, _) => Release(player);
                player.Play();
            }
            NotifyPlaying(true);
            if (fadeIn && targetVol > 0.05)
            {
                _ = Task.Run(async () =>
                {
                    const int steps = 15;
                    for (int i = 1; i <= steps; i++)
                    {
                        if (fadeToken.IsCancellationRequested) return;
                        try { await Task.Delay(100, fadeToken); } catch (OperationCanceledException) { return; }
                        lock (Gate)
                        {
                            if (!ReferenceEquals(_player, player)) return;
                            try { player.Volume = 0.05 + (targetVol - 0.05) * i / steps; } catch { return; }
                        }
                    }
                }, fadeToken);
            }
            return true;
        }
        catch (Exception e) { Log.Error("sound", e); Stop(); return false; }
    }

    private static void Release(MediaPlayer player)
    {
        bool changed = false;
        lock (Gate)
        {
            if (!ReferenceEquals(_player, player)) return;
            _player = null;
            changed = true;
            try { _fadeCts?.Cancel(); _fadeCts?.Dispose(); _fadeCts = null; } catch { }
            try { player.Source = null; player.Dispose(); }
            catch (Exception e) { Log.Error("sound-release", e); }
        }
        if (changed) NotifyPlaying(false);
    }

    private static void NotifyPlaying(bool playing)
    {
        try { PlayingChanged?.Invoke(playing); }
        catch { }
    }

    public static void Stop()
    {
        MediaPlayer? current;
        lock (Gate) { current = _player; }
        if (current != null) Release(current);
    }
}
