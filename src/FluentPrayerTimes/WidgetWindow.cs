using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using WinRT.Interop;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;

namespace FluentPrayerTimes;

public sealed partial class WidgetWindow : Window
{
	public static readonly (string Id, string NameAr, int Width, int Height, int DefaultSnap)[] Styles =
	{
		("classic", "البطاقة الكلاسيكية المطوّرة", 192, 126, 2),
		("pill", "الكبسولة المصغّرة", 252, 46, 7),
		("schedule", "جدول اليوم الكامل", 224, 256, 4),
		("solar", "قوس الشمس", 252, 152, 0),
		("clock", "الساعة والتاريخ الهجري", 236, 138, 1),
		("azkar", "ويدجت الأذكار والسبحة", 268, 166, 5),
		("fasting", "ويدجت الصيام ورمضان", 244, 144, 3),
		("edgebar", "الشريط العلوي النحيف", 470, 38, 1)
	};

	private struct CurPt
	{
		public int X;
		public int Y;
	}

	private static readonly (double fx, double fy)[] Anchors = new (double, double)[8]
	{
		(0.0, 0.0),
		(0.5, 0.0),
		(1.0, 0.0),
		(0.0, 0.5),
		(1.0, 0.5),
		(0.0, 1.0),
		(0.5, 1.0),
		(1.0, 1.0)
	};

	private readonly nint _hwnd;
	private readonly Settings _s;
	private readonly string _style;
	private bool _wantVisible;
	private bool _shutdown;
	private bool _suppressed;
	private DispatcherQueueTimer? _keep;
	private bool _drag;
	private CurPt _start;
	private PointInt32 _winStart;
	private Brush? _countBrush;
	private Color? _lastColor;
	private SolidColorBrush? _lastBrush;
	private WidgetSnapshot? _lastSnap;

	// Dynamic controls for custom widget styles
	private TextBlock? _pillText;
	private TextBlock? _pillCount;
	private readonly TextBlock[] _schedNames = new TextBlock[6];
	private readonly TextBlock[] _schedTimes = new TextBlock[6];
	private readonly Border[] _schedRows = new Border[6];
	private TextBlock? _schedCount;
	private Canvas? _solarCanvas;
	private Ellipse? _solarDot;
	private TextBlock? _solarTitle;
	private TextBlock? _solarSub;
	private TextBlock? _clockTime;
	private TextBlock? _clockHijri;
	private TextBlock? _clockOccasion;
	private TextBlock? _azkarText;
	private TextBlock? _azkarCount;
	private ProgressBar? _azkarBar;
	private Dhikr _widgetDhikr = AzkarData.RandomShort();
	private int _azkarTickCounter;
	private TextBlock? _fastBadge;
	private TextBlock? _fastCount;
	private TextBlock? _fastSub;
	private ProgressBar? _fastBar;
	private TextBlock? _edgeText;

	public string WidgetStyle => _style;
	public Action? HiddenByUser;
	public Action? OpenMainRequested;
	public Action? StopAudioRequested;
	public Action<string>? SwitchStyleRequested;
	public Action? SettingsChanged;

	[DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);
	[DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint h);
	[DllImport("user32.dll")] private static extern bool GetCursorPos(out CurPt p);
	[DllImport("user32.dll")] private static extern bool IsIconic(nint h);
	[DllImport("user32.dll")] private static extern bool IsWindowVisible(nint h);
	[DllImport("user32.dll")] private static extern bool ShowWindow(nint h, int cmd);
	[DllImport("user32.dll")] private static extern bool SetWindowPos(nint h, nint after, int x, int y, int cx, int cy, uint flags);
	[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint h, int i);
	[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint h, int i, nint v);

	private const int GWL_EXSTYLE = -20;
	private const long WS_EX_TRANSPARENT = 0x20L;
	private const long WS_EX_TOOLWINDOW = 0x80L;
	private const long WS_EX_NOACTIVATE = 0x8000000L;
	private const int SW_SHOWNOACTIVATE = 4;
	private static readonly nint HWND_TOPMOST = new IntPtr(-1);
	private static readonly nint HWND_NOTOPMOST = new IntPtr(-2);
	private static readonly nint HWND_BOTTOM = new IntPtr(1);
	private const uint SWP_NOSIZE = 1u;
	private const uint SWP_NOMOVE = 2u;
	private const uint SWP_NOACTIVATE = 16u;

