using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace FluentPrayerTimes;

public record WidgetPlacement(int Snap = 2, double RelX = -1.0, double RelY = -1.0, ulong DisplayId = 0);

public class Settings
{
	public Loc Location { get; set; } = new Loc();

	public List<Loc> SavedLocations { get; set; } = new List<Loc>();

	public bool RunAtStartup { get; set; }

	public string Backdrop { get; set; } = "micaalt";

	public string Theme { get; set; } = "system";

	public bool WidgetVisible { get; set; }

	public bool WidgetPinned { get; set; } = true;

	public int WidgetSnap { get; set; } = 2;

	public string WidgetStyle { get; set; } = "classic";

	public List<string> ActiveWidgets { get; set; } = new List<string>();

	public string WidgetZOrder { get; set; } = "topmost";

	public double WidgetOpacity { get; set; } = 0.95;

	public double WidgetScale { get; set; } = 1.0;

	public bool WidgetClickThrough { get; set; }

	public bool WidgetLocked { get; set; }

	public bool WidgetFreePosition { get; set; }

	public bool WidgetShowSeconds { get; set; }

	public bool WidgetShowMeta { get; set; }

	public bool WidgetShowProgress { get; set; } = true;

	public string WidgetBackdrop { get; set; } = "acrylic";

	public bool WidgetAccentBorder { get; set; }

	public bool WidgetHideFullscreen { get; set; } = true;

	public Dictionary<string, WidgetPlacement> WidgetPositions { get; set; } = new Dictionary<string, WidgetPlacement>();

	public bool NotifyAdhan { get; set; } = true;

	public bool RespectFocusAssist { get; set; }

	public bool GlobalHotkeyEnabled { get; set; }

	public string Accent { get; set; } = "";

	public bool UseSystemAccent { get; set; }

	public bool AutoUpdate { get; set; } = true;

	public string Lang { get; set; } = "";

	public string UpdateSeen { get; set; } = "";

	public bool AzkarOn { get; set; }

	public int AzkarMinutes { get; set; } = 30;

	public int CalculationMethod { get; set; } = -1;

	public int AsrSchool { get; set; } = -1;

	public int HighLatitude { get; set; } = -1;

	public double FajrAngle { get; set; } = 18.0;

	public double IshaAngle { get; set; } = 17.0;

	public int CustomRule { get; set; }

	public double FajrMinutes { get; set; } = 90.0;

	public double IshaMinutes { get; set; } = 90.0;

	public string TimeZoneOverride { get; set; } = "";

	public string Dst { get; set; } = "auto";

	public int[] IqamaMin { get; set; } = new int[6] { 20, 0, 20, 20, 15, 20 };

	public int[] PrayerOffsets { get; set; } = new int[6] { 0, 0, 0, 0, 0, 0 };

	public int HijriOffset { get; set; }

	public bool Use24HourFormat { get; set; }

	public bool ShowExtraTimes { get; set; } = true;

	public int PreAdhanMinutes { get; set; }

	public bool FridayKahfReminder { get; set; } = true;

	public bool AdhanNotify { get; set; } = true;

	public bool IqamaNotify { get; set; } = true;

	public bool AdhanOn => NotifyAdhan && AdhanNotify;

	public bool IqamaOn => NotifyAdhan && IqamaNotify;

	public bool LocationPending { get; set; }

	public string AdhanSound { get; set; } = "default";

	public string FajrAdhanSound { get; set; } = "";

	public string IqamaSound { get; set; } = "default";

	public string CustomAdhanPath { get; set; } = "";

	public string CustomIqamaPath { get; set; } = "";

	public double SoundVolume { get; set; } = 1.0;

	public bool SoundFadeIn { get; set; } = true;

	public string LastAdhanKey { get; set; } = "";

	public string LastIqamaKey { get; set; } = "";

	public string LastPreAdhanKey { get; set; } = "";

	public string LastKahfDate { get; set; } = "";

	public int TasbihCount { get; set; }

	public int TasbihTarget { get; set; } = 33;

	private static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FluentPrayerTimes");

	private static string F => Path.Combine(Dir, "settings.json");

	public string? TzParam
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(TimeZoneOverride))
			{
				return TimeZoneOverride;
			}
			if (!DstApplies())
			{
				return null;
			}
			return Dst switch
			{
				"off" => "Etc/GMT-2",
				"on" => "Etc/GMT-3",
				_ => null
			};
		}
	}

	public int IqamaFor(int i)
	{
		int[] iqamaMin = IqamaMin;
		int num = ((iqamaMin != null && i >= 0 && i < iqamaMin.Length) ? iqamaMin[i] : 0);
		if (num <= 0)
		{
			num = ((i == 4) ? 15 : 20);
		}
		return Math.Clamp(num, 2, 180);
	}

	public int OffsetFor(int i)
	{
		int[] offsets = PrayerOffsets;
		if (offsets == null || i < 0 || i >= offsets.Length) return 0;
		return Math.Clamp(offsets[i], -60, 60);
	}

	public bool HasAnyOffset()
	{
		if (PrayerOffsets == null) return false;
		for (int i = 0; i < PrayerOffsets.Length && i < 6; i++)
		{
			if (PrayerOffsets[i] != 0) return true;
		}
		return false;
	}

	public string EffectiveZOrder()
	{
		if (WidgetZOrder is "topmost" or "normal" or "desktop") return WidgetZOrder;
		return WidgetPinned ? "topmost" : "normal";
	}

	public static Settings Load()
	{
		Settings loaded = Storage.Read<Settings>(F) ?? new Settings { LocationPending = true };
		loaded.SavedLocations ??= new List<Loc>();
		loaded.ActiveWidgets ??= new List<string>();
		loaded.WidgetPositions ??= new Dictionary<string, WidgetPlacement>();
		if (loaded.PrayerOffsets == null || loaded.PrayerOffsets.Length < 6)
			loaded.PrayerOffsets = new int[6];
		loaded.WidgetOpacity = Math.Clamp(loaded.WidgetOpacity <= 0 ? 0.95 : loaded.WidgetOpacity, 0.35, 1.0);
		loaded.WidgetScale = Math.Clamp(loaded.WidgetScale <= 0 ? 1.0 : loaded.WidgetScale, 0.8, 1.35);
		if (loaded.WidgetBackdrop is not ("acrylic" or "micaalt" or "solid"))
			loaded.WidgetBackdrop = "acrylic";
		loaded.SoundVolume = Math.Clamp(loaded.SoundVolume < 0 ? 1.0 : loaded.SoundVolume, 0.0, 1.0);
		loaded.HijriOffset = Math.Clamp(loaded.HijriOffset, -2, 2);
		loaded.PreAdhanMinutes = Math.Clamp(loaded.PreAdhanMinutes, 0, 60);
		if (loaded.WidgetVisible && loaded.ActiveWidgets.Count == 0)
		{
			loaded.ActiveWidgets.Add(string.IsNullOrEmpty(loaded.WidgetStyle) ? "classic" : loaded.WidgetStyle);
		}
		return loaded;
	}

	public void Save()
	{
		try { Storage.Write(F, JsonSerializer.Serialize(this)); }
		catch (Exception e) { Log.Error("settings-save", e); }
	}

	public bool DstApplies()
	{
		return Location.Cc == "EG";
	}
}
