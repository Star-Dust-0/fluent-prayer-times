using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading.Tasks;
using Microsoft.Windows.AppNotifications;
using WinRT.Interop;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace FluentPrayerTimes;

internal static class WindowsNative
{
	private static readonly UISettings UiSettings = new UISettings();
	private static bool _colorHooked;
	private static bool _notificationsRegistered;
	private static bool _notificationsFailed;
	private static Action<string>? _notificationAction;

	public static event Action? SystemColorsChanged;

	[DllImport("shell32.dll")]
	private static extern int SHQueryUserNotificationState(out int state);

	public static bool AnimationsEnabled
	{
		get
		{
			try { return UiSettings.AnimationsEnabled; }
			catch { return true; }
		}
	}

	public static Color SystemAccentColor
	{
		get
		{
			try { return UiSettings.GetColorValue(UIColorType.Accent); }
			catch { return Color.FromArgb(255, 0, 196, 204); }
		}
	}

	public static bool SystemUsesLightAppTheme
	{
		get
		{
			try
			{
				Color bg = UiSettings.GetColorValue(UIColorType.Background);
				return (bg.R + bg.G + bg.B) > 384;
			}
			catch
			{
				return false;
			}
		}
	}

	public static void EnsureColorWatcher()
	{
		if (_colorHooked) return;
		_colorHooked = true;
		try
		{
			UiSettings.ColorValuesChanged += (_, _) =>
			{
				try { SystemColorsChanged?.Invoke(); }
				catch { }
			};
		}
		catch (Exception ex)
		{
			Log.Error("uisettings-watch", ex);
		}
	}

	public static bool IsFullscreenOrPresentation()
	{
		try
		{
			return SHQueryUserNotificationState(out int state) == 0 && (state == 2 || state == 3 || state == 4);
		}
		catch
		{
			return false;
		}
	}

	public static bool IsQuietHoursOrBusy()
	{
		try
		{
			// 2=QUNS_BUSY, 3=QUNS_RUNNING_D3D_FULL_SCREEN, 4=QUNS_PRESENTATION_MODE, 6=QUNS_QUIET_TIME
			return SHQueryUserNotificationState(out int state) == 0 && (state == 2 || state == 3 || state == 4 || state == 6);
		}
		catch
		{
			return false;
		}
	}

	public static bool TryShowToast(string kind, string title, string body, bool silent, bool includeStopButton, Action<string> onAction)
	{
		if (App.TestMode || _notificationsFailed) return false;
		try
		{
			if (!AppNotificationManager.IsSupported())
			{
				_notificationsFailed = true;
				return false;
			}
			_notificationAction = onAction;
			if (!_notificationsRegistered)
			{
				AppNotificationManager.Default.NotificationInvoked += OnNotificationInvoked;
				AppNotificationManager.Default.Register();
				_notificationsRegistered = true;
			}

			string safeTitle = SecurityElement.Escape(title) ?? "";
			string safeBody = SecurityElement.Escape(body) ?? "";
			string safeKind = SecurityElement.Escape(kind) ?? "info";
			string audioXml = silent ? "<audio silent=\"true\" />" : "";
			string actionsXml = "";
			if (includeStopButton)
			{
				string stopLabel = SecurityElement.Escape(L.T("إيقاف الصوت")) ?? "Stop";
				string openLabel = SecurityElement.Escape(L.T("فتح البرنامج")) ?? "Open";
				actionsXml = $"<actions><action content=\"{stopLabel}\" arguments=\"action=stop\" activationType=\"foreground\" /><action content=\"{openLabel}\" arguments=\"action=open\" activationType=\"foreground\" /></actions>";
			}

			string xml = $"<toast launch=\"action=open&amp;kind={safeKind}\"><visual><binding template=\"ToastGeneric\"><text>{safeTitle}</text><text>{safeBody}</text></binding></visual>{audioXml}{actionsXml}</toast>";
			AppNotification notification = new AppNotification(xml)
			{
				Tag = kind.Length > 16 ? kind[..16] : kind,
				Group = "FluentPrayerTimes"
			};
			AppNotificationManager.Default.Show(notification);
			return true;
		}
		catch (Exception ex)
		{
			_notificationsFailed = true;
			Log.Error("app-notification", ex);
			return false;
		}
	}

	private static void OnNotificationInvoked(AppNotificationManager sender, AppNotificationActivatedEventArgs args)
	{
		try
		{
			string arg = args.Argument ?? "";
			string action = arg.Contains("action=stop", StringComparison.OrdinalIgnoreCase) ? "stop" : "open";
			_notificationAction?.Invoke(action);
		}
		catch (Exception ex)
		{
			Log.Error("app-notification-invoked", ex);
		}
	}

	public static void UnregisterNotifications()
	{
		if (!_notificationsRegistered) return;
		try
		{
			AppNotificationManager.Default.NotificationInvoked -= OnNotificationInvoked;
			AppNotificationManager.Default.Unregister();
		}
		catch (Exception ex)
		{
			Log.Error("app-notification-unregister", ex);
		}
		finally
		{
			_notificationsRegistered = false;
		}
	}

	public static async Task<string?> PickAudioFileAsync(nint hwnd)
	{
		try
		{
			FileOpenPicker picker = new FileOpenPicker
			{
				ViewMode = PickerViewMode.List,
				SuggestedStartLocation = PickerLocationId.MusicLibrary
			};
			picker.FileTypeFilter.Add(".mp3");
			picker.FileTypeFilter.Add(".wav");
			picker.FileTypeFilter.Add(".m4a");
			picker.FileTypeFilter.Add(".wma");
			picker.FileTypeFilter.Add(".aac");
			InitializeWithWindow.Initialize(picker, hwnd);
			var file = await picker.PickSingleFileAsync();
			return file?.Path;
		}
		catch (Exception ex)
		{
			Log.Error("pick-audio", ex);
			return null;
		}
	}

	public static async Task<string?> PickCsvSavePathAsync(nint hwnd, string suggestedFileName)
	{
		try
		{
			FileSavePicker picker = new FileSavePicker
			{
				SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
				SuggestedFileName = suggestedFileName
			};
			picker.FileTypeChoices.Add("CSV", new List<string> { ".csv" });
			InitializeWithWindow.Initialize(picker, hwnd);
			var file = await picker.PickSaveFileAsync();
			return file?.Path;
		}
		catch (Exception ex)
		{
			Log.Error("pick-csv-save", ex);
			return null;
		}
	}
}