	public WidgetWindow(Settings s, string style = "classic")
	{
		_s = s;
		_style = Array.Exists(Styles, x => x.Id == style) ? style : "classic";
		InitializeComponent();
		Closed += (_, _) => L.Unregister(Content);
		Surface.PointerPressed += Surface_PointerPressed;
		Surface.PointerMoved += Surface_PointerMoved;
		Surface.PointerReleased += Surface_PointerReleased;
		Surface.PointerCaptureLost += Surface_PointerCaptureLost;
		Surface.PointerCanceled += Surface_PointerCanceled;
		Surface.PointerEntered += Surface_PointerEntered;
		Surface.PointerExited += Surface_PointerExited;
		Surface.DoubleTapped += Surface_DoubleTapped;
		Surface.ContextFlyout = BuildContextMenu();
		BtnPin.Click += Pin_Click;
		BtnHide.Click += Close_Click;
		BtnStopWidgetAudio.Click += StopWidgetAudio_Click;

		L.Register(base.Content);
		BuildStyleContent();
		ApplyLang();
		ApplyTheme(_s.Theme);
		base.Title = _style == "classic" ? "Fluent Prayer Times Widget" : "Fluent Prayer Times Widget - " + _style;
		try { base.SystemBackdrop = new ActiveAcrylic(); }
		catch { base.SystemBackdrop = new DesktopAcrylicBackdrop(); }

		_hwnd = WindowNative.GetWindowHandle(this);
		if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
		{
			overlappedPresenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
			overlappedPresenter.IsResizable = false;
			overlappedPresenter.IsMaximizable = false;
			overlappedPresenter.IsMinimizable = false;
			overlappedPresenter.IsAlwaysOnTop = _s.EffectiveZOrder() == "topmost";
		}
		try { base.AppWindow.IsShownInSwitchers = false; } catch { }
		WindowChrome.Apply(_hwnd);
		BtnPin.IsChecked = _s.EffectiveZOrder() == "topmost";
		base.AppWindow.Closing += delegate(AppWindow a, AppWindowClosingEventArgs e)
		{
			e.Cancel = !_shutdown;
			if (!_shutdown) a.Hide();
		};
		ApplyWindowFlags();
		ApplySizeAndPosition();
		ApplyOpacityAndChrome();

		_keep = base.DispatcherQueue.CreateTimer();
		_keep.Interval = TimeSpan.FromSeconds(4);
		_keep.Tick += delegate { KeepAlive(); };
		_keep.Start();
	}

	private MenuFlyout BuildContextMenu()
	{
		MenuFlyout flyout = new MenuFlyout();
		MenuFlyoutItem openItem = new MenuFlyoutItem { Text = L.T("فتح البرنامج") };
		openItem.Click += delegate { OpenMainRequested?.Invoke(); };
		flyout.Items.Add(openItem);

		MenuFlyoutSubItem styleSub = new MenuFlyoutSubItem { Text = L.T("تبديل شكل الويدجت") };
		foreach (var st in Styles)
		{
			string targetId = st.Id;
			ToggleMenuFlyoutItem item = new ToggleMenuFlyoutItem
			{
				Text = L.T(st.NameAr),
				IsChecked = targetId == _style
			};
			item.Click += delegate { SwitchStyleRequested?.Invoke(targetId); };
			styleSub.Items.Add(item);
		}
		flyout.Items.Add(styleSub);

		ToggleMenuFlyoutItem lockItem = new ToggleMenuFlyoutItem
		{
			Text = L.T("قفل مكان الويدجت"),
			IsChecked = _s.WidgetLocked
		};
		lockItem.Click += delegate
		{
			_s.WidgetLocked = !_s.WidgetLocked;
			lockItem.IsChecked = _s.WidgetLocked;
			_s.Save();
			SettingsChanged?.Invoke();
		};
		flyout.Items.Add(lockItem);

		MenuFlyoutItem desktopModeItem = new MenuFlyoutItem { Text = L.T("تثبيت على سطح المكتب (خلف النوافذ)") };
		desktopModeItem.Click += delegate
		{
			_s.WidgetZOrder = _s.EffectiveZOrder() == "desktop" ? "topmost" : "desktop";
			_s.WidgetPinned = _s.WidgetZOrder == "topmost";
			_s.Save();
			ApplyAppearanceSettings();
			SettingsChanged?.Invoke();
		};
		flyout.Items.Add(desktopModeItem);

		flyout.Items.Add(new MenuFlyoutSeparator());

		MenuFlyoutItem hideItem = new MenuFlyoutItem { Text = L.T("إخفاء") };
		hideItem.Click += delegate
		{
			HideWidget();
			HiddenByUser?.Invoke();
		};
		flyout.Items.Add(hideItem);
		return flyout;
	}

