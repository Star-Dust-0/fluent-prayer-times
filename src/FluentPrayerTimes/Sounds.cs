using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.Audio;
using Windows.Media.Core;
using Windows.Media.Render;
using Windows.Storage;

namespace FluentPrayerTimes;

internal static class Sounds
{
    private sealed class AudioSession : IDisposable
    {
        public AudioGraph Graph { get; }
        public IAudioInputNode Input { get; }
        public AudioDeviceOutputNode Output { get; }
        public MediaSource? Source { get; }

        public AudioSession(AudioGraph graph, IAudioInputNode input, AudioDeviceOutputNode output, MediaSource? source)
        {
            Graph = graph;
            Input = input;
            Output = output;
            Source = source;
        }

        public void Dispose()
        {
            try { Graph.Stop(); } catch { }
            try { Input.Dispose(); } catch { }
            try { Output.Dispose(); } catch { }
            try { Graph.Dispose(); } catch { }
            try { Source?.Dispose(); } catch { }
        }
    }

    private static readonly object Gate = new();
    private static long _playId;
    private static bool _playing;
    private static AudioSession? _session;
    private static CancellationTokenSource? _cts;
    private static readonly string[] Extensions = { ".mp3", ".wav", ".m4a", ".wma", ".aac" };
    internal static bool Playing { get { lock (Gate) return _playing; } }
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
            long id;
            AudioSession? oldSession;
            CancellationTokenSource? oldCts;
            CancellationToken token;
            lock (Gate)
            {
                id = ++_playId;
                oldSession = _session;
                _session = null;
                oldCts = _cts;
                _cts = new CancellationTokenSource();
                token = _cts.Token;
                _playing = true;
            }
            DisposeCts(oldCts);
            DisposeSessionAsync(oldSession);
            NotifyPlaying(true);
            _ = Task.Run(() => StartPlaybackAsync(id, source.Value.path, targetVol, fadeIn, token), CancellationToken.None);
            return true;
        }
        catch (Exception e)
        {
            Log.Error("sound", e);
            Stop();
            return false;
        }
    }

    private static bool IsCurrent(long id)
    {
        lock (Gate) return _playId == id;
    }

    private static async Task StartPlaybackAsync(long id, string filePath, double targetVol, bool fadeIn, CancellationToken token)
    {
        AudioGraph? graph = null;
        AudioDeviceOutputNode? output = null;
        IAudioInputNode? input = null;
        MediaSource? mediaSource = null;
        try
        {
            if (token.IsCancellationRequested || !IsCurrent(id)) return;

            var graphResult = await AudioGraph.CreateAsync(new AudioGraphSettings(AudioRenderCategory.Alerts));
            if (graphResult.Status != AudioGraphCreationStatus.Success || graphResult.Graph == null)
            {
                if (graphResult.Status != AudioGraphCreationStatus.DeviceNotAvailable)
                {
                    Log.Error("sound-graph", new InvalidOperationException($"AudioGraph creation failed: {graphResult.Status} ({graphResult.ExtendedError?.Message})"));
                }
                ReleaseIfCurrent(id);
                return;
            }
            graph = graphResult.Graph;
            if (token.IsCancellationRequested || !IsCurrent(id)) return;

            var outResult = await graph.CreateDeviceOutputNodeAsync();
            if (outResult.Status != AudioDeviceNodeCreationStatus.Success || outResult.DeviceOutputNode == null)
            {
                if (outResult.Status != AudioDeviceNodeCreationStatus.DeviceNotAvailable)
                {
                    Log.Error("sound-output", new InvalidOperationException($"AudioDeviceOutputNode creation failed: {outResult.Status} ({outResult.ExtendedError?.Message})"));
                }
                ReleaseIfCurrent(id);
                return;
            }
            output = outResult.DeviceOutputNode;
            if (token.IsCancellationRequested || !IsCurrent(id)) return;

            string fullPath = Path.GetFullPath(filePath);
            mediaSource = MediaSource.CreateFromUri(new Uri(fullPath));
            var msResult = await graph.CreateMediaSourceAudioInputNodeAsync(mediaSource);
            if (msResult.Status == MediaSourceAudioInputNodeCreationStatus.Success && msResult.Node != null)
            {
                msResult.Node.MediaSourceCompleted += (_, _) => ReleaseIfCurrent(id);
                input = msResult.Node;
            }
            else
            {
                try { mediaSource.Dispose(); } catch { }
                mediaSource = null;
                if (token.IsCancellationRequested || !IsCurrent(id)) return;

                var storageFile = await StorageFile.GetFileFromPathAsync(fullPath);
                var fileResult = await graph.CreateFileInputNodeAsync(storageFile);
                if (fileResult.Status != AudioFileNodeCreationStatus.Success || fileResult.FileInputNode == null)
                {
                    Log.Error("sound-input", new InvalidOperationException($"Audio input node creation failed: {fileResult.Status} ({fileResult.ExtendedError?.Message})"));
                    ReleaseIfCurrent(id);
                    return;
                }
                fileResult.FileInputNode.FileCompleted += (_, _) => ReleaseIfCurrent(id);
                input = fileResult.FileInputNode;
            }

            if (token.IsCancellationRequested || !IsCurrent(id)) return;

            input.OutgoingGain = fadeIn && targetVol > 0.05 ? 0.05 : targetVol;
            input.AddOutgoingConnection(output);
            graph.UnrecoverableErrorOccurred += (_, _) => ReleaseIfCurrent(id);

            AudioSession session;
            lock (Gate)
            {
                if (_playId != id || token.IsCancellationRequested) return;
                session = new AudioSession(graph, input, output, mediaSource);
                graph = null;
                input = null;
                output = null;
                mediaSource = null;
                _session = session;
                session.Graph.Start();
            }

            if (fadeIn && targetVol > 0.05)
            {
                const int steps = 15;
                for (int i = 1; i <= steps; i++)
                {
                    if (token.IsCancellationRequested) return;
                    try { await Task.Delay(100, token); } catch (OperationCanceledException) { return; }
                    lock (Gate)
                    {
                        if (_playId != id || !ReferenceEquals(_session, session)) return;
                        try { session.Input.OutgoingGain = 0.05 + (targetVol - 0.05) * i / steps; }
                        catch { return; }
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Error("sound-start", e);
            ReleaseIfCurrent(id);
        }
        finally
        {
            try { input?.Dispose(); } catch { }
            try { output?.Dispose(); } catch { }
            try { graph?.Dispose(); } catch { }
            try { mediaSource?.Dispose(); } catch { }
        }
    }

    private static void ReleaseIfCurrent(long id)
    {
        AudioSession? oldSession;
        CancellationTokenSource? oldCts;
        lock (Gate)
        {
            if (_playId != id) return;
            _playing = false;
            oldSession = _session;
            _session = null;
            oldCts = _cts;
            _cts = null;
        }
        DisposeCts(oldCts);
        DisposeSessionAsync(oldSession);
        NotifyPlaying(false);
    }

    private static void DisposeCts(CancellationTokenSource? cts)
    {
        if (cts == null) return;
        try { cts.Cancel(); } catch { }
        try { cts.Dispose(); } catch { }
    }

    private static void DisposeSessionAsync(AudioSession? session)
    {
        if (session == null) return;
        _ = Task.Run(() => session.Dispose(), CancellationToken.None);
    }

    private static void NotifyPlaying(bool playing)
    {
        try { PlayingChanged?.Invoke(playing); }
        catch { }
    }

    public static void Stop()
    {
        bool wasPlaying;
        AudioSession? oldSession;
        CancellationTokenSource? oldCts;
        lock (Gate)
        {
            ++_playId;
            wasPlaying = _playing;
            _playing = false;
            oldSession = _session;
            _session = null;
            oldCts = _cts;
            _cts = null;
        }
        DisposeCts(oldCts);
        DisposeSessionAsync(oldSession);
        if (wasPlaying) NotifyPlaying(false);
    }
}
