using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentPrayerTimes;

internal sealed class WidgetManager
{
    private readonly Settings _s;
    private readonly Dictionary<string, WidgetWindow> _open = new();
    private WidgetSnapshot? _lastSnap;

    public Action? VisibilityChanged;
    public Action? OpenMainRequested;
    public Action? StopAudioRequested;
    public Action? SettingsChanged;
    public Action? TasbihChanged;

    public WidgetManager(Settings s)
    {
        _s = s;
    }

    public bool AnyVisible => _open.Count > 0;

    public bool IsStyleActive(string style) => _open.ContainsKey(style);

    public void RestoreFromSettings()
    {
        if (!_s.WidgetVisible) return;
        if (_s.ActiveWidgets.Count == 0)
        {
            _s.ActiveWidgets.Add(string.IsNullOrEmpty(_s.WidgetStyle) ? "classic" : _s.WidgetStyle);
        }
        foreach (string style in _s.ActiveWidgets.Distinct().ToList())
        {
            SetWidget(style, true, save: false);
        }
    }

    public void SetMasterVisible(bool on)
    {
        _s.WidgetVisible = on;
        if (on)
        {
            if (_s.ActiveWidgets.Count == 0)
            {
                _s.ActiveWidgets.Add(string.IsNullOrEmpty(_s.WidgetStyle) ? "classic" : _s.WidgetStyle);
            }
            foreach (string style in _s.ActiveWidgets.Distinct().ToList())
            {
                SetWidget(style, true, save: false);
            }
        }
        else
        {
            foreach (var win in _open.Values.ToList())
            {
                win.Shutdown();
            }
            _open.Clear();
        }
        _s.Save();
        VisibilityChanged?.Invoke();
    }

    public void SetWidget(string style, bool on, bool save = true)
    {
        if (on)
        {
            if (!_open.TryGetValue(style, out var win))
            {
                win = new WidgetWindow(_s, style);
                win.HiddenByUser = () =>
                {
                    if (_open.Remove(style, out var closing)) closing.Shutdown();
                    _s.ActiveWidgets.Remove(style);
                    if (_open.Count == 0) _s.WidgetVisible = false;
                    _s.Save();
                    VisibilityChanged?.Invoke();
                };
                win.OpenMainRequested = () => OpenMainRequested?.Invoke();
                win.StopAudioRequested = () => StopAudioRequested?.Invoke();
                win.TasbihChanged = () => TasbihChanged?.Invoke();
                win.SettingsChanged = () =>
                {
                    ApplyAppearance();
                    SettingsChanged?.Invoke();
                };
                win.SwitchStyleRequested = nextStyle =>
                {
                    if (nextStyle == style) return;
                    SetWidget(style, false, save: false);
                    _s.WidgetStyle = nextStyle;
                    SetWidget(nextStyle, true, save: true);
                    VisibilityChanged?.Invoke();
                };
                _open[style] = win;
            }
            if (!_s.ActiveWidgets.Contains(style)) _s.ActiveWidgets.Add(style);
            _s.WidgetVisible = true;
            if (_lastSnap != null) win.Update(_lastSnap);
            win.ShowWidget();
        }
        else
        {
            if (_open.TryGetValue(style, out var win))
            {
                win.Shutdown();
                _open.Remove(style);
            }
            _s.ActiveWidgets.Remove(style);
            if (_open.Count == 0) _s.WidgetVisible = false;
        }
        if (save)
        {
            _s.Save();
            VisibilityChanged?.Invoke();
        }
    }

    public void ApplyPreset(string preset)
    {
        string[] target = preset switch
        {
            "minimal" => new[] { "pill" },
            "full" => new[] { "classic", "schedule", "clock", "extras" },
            "ramadan" => new[] { "fasting", "timeline", "azkar" },
            _ => new[] { "classic" }
        };
        foreach (string existing in _open.Keys.ToList())
        {
            if (!target.Contains(existing))
                SetWidget(existing, false, save: false);
        }
        _s.ActiveWidgets.Clear();
        _s.WidgetStyle = target[0];
        foreach (string style in target)
        {
            SetWidget(style, true, save: false);
        }
        _s.Save();
        VisibilityChanged?.Invoke();
    }

    public void ResetPositions()
    {
        _s.WidgetPositions.Clear();
        _s.WidgetSnap = 2;
        _s.Save();
        foreach (var win in _open.Values)
        {
            win.RepositionForDisplayChange();
        }
    }

    public void Update(WidgetSnapshot snap)
    {
        _lastSnap = snap;
        if (_open.Count == 0) return;
        foreach (var win in _open.Values)
        {
            win.Update(snap);
        }
    }

    public void RefreshTasbih()
    {
        if (_open.TryGetValue("azkar", out var azkar))
        {
            azkar.RefreshTasbihExternal();
        }
    }

    public void RepositionAll()
    {
        foreach (var win in _open.Values)
        {
            win.RepositionForDisplayChange();
        }
    }

    public void ApplyTheme(string theme)
    {
        foreach (var win in _open.Values) win.ApplyTheme(theme);
    }

    public void RefreshTheme()
    {
        foreach (var win in _open.Values) win.RefreshTheme();
    }

    public void ApplyAppearance()
    {
        foreach (var win in _open.Values) win.ApplyAppearanceSettings();
    }

    public void ApplyLang()
    {
        foreach (var win in _open.Values) win.ApplyLang();
    }

    public void Shutdown()
    {
        foreach (var win in _open.Values.ToList())
        {
            win.Shutdown();
        }
        _open.Clear();
    }
}