	private void BuildStyleContent()
	{
		CustomContent.Children.Clear();
		if (_style == "classic")
		{
			ChromeRow.Visibility = Visibility.Visible;
			PanelInfo.Visibility = Visibility.Visible;
			CustomContent.Visibility = Visibility.Collapsed;
			Surface.Padding = new Thickness(10.0);
			return;
		}

		PanelInfo.Visibility = Visibility.Collapsed;
		CustomContent.Visibility = Visibility.Visible;

		bool compactChrome = _style is "pill" or "edgebar";
		ChromeRow.Visibility = compactChrome ? Visibility.Collapsed : Visibility.Visible;
		Surface.Padding = compactChrome ? new Thickness(12.0, 6.0, 12.0, 6.0) : new Thickness(10.0);

		switch (_style)
		{
			case "pill":
			{
				Grid g = new Grid { ColumnSpacing = 10.0, VerticalAlignment = VerticalAlignment.Center };
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				_pillText = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
				_pillCount = HijriUtil.Themed(new TextBlock { FontSize = 16.0, FontWeight = FontWeights.Bold, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center }, "AccentTextFillColorPrimaryBrush");
				Grid.SetColumn(_pillText, 0);
				Grid.SetColumn(_pillCount, 1);
				g.Children.Add(_pillText);
				g.Children.Add(_pillCount);
				CustomContent.Children.Add(g);
				break;
			}
			case "schedule":
			{
				StackPanel root = new StackPanel { Spacing = 3.0 };
				_schedCount = HijriUtil.Themed(new TextBlock { FontSize = 18.0, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, FlowDirection = FlowDirection.LeftToRight, Margin = new Thickness(0, 0, 0, 4) }, "AccentTextFillColorPrimaryBrush");
				root.Children.Add(_schedCount);
				for (int i = 0; i < 6; i++)
				{
					Grid row = new Grid();
					row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
					row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
					_schedNames[i] = new TextBlock { Text = Times.Names[i], FontSize = 13.0, VerticalAlignment = VerticalAlignment.Center };
					_schedTimes[i] = new TextBlock { Text = "--:--", FontSize = 13.0, FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };
					Grid.SetColumn(_schedNames[i], 0);
					Grid.SetColumn(_schedTimes[i], 1);
					row.Children.Add(_schedNames[i]);
					row.Children.Add(_schedTimes[i]);
					_schedRows[i] = new Border
					{
						Child = row,
						Padding = new Thickness(8.0, 3.0, 8.0, 3.0),
						CornerRadius = new CornerRadius(5.0),
						BorderThickness = new Thickness(1.0),
						BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
					};
					root.Children.Add(_schedRows[i]);
				}
				CustomContent.Children.Add(root);
				break;
			}
			case "solar":
			{
				StackPanel root = new StackPanel { Spacing = 4.0 };
				_solarCanvas = new Canvas { Width = 220.0, Height = 58.0, HorizontalAlignment = HorizontalAlignment.Center };
				Line horizon = new Line { X1 = 8, Y1 = 48, X2 = 212, Y2 = 48, Stroke = new SolidColorBrush(Color.FromArgb(70, 150, 150, 150)), StrokeThickness = 1.0 };
				Polyline arc = new Polyline { Stroke = new SolidColorBrush(Color.FromArgb(140, 240, 180, 40)), StrokeThickness = 2.0 };
				for (int step = 0; step <= 24; step++)
				{
					double t = step / 24.0;
					double x = 12.0 + t * 196.0;
					double y = 48.0 - Math.Sin(t * Math.PI) * 38.0;
					arc.Points.Add(new Point(x, y));
				}
				_solarDot = new Ellipse { Width = 12.0, Height = 12.0, Fill = new SolidColorBrush(Color.FromArgb(255, 255, 196, 0)) };
				_solarCanvas.Children.Add(horizon);
				_solarCanvas.Children.Add(arc);
				_solarCanvas.Children.Add(_solarDot);
				_solarTitle = new TextBlock { FontSize = 14.0, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
				_solarSub = HijriUtil.Sec(new TextBlock { FontSize = 12.0, HorizontalAlignment = HorizontalAlignment.Center, FlowDirection = FlowDirection.LeftToRight });
				root.Children.Add(_solarCanvas);
				root.Children.Add(_solarTitle);
				root.Children.Add(_solarSub);
				CustomContent.Children.Add(root);
				break;
			}
			case "clock":
			{
				StackPanel root = new StackPanel { Spacing = 3.0, VerticalAlignment = VerticalAlignment.Center };
				_clockTime = HijriUtil.Themed(new TextBlock { FontSize = 30.0, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, FlowDirection = FlowDirection.LeftToRight }, "AccentTextFillColorPrimaryBrush");
				_clockHijri = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
				_clockOccasion = HijriUtil.Sec(new TextBlock { FontSize = 11.0, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
				root.Children.Add(_clockTime);
				root.Children.Add(_clockHijri);
				root.Children.Add(_clockOccasion);
				CustomContent.Children.Add(root);
				break;
			}
			case "azkar":
			{
				StackPanel root = new StackPanel { Spacing = 6.0 };
				_azkarText = new TextBlock { FontSize = 14.0, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxLines = 3, TextTrimming = TextTrimming.CharacterEllipsis };
				_azkarBar = new ProgressBar { Minimum = 0.0, Maximum = Math.Max(1, _s.TasbihTarget), Value = _s.TasbihCount, Height = 3.0 };
				Grid controls = new Grid { ColumnSpacing = 6.0 };
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				_azkarCount = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
				Button btnTasbih = new Button { Content = "+1", Padding = new Thickness(10, 2, 10, 2), FontSize = 12.0 };
				btnTasbih.Click += delegate
				{
					_s.TasbihCount++;
					if (_s.TasbihTarget > 0 && _s.TasbihCount > _s.TasbihTarget) _s.TasbihCount = 1;
					_s.Save();
					RefreshAzkarWidget();
				};
				Button btnNext = new Button { Content = new FontIcon { Glyph = "\ue72c", FontSize = 11.0 }, Padding = new Thickness(7, 4, 7, 4) };
				btnNext.Click += delegate
				{
					_widgetDhikr = AzkarData.RandomShort();
					RefreshAzkarWidget();
				};
				Grid.SetColumn(_azkarCount, 0);
				Grid.SetColumn(btnTasbih, 1);
				Grid.SetColumn(btnNext, 2);
				controls.Children.Add(_azkarCount);
				controls.Children.Add(btnTasbih);
				controls.Children.Add(btnNext);
				root.Children.Add(_azkarText);
				root.Children.Add(_azkarBar);
				root.Children.Add(controls);
				CustomContent.Children.Add(root);
				RefreshAzkarWidget();
				break;
			}
			case "fasting":
			{
				StackPanel root = new StackPanel { Spacing = 4.0, VerticalAlignment = VerticalAlignment.Center };
				_fastBadge = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center };
				_fastCount = HijriUtil.Themed(new TextBlock { FontSize = 26.0, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, FlowDirection = FlowDirection.LeftToRight }, "AccentTextFillColorPrimaryBrush");
				_fastBar = new ProgressBar { Minimum = 0.0, Maximum = 100.0, Value = 0.0, Height = 4.0, Margin = new Thickness(6, 0, 6, 0) };
				_fastSub = HijriUtil.Sec(new TextBlock { FontSize = 11.0, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
				root.Children.Add(_fastBadge);
				root.Children.Add(_fastCount);
				root.Children.Add(_fastBar);
				root.Children.Add(_fastSub);
				CustomContent.Children.Add(root);
				break;
			}
			case "edgebar":
			{
				_edgeText = new TextBlock
				{
					FontSize = 12.5,
					FontWeight = FontWeights.SemiBold,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					TextTrimming = TextTrimming.CharacterEllipsis
				};
				CustomContent.Children.Add(_edgeText);
				break;
			}
		}
	}

	private void RefreshAzkarWidget()
	{
		if (_azkarText == null || _azkarCount == null || _azkarBar == null) return;
		_azkarText.Text = _widgetDhikr.Text;
		if (_s.TasbihTarget > 0)
		{
			_azkarCount.Text = $"{_s.TasbihCount} / {_s.TasbihTarget}";
			_azkarBar.Visibility = Visibility.Visible;
			_azkarBar.Maximum = _s.TasbihTarget;
			_azkarBar.Value = Math.Min(_s.TasbihCount, _s.TasbihTarget);
		}
		else
		{
			_azkarCount.Text = _s.TasbihCount.ToString();
			_azkarBar.Visibility = Visibility.Collapsed;
		}
	}

	public void RefreshTheme()
	{
		ElementTheme requestedTheme = Surface.RequestedTheme;
		Surface.RequestedTheme = (requestedTheme == ElementTheme.Dark) ? ElementTheme.Light : ElementTheme.Dark;
		Surface.RequestedTheme = requestedTheme;
	}

	public void ApplyTheme(string theme)
	{
		Surface.RequestedTheme = theme switch
		{
			"light" => ElementTheme.Light,
			"dark" => ElementTheme.Dark,
			_ => ElementTheme.Default
		};
	}

	public void ApplyAppearanceSettings()
	{
		ApplyTheme(_s.Theme);
		ApplyWindowFlags();
		ApplySizeAndPosition();
		ApplyOpacityAndChrome();
		BtnPin.IsChecked = _s.EffectiveZOrder() == "topmost";
	}

	private void ApplyOpacityAndChrome()
	{
		Surface.Opacity = Math.Clamp(_s.WidgetOpacity, 0.35, 1.0);
		ChromeButtons.Opacity = 0.25;
	}

	private void ApplyWindowFlags()
	{
		long exStyle = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
		exStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
		if (_s.WidgetClickThrough) exStyle |= WS_EX_TRANSPARENT;
		else exStyle &= ~WS_EX_TRANSPARENT;
		SetWindowLongPtr(_hwnd, GWL_EXSTYLE, (nint)exStyle);

		string z = _s.EffectiveZOrder();
		if (base.AppWindow.Presenter is OverlappedPresenter p)
		{
			p.IsAlwaysOnTop = z == "topmost";
		}
		nint insertAfter = z switch
		{
			"topmost" => HWND_TOPMOST,
			"desktop" => HWND_BOTTOM,
			_ => HWND_NOTOPMOST
		};
		SetWindowPos(_hwnd, insertAfter, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
	}

	private void ApplySizeAndPosition()
	{
		double dpi = Math.Max(1.0, (double)GetDpiForWindow(_hwnd) / 96.0);
		double scale = Math.Clamp(_s.WidgetScale, 0.8, 1.35);
		var spec = Array.Find(Styles, x => x.Id == _style);
		int baseW = spec.Width > 0 ? spec.Width : 192;
		int baseH = spec.Height > 0 ? spec.Height : 126;
		int width = (int)(baseW * scale * dpi);
		int height = (int)(baseH * scale * dpi);
		base.AppWindow.Resize(new SizeInt32(width, height));

		if (_s.WidgetPositions.TryGetValue(_style, out var place))
		{
			if (_s.WidgetFreePosition && place.RelX >= 0.0 && place.RelY >= 0.0)
			{
				ApplyRelativePosition(place.RelX, place.RelY);
			}
			else
			{
				ApplySnap(Math.Clamp(place.Snap, 0, 7));
			}
		}
		else
		{
			int defSnap = _style == "classic" ? Math.Clamp(_s.WidgetSnap, 0, 7) : spec.DefaultSnap;
			ApplySnap(defSnap);
		}
	}

	private void ApplyRelativePosition(double rx, double ry)
	{
		try
		{
			PointInt32 position = base.AppWindow.Position;
			SizeInt32 size = base.AppWindow.Size;
			RectInt32 workArea = DisplayArea.GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), DisplayAreaFallback.Nearest).WorkArea;
			int x = workArea.X + (int)(Math.Clamp(rx, 0.0, 1.0) * Math.Max(0, workArea.Width - size.Width));
			int y = workArea.Y + (int)(Math.Clamp(ry, 0.0, 1.0) * Math.Max(0, workArea.Height - size.Height));
			base.AppWindow.Move(new PointInt32(x, y));
		}
		catch { }
	}

	private void KeepAlive()
	{
		if (!_wantVisible) return;
		try
		{
			bool fullscreen = SHQueryUserNotificationState(out int state) == 0 && (state == 2 || state == 3 || state == 4);
			if (fullscreen)
			{
				if (!_suppressed) base.AppWindow.Hide();
				_suppressed = true;
				return;
			}
			if (_suppressed || IsIconic(_hwnd) || !IsWindowVisible(_hwnd))
			{
				_suppressed = false;
				ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
				WindowChrome.Apply(_hwnd);
			}
			string z = _s.EffectiveZOrder();
			if (z == "topmost")
			{
				SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
			}
			else if (z == "desktop")
			{
				SetWindowPos(_hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
			}
		}
		catch { }
	}

	private void ApplySnap(int idx)
	{
		try
		{
			PointInt32 position = base.AppWindow.Position;
			SizeInt32 size = base.AppWindow.Size;
			RectInt32 workArea = DisplayArea.GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), DisplayAreaFallback.Nearest).WorkArea;
			double num = Math.Max(1.0, (double)GetDpiForWindow(_hwnd) / 96.0);
			int margin = (int)(12.0 * num);
			var (fx, fy) = Anchors[idx];
			int x = workArea.X + margin + (int)(fx * (double)Math.Max(0, workArea.Width - size.Width - 2 * margin));
			int y = workArea.Y + margin + (int)(fy * (double)Math.Max(0, workArea.Height - size.Height - 2 * margin));
			base.AppWindow.Move(new PointInt32(x, y));
		}
		catch { }
	}

	private void SnapOrSavePosition()
	{
		PointInt32 position = base.AppWindow.Position;
		SizeInt32 size = base.AppWindow.Size;
		RectInt32 workArea = DisplayArea.GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), DisplayAreaFallback.Nearest).WorkArea;

		if (_s.WidgetFreePosition)
		{
			double rx = workArea.Width > size.Width ? Math.Clamp((double)(position.X - workArea.X) / (workArea.Width - size.Width), 0.0, 1.0) : 0.0;
			double ry = workArea.Height > size.Height ? Math.Clamp((double)(position.Y - workArea.Y) / (workArea.Height - size.Height), 0.0, 1.0) : 0.0;
			_s.WidgetPositions[_style] = new WidgetPlacement(_s.WidgetSnap, rx, ry, 0);
			_s.Save();
			return;
		}

		double nx = ((double)position.X + (double)size.Width / 2.0 - (double)workArea.X) / Math.Max(1.0, workArea.Width);
		double ny = ((double)position.Y + (double)size.Height / 2.0 - (double)workArea.Y) / Math.Max(1.0, workArea.Height);
		int best = 2;
		double bestDist = double.MaxValue;
		for (int i = 0; i < Anchors.Length; i++)
		{
			double dist = Math.Pow(nx - (0.08 + 0.84 * Anchors[i].fx), 2.0) + Math.Pow(ny - (0.12 + 0.76 * Anchors[i].fy), 2.0);
			if (dist < bestDist)
			{
				bestDist = dist;
				best = i;
			}
		}
		if (_style == "classic") _s.WidgetSnap = best;
		_s.WidgetPositions[_style] = new WidgetPlacement(best, -1.0, -1.0, 0);
		_s.Save();
		ApplySnap(best);
	}

	public void ApplyLang()
	{
		TxtHeader.FlowDirection = L.Flow;
		PanelInfo.FlowDirection = L.Flow;
		CustomContent.FlowDirection = L.Flow;
		TxtHeader.HorizontalAlignment = L.Rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left;
		TxtHeader.TextAlignment = L.Rtl ? TextAlignment.Right : TextAlignment.Left;
		PrayerRow.HorizontalAlignment = HorizontalAlignment.Center;
		ToolTipService.SetToolTip(BtnPin, L.T("تثبيت فوق كل النوافذ"));
		ToolTipService.SetToolTip(BtnHide, L.T("إخفاء"));
		BtnStopWidgetAudio.Content = L.T("إيقاف الصوت");
		Surface.ContextFlyout = BuildContextMenu();
		for (int i = 0; i < 6; i++)
		{
			if (_schedNames[i] != null) _schedNames[i].Text = Times.Names[i];
		}
		L.Refresh();
		if (_lastSnap != null) Update(_lastSnap);
	}

	private Brush ResolveCountBrush(Color? color)
	{
		if ((object)_countBrush == null) _countBrush = TxtCount.Foreground;
		if (!color.HasValue) return _countBrush;
		if (_lastColor != color.Value || _lastBrush == null)
		{
			_lastColor = color.Value;
			_lastBrush = new SolidColorBrush(color.Value);
		}
		return _lastBrush;
	}

	public void SetInfo(string name, string time, string count, string header, Color? color, bool message, string unit = "")
	{
		TxtName.Text = name;
		TxtTime.Text = time;
		TxtCount.Text = count;
		TxtHeader.Text = header;
		TxtCount.Foreground = ResolveCountBrush(color);
		TxtCount.FontSize = message ? 15 : 32;
		TxtUnit.Text = unit;
		TxtUnit.Visibility = string.IsNullOrEmpty(unit) ? Visibility.Collapsed : Visibility.Visible;
	}

	internal void Update(WidgetSnapshot snap)
	{
		_lastSnap = snap;
		TxtHeader.Text = _style switch
		{
			"schedule" => L.T("مواقيت اليوم"),
			"solar" => L.T("قوس الشمس"),
			"clock" => snap.CityDisplay,
			"azkar" => L.T("منبه الأذكار"),
			"fasting" => L.T("الصيام"),
			_ => snap.Header
		};

		switch (_style)
		{
			case "classic":
				SetInfo(snap.Name, snap.Time, snap.Count, snap.Header, snap.Color, snap.IsMessage, snap.Unit);
				ClassicProgress.Value = Math.Clamp(snap.PrayerProgress * 100.0, 0.0, 100.0);
				BtnStopWidgetAudio.Visibility = snap.AudioPlaying ? Visibility.Visible : Visibility.Collapsed;
				break;

			case "pill":
				if (_pillText != null && _pillCount != null)
				{
					_pillText.Text = string.IsNullOrEmpty(snap.Time) ? snap.Name : $"{snap.Name} • {snap.Time}";
					_pillCount.Text = snap.Count;
					_pillCount.Foreground = ResolveCountBrush(snap.Color);
				}
				break;

			case "schedule":
				if (_schedCount != null)
				{
					_schedCount.Text = $"{snap.Name}  {snap.Count}";
					_schedCount.Foreground = ResolveCountBrush(snap.Color);
				}
				if (snap.TodayTimes != null)
				{
					Color accent = AccentColor();
					SolidColorBrush hlBg = new SolidColorBrush(Color.FromArgb(45, accent.R, accent.G, accent.B));
					SolidColorBrush hlBorder = new SolidColorBrush(accent);
					SolidColorBrush transparent = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
					for (int i = 0; i < 6; i++)
					{
						if (_schedTimes[i] == null || _schedRows[i] == null) continue;
						_schedTimes[i].Text = Times.FormatTime(snap.TodayTimes[Times.Keys[i]], snap.Use24Hour);
						bool active = i == snap.ActiveIndex;
						_schedRows[i].Background = active ? hlBg : transparent;
						_schedRows[i].BorderBrush = active ? hlBorder : transparent;
						_schedNames[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
						_schedTimes[i].FontWeight = _schedNames[i].FontWeight;
					}
				}
				break;

			case "solar":
				if (_solarDot != null && _solarTitle != null && _solarSub != null)
				{
					double t = Math.Clamp(snap.SolarProgress, 0.0, 1.0);
					double x = 12.0 + t * 196.0 - 6.0;
					double y = 48.0 - Math.Sin(t * Math.PI) * 38.0 - 6.0;
					Canvas.SetLeft(_solarDot, x);
					Canvas.SetTop(_solarDot, y);
					_solarDot.Fill = new SolidColorBrush(snap.IsDay ? Color.FromArgb(255, 255, 196, 0) : Color.FromArgb(255, 130, 185, 255));
					_solarTitle.Text = $"{snap.Name} • {snap.Count}";
					_solarSub.Text = snap.TodayTimes != null
						? $"{L.T("الشروق")} {Times.FormatTime(snap.TodayTimes["Sunrise"], snap.Use24Hour)}  •  {L.T("المغرب")} {Times.FormatTime(snap.TodayTimes["Maghrib"], snap.Use24Hour)}"
						: snap.Time;
				}
				break;

			case "clock":
				if (_clockTime != null && _clockHijri != null && _clockOccasion != null)
				{
					_clockTime.Text = snap.CityNow.ToString(snap.Use24Hour ? "HH:mm:ss" : "h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture);
					_clockHijri.Text = string.IsNullOrEmpty(snap.HijriDate) ? snap.GregDate : snap.HijriDate;
					if (snap.NextOccasion != null)
					{
						_clockOccasion.Text = snap.NextOccasion.DaysUntil == 0
							? L.T(snap.NextOccasion.NameKey)
							: $"{L.T(snap.NextOccasion.NameKey)} ({snap.NextOccasion.DaysUntil} {L.T("يوم")})";
					}
					else
					{
						_clockOccasion.Text = snap.GregDate;
					}
				}
				break;

			case "azkar":
				if (++_azkarTickCounter >= 300)
				{
					_azkarTickCounter = 0;
					_widgetDhikr = AzkarData.RandomShort();
				}
				RefreshAzkarWidget();
				break;

			case "fasting":
				if (_fastBadge != null && _fastCount != null && _fastSub != null && _fastBar != null)
				{
					var f = snap.Fasting;
					if (f != null)
					{
						_fastBadge.Text = L.T(f.LabelKey) + " • " + (f.IsFastingNow ? L.T("باقي على الإفطار") : L.T("باقي على الإمساك"));
						_fastCount.Text = Times.Fmt(f.Remaining);
						_fastBar.Value = Math.Clamp(f.Progress * 100.0, 0.0, 100.0);
						_fastSub.Text = $"{L.T("الإمساك")} {Times.FormatTime(f.Imsak, snap.Use24Hour)}  •  {L.T("المغرب")} {Times.FormatTime(f.Iftar, snap.Use24Hour)}";
					}
					else
					{
						_fastBadge.Text = L.T("الصيام");
						_fastCount.Text = "--:--";
						_fastSub.Text = "";
					}
				}
				break;

			case "edgebar":
				if (_edgeText != null)
				{
					string dhikrShort = _widgetDhikr.Text.Length > 42 ? _widgetDhikr.Text[..42] + "…" : _widgetDhikr.Text;
					_edgeText.Text = $"{snap.HijriDate}  •  {snap.Name} ({snap.Count})  •  {dhikrShort}";
				}
				break;
		}
	}

	private static Color AccentColor()
	{
		try
		{
			if (Application.Current.Resources.TryGetValue("SystemAccentColor", out object val) && val is Color c) return c;
		}
		catch { }
		return Color.FromArgb(255, 0, 196, 204);
	}

	public void ShowWidget()
	{
		_wantVisible = true;
		ApplyAppearanceSettings();
		ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
		WindowChrome.Apply(_hwnd);
	}

	public void Shutdown()
	{
		_wantVisible = false;
		_shutdown = true;
		_keep?.Stop();
		Close();
	}

	public void HideWidget()
	{
		_wantVisible = false;
		base.AppWindow.Hide();
	}

	private void Surface_PointerEntered(object sender, PointerRoutedEventArgs e)
	{
		ChromeButtons.Opacity = 1.0;
	}

	private void Surface_PointerExited(object sender, PointerRoutedEventArgs e)
	{
		ChromeButtons.Opacity = 0.25;
	}

	private void Surface_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
	{
		OpenMainRequested?.Invoke();
	}

	private void Surface_PointerPressed(object sender, PointerRoutedEventArgs e)
	{
		if (_s.WidgetLocked) return;
		if (!e.GetCurrentPoint(Surface).Properties.IsLeftButtonPressed) return;
		if (GetCursorPos(out _start))
		{
			_winStart = base.AppWindow.Position;
			_drag = true;
			Surface.CapturePointer(e.Pointer);
		}
	}

	private void Surface_PointerMoved(object sender, PointerRoutedEventArgs e)
	{
		if (_drag && GetCursorPos(out var p))
		{
			base.AppWindow.Move(new PointInt32(_winStart.X + (p.X - _start.X), _winStart.Y + (p.Y - _start.Y)));
		}
	}

	private void Surface_PointerReleased(object sender, PointerRoutedEventArgs e)
	{
		if (_drag)
		{
			_drag = false;
			Surface.ReleasePointerCapture(e.Pointer);
			SnapOrSavePosition();
		}
	}

	private void Surface_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
	{
		if (_drag)
		{
			_drag = false;
			SnapOrSavePosition();
		}
	}

	private void Surface_PointerCanceled(object sender, PointerRoutedEventArgs e)
	{
		_drag = false;
	}

	private void Pin_Click(object sender, RoutedEventArgs e)
	{
		bool pinned = BtnPin.IsChecked == true;
		_s.WidgetPinned = pinned;
		_s.WidgetZOrder = pinned ? "topmost" : "normal";
		_s.Save();
		ApplyWindowFlags();
		SettingsChanged?.Invoke();
	}

	private void Close_Click(object sender, RoutedEventArgs e)
	{
		HideWidget();
		HiddenByUser?.Invoke();
	}

	private void StopWidgetAudio_Click(object sender, RoutedEventArgs e)
	{
		StopAudioRequested?.Invoke();
	}
}
