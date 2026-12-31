using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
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
		("pill", "الكبسولة المصغّرة", 310, 52, 7),
		("schedule", "جدول اليوم الكامل", 248, 274, 4),
		("solar", "قوس الشمس", 264, 156, 0),
		("clock", "الساعة والتاريخ الهجري", 244, 144, 1),
		("azkar", "ويدجت الأذكار والسبحة", 268, 128, 5),
		("fasting", "ويدجت الصيام ورمضان", 248, 146, 3),
		("edgebar", "الشريط العلوي النحيف", 580, 38, 1),
		("extras", "الأوقات الإضافية والقبلة", 264, 174, 6),
		("timeline", "الخط الزمني لليوم", 520, 96, 6)
	};

	private static readonly string[] SnapLabels =
	{
		"أعلى اليسار",
		"أعلى المنتصف",
		"أعلى اليمين",
		"منتصف اليسار",
		"منتصف اليمين",
		"أسفل اليسار",
		"أسفل المنتصف",
		"أسفل اليمين"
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
	private DispatcherQueueTimer? _tasbihSaveTimer;
	private bool _drag;
	private CurPt _start;
	private PointInt32 _winStart;
	private Brush? _countBrush;
	private Color? _lastColor;
	private SolidColorBrush? _lastBrush;
	private WidgetSnapshot? _lastSnap;
	private string _appliedBackdrop = "";

	// Cached brushes to eliminate per-second GC allocations
	private readonly SolidColorBrush _transparentBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
	private readonly SolidColorBrush _dayBrush = new SolidColorBrush(Color.FromArgb(255, 255, 196, 0));
	private readonly SolidColorBrush _nightBrush = new SolidColorBrush(Color.FromArgb(255, 130, 185, 255));
	private Color _cachedAccent;
	private SolidColorBrush? _hlBgBrush;
	private SolidColorBrush? _hlBorderBrush;
	private int _lastSchedActive = -99;
	private int _lastTimelineActive = -99;
	private bool? _lastIsDay;

	// Dynamic controls for custom widget styles
	private TextBlock? _pillText;
	private TextBlock? _pillCount;
	private ProgressBar? _pillBar;
	private readonly TextBlock[] _schedNames = new TextBlock[6];
	private readonly TextBlock[] _schedTimes = new TextBlock[6];
	private readonly Border[] _schedRows = new Border[6];
	private TextBlock? _schedCount;
	private ProgressBar? _schedBar;
	private TextBlock? _schedMeta;
	private Canvas? _solarCanvas;
	private Ellipse? _solarDot;
	private TextBlock? _solarTitle;
	private TextBlock? _solarSub;
	private TextBlock? _clockTime;
	private TextBlock? _clockHijri;
	private TextBlock? _clockOccasion;
	private StackPanel? _azkarRoot;
	private TextBlock? _azkarText;
	private TextBlock? _azkarCount;
	private ProgressBar? _azkarBar;
	private double _azkarDynamicDipH;
	private Dhikr _widgetDhikr = AzkarData.RandomShort();
	private int _azkarTickCounter;
	private TextBlock? _fastBadge;
	private TextBlock? _fastCount;
	private TextBlock? _fastSub;
	private ProgressBar? _fastBar;
	private TextBlock? _edgeText;

	// New widget 9: Extra Times & Qibla Compass
	private TextBlock? _exImsak;
	private TextBlock? _exDuha;
	private TextBlock? _exMid;
	private TextBlock? _exThird;
	private TextBlock? _exQiblaText;
	private RotateTransform? _qiblaNeedleRot;

	// New widget 10: Daily Timeline Strip
	private readonly Border[] _tlCards = new Border[6];
	private readonly TextBlock[] _tlNames = new TextBlock[6];
	private readonly TextBlock[] _tlTimes = new TextBlock[6];
	private TextBlock? _tlMeta;
	private ProgressBar? _tlBar;

	public string WidgetStyle => _style;
	public Action? HiddenByUser;
	public Action? OpenMainRequested;
	public Action? StopAudioRequested;
	public Action<string>? SwitchStyleRequested;
	public Action? SettingsChanged;
	public Action? TasbihChanged;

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
		Surface.Loaded += (_, _) => { if (_style == "azkar") UpdateAzkarDynamicHeight(); };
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
		base.Title = _style == "classic" ? "Fluent Prayer Times Widget" : "Fluent Prayer Times Widget - " + _style;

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
		ApplyTheme(_s.Theme);
		ApplyBackdrop();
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

		MenuFlyoutSubItem snapSub = new MenuFlyoutSubItem { Text = L.T("موضع الويدجت على الشاشة") };
		int curSnap = _s.WidgetPositions.TryGetValue(_style, out var curPlace) ? curPlace.Snap : (_style == "classic" ? _s.WidgetSnap : Array.Find(Styles, x => x.Id == _style).DefaultSnap);
		for (int i = 0; i < SnapLabels.Length; i++)
		{
			int snapIdx = i;
			ToggleMenuFlyoutItem sItem = new ToggleMenuFlyoutItem
			{
				Text = L.T(SnapLabels[i]),
				IsChecked = !_s.WidgetFreePosition && curSnap == snapIdx
			};
			sItem.Click += delegate
			{
				_s.WidgetFreePosition = false;
				if (_style == "classic") _s.WidgetSnap = snapIdx;
				ulong did = CurrentDisplayId();
				_s.WidgetPositions[_style] = new WidgetPlacement(snapIdx, -1.0, -1.0, did);
				_s.Save();
				ApplySnap(snapIdx, did);
				SettingsChanged?.Invoke();
			};
			snapSub.Items.Add(sItem);
		}
		flyout.Items.Add(snapSub);

		MenuFlyoutSubItem layerSub = new MenuFlyoutSubItem { Text = L.T("وضع ظهور الويدجت") };
		(string id, string label)[] layers =
		{
			("topmost", "فوق كل النوافذ"),
			("normal", "عادي"),
			("desktop", "مثبّت على سطح المكتب (خلف النوافذ)")
		};
		string curLayer = _s.EffectiveZOrder();
		foreach (var (lid, llabel) in layers)
		{
			string targetLayer = lid;
			ToggleMenuFlyoutItem lItem = new ToggleMenuFlyoutItem
			{
				Text = L.T(llabel),
				IsChecked = curLayer == targetLayer
			};
			lItem.Click += delegate
			{
				_s.WidgetZOrder = targetLayer;
				_s.WidgetPinned = targetLayer == "topmost";
				_s.Save();
				ApplyAppearanceSettings();
				SettingsChanged?.Invoke();
			};
			layerSub.Items.Add(lItem);
		}
		flyout.Items.Add(layerSub);

		ToggleMenuFlyoutItem secItem = new ToggleMenuFlyoutItem
		{
			Text = L.T("عرض الثواني في العدّاد"),
			IsChecked = _s.WidgetShowSeconds
		};
		secItem.Click += delegate
		{
			_s.WidgetShowSeconds = !_s.WidgetShowSeconds;
			secItem.IsChecked = _s.WidgetShowSeconds;
			_s.Save();
			if (_lastSnap != null) Update(_lastSnap);
			SettingsChanged?.Invoke();
		};
		flyout.Items.Add(secItem);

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
		Surface.Padding = compactChrome ? new Thickness(12.0, 5.0, 12.0, 5.0) : new Thickness(10.0);

		switch (_style)
		{
			case "pill":
			{
				StackPanel root = new StackPanel { Spacing = 3.0, VerticalAlignment = VerticalAlignment.Center };
				Grid g = new Grid { ColumnSpacing = 8.0, VerticalAlignment = VerticalAlignment.Center };
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				_pillText = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
				_pillCount = HijriUtil.Themed(new TextBlock { FontSize = 13.0, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, "AccentTextFillColorPrimaryBrush");
				Grid.SetColumn(_pillText, 0);
				Grid.SetColumn(_pillCount, 1);
				g.Children.Add(_pillText);
				g.Children.Add(_pillCount);
				_pillBar = new ProgressBar { Minimum = 0.0, Maximum = 100.0, Value = 0.0, Height = 3.0 };
				root.Children.Add(g);
				root.Children.Add(_pillBar);
				CustomContent.Children.Add(root);
				break;
			}
			case "schedule":
			{
				StackPanel root = new StackPanel { Spacing = 3.0 };
				_schedCount = HijriUtil.Themed(new TextBlock { FontSize = 14.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 2) }, "AccentTextFillColorPrimaryBrush");
				_schedBar = new ProgressBar { Minimum = 0.0, Maximum = 100.0, Value = 0.0, Height = 3.0, Margin = new Thickness(4, 0, 4, 3) };
				root.Children.Add(_schedCount);
				root.Children.Add(_schedBar);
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
						BorderBrush = _transparentBrush
					};
					root.Children.Add(_schedRows[i]);
				}
				_schedMeta = HijriUtil.Sec(new TextBlock { FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0), Visibility = Visibility.Collapsed });
				root.Children.Add(_schedMeta);
				CustomContent.Children.Add(root);
				break;
			}
			case "solar":
			{
				StackPanel root = new StackPanel { Spacing = 4.0 };
				_solarCanvas = new Canvas { Width = 224.0, Height = 60.0, HorizontalAlignment = HorizontalAlignment.Center };
				Line horizon = new Line { X1 = 8, Y1 = 50, X2 = 216, Y2 = 50, Stroke = new SolidColorBrush(Color.FromArgb(70, 150, 150, 150)), StrokeThickness = 1.0 };
				Polyline arc = new Polyline { Stroke = new SolidColorBrush(Color.FromArgb(145, 240, 180, 40)), StrokeThickness = 2.0 };
				for (int step = 0; step <= 24; step++)
				{
					double t = step / 24.0;
					double x = 12.0 + t * 200.0;
					double y = 50.0 - Math.Sin(t * Math.PI) * 40.0;
					arc.Points.Add(new Point(x, y));
				}
				_solarDot = new Ellipse { Width = 12.0, Height = 12.0, Fill = _dayBrush };
				_solarCanvas.Children.Add(horizon);
				_solarCanvas.Children.Add(arc);
				_solarCanvas.Children.Add(_solarDot);
				_solarTitle = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
				_solarSub = HijriUtil.Sec(new TextBlock { FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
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
				_azkarRoot = root;
				_azkarText = new TextBlock { FontSize = 14.0, LineHeight = 20.0, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxLines = 6, TextTrimming = TextTrimming.CharacterEllipsis };
				_azkarBar = new ProgressBar { Minimum = 0.0, Maximum = Math.Max(1, _s.TasbihTarget), Value = _s.TasbihCount, Height = 3.0 };
				Grid controls = new Grid { ColumnSpacing = 6.0 };
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				controls.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				_azkarCount = new TextBlock { FontSize = 13.0, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Left };
				Button btnTasbih = new Button { Content = "+1", Padding = new Thickness(10, 2, 10, 2), FontSize = 12.0 };
				btnTasbih.Click += delegate
				{
					_s.TasbihCount++;
					if (_s.TasbihTarget > 0 && _s.TasbihCount > _s.TasbihTarget) _s.TasbihCount = 1;
					ScheduleTasbihSave();
					RefreshAzkarWidget();
					TasbihChanged?.Invoke();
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
			case "extras":
			{
				StackPanel root = new StackPanel { Spacing = 6.0 };
				Grid g = new Grid { RowSpacing = 4.0, ColumnSpacing = 8.0 };
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
				g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

				Border MakeCell(string labelAr, out TextBlock valTb)
				{
					StackPanel sp = new StackPanel { Spacing = 1.0 };
					sp.Children.Add(HijriUtil.Sec(new TextBlock { Text = L.T(labelAr), FontSize = 10.5 }));
					valTb = new TextBlock { Text = "--:--", FontSize = 13.5, FontWeight = FontWeights.SemiBold, FlowDirection = FlowDirection.LeftToRight };
					sp.Children.Add(valTb);
					return new Border
					{
						Child = sp,
						Padding = new Thickness(7, 4, 7, 4),
						CornerRadius = new CornerRadius(5),
						Background = new SolidColorBrush(Color.FromArgb(24, 128, 128, 128))
					};
				}

				Border c1 = MakeCell("الإمساك", out _exImsak);
				Border c2 = MakeCell("الضحى", out _exDuha);
				Border c3 = MakeCell("منتصف الليل", out _exMid);
				Border c4 = MakeCell("الثلث الأخير", out _exThird);
				Grid.SetRow(c1, 0); Grid.SetColumn(c1, 0);
				Grid.SetRow(c2, 0); Grid.SetColumn(c2, 1);
				Grid.SetRow(c3, 1); Grid.SetColumn(c3, 0);
				Grid.SetRow(c4, 1); Grid.SetColumn(c4, 1);
				g.Children.Add(c1); g.Children.Add(c2); g.Children.Add(c3); g.Children.Add(c4);

				Grid qRow = new Grid { ColumnSpacing = 8.0, Margin = new Thickness(0, 2, 0, 0) };
				qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				qRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });

				Canvas compass = new Canvas { Width = 32.0, Height = 32.0 };
				Ellipse ring = new Ellipse
				{
					Width = 30.0,
					Height = 30.0,
					Stroke = new SolidColorBrush(Color.FromArgb(110, 160, 160, 160)),
					StrokeThickness = 1.5
				};
				Canvas.SetLeft(ring, 1.0);
				Canvas.SetTop(ring, 1.0);
				Polygon needle = new Polygon
				{
					Points = new PointCollection { new Point(16, 4), new Point(20, 18), new Point(16, 15), new Point(12, 18) },
					Fill = new SolidColorBrush(Color.FromArgb(255, 0, 196, 204))
				};
				_qiblaNeedleRot = new RotateTransform { CenterX = 16.0, CenterY = 16.0, Angle = 0.0 };
				needle.RenderTransform = _qiblaNeedleRot;
				compass.Children.Add(ring);
				compass.Children.Add(needle);

				_exQiblaText = new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
				Grid.SetColumn(compass, 0);
				Grid.SetColumn(_exQiblaText, 1);
				qRow.Children.Add(compass);
				qRow.Children.Add(_exQiblaText);

				root.Children.Add(g);
				root.Children.Add(qRow);
				CustomContent.Children.Add(root);
				break;
			}
			case "timeline":
			{
				StackPanel root = new StackPanel { Spacing = 4.0 };
				Grid strip = new Grid { ColumnSpacing = 4.0 };
				for (int i = 0; i < 6; i++)
				{
					strip.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
					StackPanel cell = new StackPanel { Spacing = 1.0, HorizontalAlignment = HorizontalAlignment.Center };
					_tlNames[i] = new TextBlock { Text = Times.Names[i], FontSize = 11.0, HorizontalAlignment = HorizontalAlignment.Center };
					_tlTimes[i] = new TextBlock { Text = "--:--", FontSize = 11.5, FontWeight = FontWeights.SemiBold, FlowDirection = FlowDirection.LeftToRight, HorizontalAlignment = HorizontalAlignment.Center };
					cell.Children.Add(_tlNames[i]);
					cell.Children.Add(_tlTimes[i]);
					_tlCards[i] = new Border
					{
						Child = cell,
						Padding = new Thickness(4, 4, 4, 4),
						CornerRadius = new CornerRadius(5),
						BorderThickness = new Thickness(1),
						BorderBrush = _transparentBrush
					};
					Grid.SetColumn(_tlCards[i], i);
					strip.Children.Add(_tlCards[i]);
				}
				_tlBar = new ProgressBar { Minimum = 0.0, Maximum = 100.0, Value = 0.0, Height = 3.0 };
				_tlMeta = HijriUtil.Sec(new TextBlock { FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
				root.Children.Add(strip);
				root.Children.Add(_tlBar);
				root.Children.Add(_tlMeta);
				CustomContent.Children.Add(root);
				break;
			}
		}
	}

	private void ScheduleTasbihSave()
	{
		if (_tasbihSaveTimer == null)
		{
			_tasbihSaveTimer = base.DispatcherQueue.CreateTimer();
			_tasbihSaveTimer.Interval = TimeSpan.FromMilliseconds(500);
			_tasbihSaveTimer.IsRepeating = false;
			_tasbihSaveTimer.Tick += delegate { _s.Save(); };
		}
		_tasbihSaveTimer.Start();
	}

	public void RefreshTasbihExternal()
	{
		RefreshAzkarWidget();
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
		UpdateAzkarDynamicHeight();
	}

	private double ComputeAzkarDipHeight()
	{
		double scale = Math.Clamp(_s.WidgetScale, 0.8, 1.35);
		double winDipW = 268.0 * scale;
		double contentDipW = Math.Max(140.0, winDipW - 20.0);
		double bodyH = 0.0;
		if (_azkarRoot != null)
		{
			try
			{
				_azkarRoot.Measure(new Size(contentDipW, double.PositiveInfinity));
				bodyH = _azkarRoot.DesiredSize.Height;
			}
			catch { }
		}
		if (bodyH < 24.0)
		{
			int baseChars = 0;
			foreach (char ch in _widgetDhikr.Text)
			{
				if (ch < '\u064B' || ch > '\u065F') baseChars++;
			}
			int charsPerLine = Math.Max(16, (int)(contentDipW / 7.2));
			int lines = Math.Clamp((int)Math.Ceiling((double)Math.Max(1, baseChars) / charsPerLine), 1, 6);
			bodyH = lines * 20.0 + (_s.TasbihTarget > 0 ? 9.0 : 0.0) + 34.0;
		}
		return Math.Clamp(Math.Ceiling(20.0 + 22.0 + bodyH + 4.0), 96.0, 260.0);
	}

	private void UpdateAzkarDynamicHeight()
	{
		if (_style != "azkar" || _hwnd == 0) return;
		double newDipH = ComputeAzkarDipHeight();
		if (Math.Abs(_azkarDynamicDipH - newDipH) <= 1.0) return;
		_azkarDynamicDipH = newDipH;
		double dpi = Math.Max(1.0, (double)GetDpiForWindow(_hwnd) / 96.0);
		double scale = Math.Clamp(_s.WidgetScale, 0.8, 1.35);
		int width = (int)Math.Round(268.0 * scale * dpi);
		int height = (int)Math.Round(newDipH * dpi);
		try
		{
			base.AppWindow.Resize(new SizeInt32(width, height));
			if (_s.WidgetPositions.TryGetValue(_style, out var place))
			{
				if (_s.WidgetFreePosition && place.RelX >= 0.0 && place.RelY >= 0.0)
				{
					RectInt32 workArea = ResolveWorkArea(place.DisplayId);
					PointInt32 pos = base.AppWindow.Position;
					int x = Math.Clamp(pos.X, workArea.X, Math.Max(workArea.X, workArea.X + workArea.Width - width));
					int y = Math.Clamp(pos.Y, workArea.Y, Math.Max(workArea.Y, workArea.Y + workArea.Height - height));
					base.AppWindow.Move(new PointInt32(x, y));
				}
				else
				{
					ApplySnap(Math.Clamp(place.Snap, 0, 7), place.DisplayId);
				}
			}
			else
			{
				var spec = Array.Find(Styles, x => x.Id == _style);
				ApplySnap(spec.DefaultSnap, 0);
			}
		}
		catch { }
	}

	public void RefreshTheme()
	{
		ElementTheme requestedTheme = Surface.RequestedTheme;
		Surface.RequestedTheme = (requestedTheme == ElementTheme.Dark) ? ElementTheme.Light : ElementTheme.Dark;
		Surface.RequestedTheme = requestedTheme;
		_cachedAccent = default;
		_lastSchedActive = -99;
		_lastTimelineActive = -99;
		ApplyBorderAndSolidSurface();
		if (_lastSnap != null) Update(_lastSnap);
	}

	public void ApplyTheme(string theme)
	{
		Surface.RequestedTheme = theme switch
		{
			"light" => ElementTheme.Light,
			"dark" => ElementTheme.Dark,
			_ => ElementTheme.Default
		};
		bool isDark = theme == "dark" || (theme != "light" && !WindowsNative.SystemUsesLightAppTheme);
		WindowChrome.SetDarkMode(_hwnd, isDark);
		ApplyBorderAndSolidSurface();
	}

	private void ApplyBackdrop()
	{
		string mode = _s.WidgetBackdrop ?? "acrylic";
		if (_appliedBackdrop == mode)
		{
			ApplyBorderAndSolidSurface();
			return;
		}
		_appliedBackdrop = mode;
		try
		{
			base.SystemBackdrop = mode switch
			{
				"micaalt" => new MicaBackdrop { Kind = MicaKind.BaseAlt },
				"solid" => null,
				_ => new ActiveAcrylic()
			};
		}
		catch
		{
			try { base.SystemBackdrop = new DesktopAcrylicBackdrop(); } catch { }
		}
		ApplyBorderAndSolidSurface();
	}

	private void ApplyBorderAndSolidSurface()
	{
		if (_s.WidgetBackdrop == "solid")
		{
			bool isLight = Surface.RequestedTheme == ElementTheme.Light ||
				(Surface.RequestedTheme == ElementTheme.Default && WindowsNative.SystemUsesLightAppTheme);
			Surface.Background = new SolidColorBrush(isLight
				? Color.FromArgb(245, 248, 249, 250)
				: Color.FromArgb(245, 28, 30, 34));
		}
		else
		{
			Surface.Background = _transparentBrush;
		}

		if (_s.WidgetAccentBorder)
		{
			Color c = AccentColor();
			Surface.BorderThickness = new Thickness(1.5);
			Surface.CornerRadius = new CornerRadius(8);
			Surface.BorderBrush = new SolidColorBrush(Color.FromArgb(190, c.R, c.G, c.B));
		}
		else
		{
			Surface.BorderThickness = new Thickness(0);
			Surface.BorderBrush = _transparentBrush;
		}
	}

	public void ApplyAppearanceSettings()
	{
		ApplyTheme(_s.Theme);
		ApplyBackdrop();
		ApplyWindowFlags();
		ApplySizeAndPosition();
		ApplyOpacityAndChrome();
		BtnPin.IsChecked = _s.EffectiveZOrder() == "topmost";
		Surface.ContextFlyout = BuildContextMenu();
		if (_lastSnap != null) Update(_lastSnap);
	}

	public void RepositionForDisplayChange()
	{
		ApplySizeAndPosition();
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

	private ulong CurrentDisplayId()
	{
		try
		{
			PointInt32 pos = base.AppWindow.Position;
			SizeInt32 sz = base.AppWindow.Size;
			return DisplayArea.GetFromRect(new RectInt32(pos.X, pos.Y, sz.Width, sz.Height), DisplayAreaFallback.Nearest).DisplayId.Value;
		}
		catch
		{
			return 0;
		}
	}

	private RectInt32 ResolveWorkArea(ulong displayId)
	{
		if (displayId != 0)
		{
			try
			{
				var area = DisplayArea.GetFromDisplayId(new DisplayId(displayId));
				if (area != null) return area.WorkArea;
			}
			catch { }
		}
		try
		{
			PointInt32 position = base.AppWindow.Position;
			SizeInt32 size = base.AppWindow.Size;
			return DisplayArea.GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), DisplayAreaFallback.Primary).WorkArea;
		}
		catch
		{
			return DisplayArea.Primary.WorkArea;
		}
	}

	private void ApplySizeAndPosition()
	{
		double dpi = Math.Max(1.0, (double)GetDpiForWindow(_hwnd) / 96.0);
		double scale = Math.Clamp(_s.WidgetScale, 0.8, 1.35);
		var spec = Array.Find(Styles, x => x.Id == _style);
		int baseW = spec.Width > 0 ? spec.Width : 192;
		int baseH = spec.Height > 0 ? spec.Height : 126;
		if (_style == "classic" && _s.WidgetShowMeta) baseH += 16;
		if (_style == "schedule" && _s.WidgetShowMeta) baseH += 16;
		int width = (int)(baseW * scale * dpi);
		int height;
		if (_style == "azkar")
		{
			double dipH = ComputeAzkarDipHeight();
			_azkarDynamicDipH = dipH;
			height = (int)Math.Round(dipH * dpi);
		}
		else
		{
			height = (int)(baseH * scale * dpi);
		}
		base.AppWindow.Resize(new SizeInt32(width, height));

		if (_s.WidgetPositions.TryGetValue(_style, out var place))
		{
			if (_s.WidgetFreePosition && place.RelX >= 0.0 && place.RelY >= 0.0)
			{
				ApplyRelativePosition(place.RelX, place.RelY, place.DisplayId);
			}
			else
			{
				ApplySnap(Math.Clamp(place.Snap, 0, 7), place.DisplayId);
			}
		}
		else
		{
			int defSnap = _style == "classic" ? Math.Clamp(_s.WidgetSnap, 0, 7) : spec.DefaultSnap;
			ApplySnap(defSnap, 0);
		}
	}

	private void ApplyRelativePosition(double rx, double ry, ulong displayId = 0)
	{
		try
		{
			SizeInt32 size = base.AppWindow.Size;
			RectInt32 workArea = ResolveWorkArea(displayId);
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
			bool fullscreen = _s.WidgetHideFullscreen && WindowsNative.IsFullscreenOrPresentation();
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

	private void ApplySnap(int idx, ulong displayId = 0)
	{
		try
		{
			SizeInt32 size = base.AppWindow.Size;
			RectInt32 workArea = ResolveWorkArea(displayId);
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
		DisplayArea area = DisplayArea.GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), DisplayAreaFallback.Nearest);
		RectInt32 workArea = area.WorkArea;
		ulong did = area.DisplayId.Value;

		if (_s.WidgetFreePosition)
		{
			double rx = workArea.Width > size.Width ? Math.Clamp((double)(position.X - workArea.X) / (workArea.Width - size.Width), 0.0, 1.0) : 0.0;
			double ry = workArea.Height > size.Height ? Math.Clamp((double)(position.Y - workArea.Y) / (workArea.Height - size.Height), 0.0, 1.0) : 0.0;
			_s.WidgetPositions[_style] = new WidgetPlacement(_s.WidgetSnap, rx, ry, did);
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
		_s.WidgetPositions[_style] = new WidgetPlacement(best, -1.0, -1.0, did);
		_s.Save();
		ApplySnap(best, did);
	}

	public void ApplyLang()
	{
		TxtHeader.FlowDirection = L.Flow;
		PanelInfo.FlowDirection = L.Flow;
		CustomContent.FlowDirection = L.Flow;
		TxtHeader.HorizontalAlignment = L.Rtl ? HorizontalAlignment.Right : HorizontalAlignment.Left;
		TxtHeader.TextAlignment = L.Rtl ? TextAlignment.Right : TextAlignment.Left;
		PrayerRow.HorizontalAlignment = HorizontalAlignment.Stretch;
		ToolTipService.SetToolTip(BtnPin, L.T("تثبيت فوق كل النوافذ"));
		ToolTipService.SetToolTip(BtnHide, L.T("إخفاء"));
		BtnStopWidgetAudio.Content = L.T("إيقاف الصوت");
		Surface.ContextFlyout = BuildContextMenu();
		for (int i = 0; i < 6; i++)
		{
			if (_schedNames[i] != null) _schedNames[i].Text = Times.Names[i];
			if (_tlNames[i] != null) _tlNames[i].Text = Times.Names[i];
		}
		if (_style == "extras")
		{
			BuildStyleContent();
		}
		L.Refresh();
		if (_lastSnap != null) Update(_lastSnap);
	}

	private Brush ResolveCountBrush(Color? color)
	{
		_countBrush ??= TxtCount.Foreground;
		if (!color.HasValue) return _countBrush;
		if (_lastColor != color.Value || _lastBrush == null)
		{
			_lastColor = color.Value;
			_lastBrush = new SolidColorBrush(color.Value);
		}
		return _lastBrush;
	}

	private void EnsureHighlightBrushes()
	{
		Color accent = AccentColor();
		if (_hlBgBrush == null || _hlBorderBrush == null || _cachedAccent != accent)
		{
			_cachedAccent = accent;
			_hlBgBrush = new SolidColorBrush(Color.FromArgb(45, accent.R, accent.G, accent.B));
			_hlBorderBrush = new SolidColorBrush(accent);
			_lastSchedActive = -99;
			_lastTimelineActive = -99;
		}
	}

	private string DisplayCount(WidgetSnapshot snap)
	{
		if (_s.WidgetShowSeconds && !snap.IsMessage && !string.IsNullOrEmpty(snap.CountWithSeconds))
			return snap.CountWithSeconds;
		return snap.Count;
	}

	private static string Ltr(string s) => string.IsNullOrEmpty(s) ? s : $"\u2066{s}\u2069";

	private string FormatRemaining(WidgetSnapshot snap)
	{
		if (snap.IsMessage) return snap.Count;
		string raw = DisplayCount(snap);
		if (string.IsNullOrEmpty(raw) || raw == "--:--") return raw;
		if (snap.Phase == Times.Phase.Iqama)
		{
			bool showingSeconds = _s.WidgetShowSeconds && !string.IsNullOrEmpty(snap.CountWithSeconds);
			return showingSeconds
				? $"{L.T("متبقي :")} {Ltr(raw)} {L.T("للإقامة")}"
				: $"{L.T("متبقي :")} {Ltr(raw)} {L.T("د")} {L.T("للإقامة")}";
		}
		return $"{L.T("متبقي :")} {Ltr(raw)}";
	}

	public void SetInfo(string name, string time, string count, string header, Color? color, bool message, string unit = "", bool audioPlaying = false)
	{
		if (TxtName.Text != name) TxtName.Text = name;
		if (TxtTime.Text != time) TxtTime.Text = time;
		if (TxtCount.Text != count) TxtCount.Text = count;
		if (TxtHeader.Text != header) TxtHeader.Text = header;
		TxtCount.Foreground = ResolveCountBrush(color);
		double fontSize = message ? (count.Length > 16 ? 14.5 : 16.0)
			: audioPlaying ? 22.0
			: (count.Length >= 8 ? 24.0 : 32.0);
		if (Math.Abs(TxtCount.FontSize - fontSize) > 0.1) TxtCount.FontSize = fontSize;
		FlowDirection countFlow = message ? L.Flow : FlowDirection.LeftToRight;
		if (TxtCount.FlowDirection != countFlow) TxtCount.FlowDirection = countFlow;
		if (TxtUnit.Text != unit) TxtUnit.Text = unit;
		Visibility unitVis = string.IsNullOrEmpty(unit) ? Visibility.Collapsed : Visibility.Visible;
		if (TxtUnit.Visibility != unitVis) TxtUnit.Visibility = unitVis;
	}

	internal void Update(WidgetSnapshot snap)
	{
		_lastSnap = snap;
		string remainingStr = FormatRemaining(snap);
		string header = _style switch
		{
			"schedule" => L.T("مواقيت اليوم"),
			"solar" => L.T("قوس الشمس"),
			"clock" => snap.CityDisplay,
			"azkar" => L.T("منبه الأذكار"),
			"fasting" => L.T("الصيام"),
			"extras" => L.T("الأوقات الإضافية والقبلة"),
			"timeline" => $"{snap.CityDisplay}  •  {snap.Name} ({remainingStr})",
			_ => snap.Header
		};
		if (TxtHeader.Text != header) TxtHeader.Text = header;

		string countStr = DisplayCount(snap);
		double pct = Math.Clamp(snap.PrayerProgress * 100.0, 0.0, 100.0);

		switch (_style)
		{
			case "classic":
				SetInfo(snap.Name, snap.Time, countStr, snap.Header, snap.Color, snap.IsMessage, snap.Unit, snap.AudioPlaying);
				ClassicProgress.Visibility = (_s.WidgetShowProgress && !snap.IsMessage) ? Visibility.Visible : Visibility.Collapsed;
				ClassicProgress.Value = pct;
				if (_s.WidgetShowMeta)
				{
					string meta = string.IsNullOrEmpty(snap.HijriDate) ? snap.CityDisplay : $"{snap.CityDisplay} • {snap.HijriDate}";
					if (TxtMeta.Text != meta) TxtMeta.Text = meta;
					TxtMeta.Visibility = Visibility.Visible;
				}
				else
				{
					TxtMeta.Visibility = Visibility.Collapsed;
				}
				BtnStopWidgetAudio.Visibility = snap.AudioPlaying ? Visibility.Visible : Visibility.Collapsed;
				break;

			case "pill":
				if (_pillText != null && _pillCount != null)
				{
					string pt = string.IsNullOrEmpty(snap.Time) ? snap.Name : $"{snap.Name} • {Ltr(snap.Time)}";
					if (_pillText.Text != pt) _pillText.Text = pt;
					if (_pillCount.Text != remainingStr) _pillCount.Text = remainingStr;
					_pillCount.Foreground = ResolveCountBrush(snap.Color);
				}
				if (_pillBar != null)
				{
					_pillBar.Visibility = (_s.WidgetShowProgress && !snap.IsMessage) ? Visibility.Visible : Visibility.Collapsed;
					_pillBar.Value = pct;
				}
				break;

			case "schedule":
				if (_schedCount != null)
				{
					string sc = $"{snap.Name} • {remainingStr}";
					if (_schedCount.Text != sc) _schedCount.Text = sc;
					_schedCount.Foreground = ResolveCountBrush(snap.Color);
				}
				if (_schedBar != null)
				{
					_schedBar.Visibility = (_s.WidgetShowProgress && !snap.IsMessage) ? Visibility.Visible : Visibility.Collapsed;
					_schedBar.Value = pct;
				}
				if (snap.TodayTimes != null)
				{
					EnsureHighlightBrushes();
					bool highlightChanged = _lastSchedActive != snap.ActiveIndex;
					for (int i = 0; i < 6; i++)
					{
						if (_schedTimes[i] == null || _schedRows[i] == null) continue;
						string formatted = Times.FormatTime(snap.TodayTimes[Times.Keys[i]], snap.Use24Hour);
						if (_schedTimes[i].Text != formatted) _schedTimes[i].Text = formatted;
						if (highlightChanged)
						{
							bool active = i == snap.ActiveIndex;
							_schedRows[i].Background = active ? _hlBgBrush : _transparentBrush;
							_schedRows[i].BorderBrush = active ? _hlBorderBrush : _transparentBrush;
							_schedNames[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
							_schedTimes[i].FontWeight = _schedNames[i].FontWeight;
						}
					}
					_lastSchedActive = snap.ActiveIndex;
				}
				if (_schedMeta != null)
				{
					if (_s.WidgetShowMeta)
					{
						string meta = string.IsNullOrEmpty(snap.HijriDate) ? snap.CityDisplay : $"{snap.CityDisplay} • {snap.HijriDate}";
						if (_schedMeta.Text != meta) _schedMeta.Text = meta;
						_schedMeta.Visibility = Visibility.Visible;
					}
					else
					{
						_schedMeta.Visibility = Visibility.Collapsed;
					}
				}
				break;

			case "solar":
				if (_solarDot != null && _solarTitle != null && _solarSub != null)
				{
					double t = Math.Clamp(snap.SolarProgress, 0.0, 1.0);
					double x = 12.0 + t * 200.0 - 6.0;
					double y = 50.0 - Math.Sin(t * Math.PI) * 40.0 - 6.0;
					Canvas.SetLeft(_solarDot, x);
					Canvas.SetTop(_solarDot, y);
					if (_lastIsDay != snap.IsDay)
					{
						_lastIsDay = snap.IsDay;
						_solarDot.Fill = snap.IsDay ? _dayBrush : _nightBrush;
					}
					string st = $"{snap.Name} • {remainingStr}";
					if (_solarTitle.Text != st) _solarTitle.Text = st;
					string sub = snap.TodayTimes != null
						? $"{L.T("الشروق")} {Ltr(Times.FormatTime(snap.TodayTimes["Sunrise"], snap.Use24Hour))}  •  {L.T("المغرب")} {Ltr(Times.FormatTime(snap.TodayTimes["Maghrib"], snap.Use24Hour))}"
						: Ltr(snap.Time);
					if (_solarSub.Text != sub) _solarSub.Text = sub;
				}
				break;

			case "clock":
				if (_clockTime != null && _clockHijri != null && _clockOccasion != null)
				{
					string ct = snap.CityNow.ToString(snap.Use24Hour ? "HH:mm:ss" : "h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture);
					if (_clockTime.Text != ct) _clockTime.Text = ct;
					string ch = string.IsNullOrEmpty(snap.HijriDate) ? snap.GregDate : snap.HijriDate;
					if (_clockHijri.Text != ch) _clockHijri.Text = ch;
					string co = snap.NextOccasion != null
						? (snap.NextOccasion.DaysUntil == 0
							? L.T(snap.NextOccasion.NameKey)
							: $"{L.T(snap.NextOccasion.NameKey)} ({snap.NextOccasion.DaysUntil} {L.T("يوم")})")
						: snap.GregDate;
					if (_clockOccasion.Text != co) _clockOccasion.Text = co;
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
						string fb = L.T(f.LabelKey) + " • " + (f.IsFastingNow ? L.T("باقي على الإفطار") : L.T("باقي على الإمساك"));
						if (_fastBadge.Text != fb) _fastBadge.Text = fb;
						string fc = Times.Fmt(f.Remaining);
						if (_fastCount.Text != fc) _fastCount.Text = fc;
						_fastBar.Value = Math.Clamp(f.Progress * 100.0, 0.0, 100.0);
						string fs = $"{L.T("الإمساك")} {Ltr(Times.FormatTime(f.Imsak, snap.Use24Hour))}  •  {L.T("المغرب")} {Ltr(Times.FormatTime(f.Iftar, snap.Use24Hour))}";
						if (_fastSub.Text != fs) _fastSub.Text = fs;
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
					string dhikrShort = _widgetDhikr.Text.Length > 38 ? _widgetDhikr.Text[..38] + "…" : _widgetDhikr.Text;
					string edge = $"{snap.HijriDate}  •  {snap.Name} {Ltr(snap.Time)} ({remainingStr})  •  {dhikrShort}";
					if (_edgeText.Text != edge) _edgeText.Text = edge;
				}
				break;

			case "extras":
				if (_exImsak != null && _exDuha != null && _exMid != null && _exThird != null && _exQiblaText != null)
				{
					if (snap.Extras != null)
					{
						string im = Times.FormatTime(snap.Extras.Imsak, snap.Use24Hour);
						string du = Times.FormatTime(snap.Extras.Duha, snap.Use24Hour);
						string mi = Times.FormatTime(snap.Extras.Midnight, snap.Use24Hour);
						string th = Times.FormatTime(snap.Extras.LastThird, snap.Use24Hour);
						if (_exImsak.Text != im) _exImsak.Text = im;
						if (_exDuha.Text != du) _exDuha.Text = du;
						if (_exMid.Text != mi) _exMid.Text = mi;
						if (_exThird.Text != th) _exThird.Text = th;
					}
					if (_qiblaNeedleRot != null) _qiblaNeedleRot.Angle = snap.QiblaAngle;
					string qt = $"{L.T("القبلة")}: {snap.QiblaAngle:F0}° ({snap.QiblaDirection})  •  {snap.DistanceKm:N0} {L.T("كم")}";
					if (_exQiblaText.Text != qt) _exQiblaText.Text = qt;
				}
				break;

			case "timeline":
				if (snap.TodayTimes != null)
				{
					EnsureHighlightBrushes();
					bool highlightChanged = _lastTimelineActive != snap.ActiveIndex;
					for (int i = 0; i < 6; i++)
					{
						if (_tlTimes[i] == null || _tlCards[i] == null) continue;
						string formatted = Times.FormatTime(snap.TodayTimes[Times.Keys[i]], snap.Use24Hour);
						if (_tlTimes[i].Text != formatted) _tlTimes[i].Text = formatted;
						if (highlightChanged)
						{
							bool active = i == snap.ActiveIndex;
							_tlCards[i].Background = active ? _hlBgBrush : _transparentBrush;
							_tlCards[i].BorderBrush = active ? _hlBorderBrush : _transparentBrush;
							_tlNames[i].FontWeight = active ? FontWeights.SemiBold : FontWeights.Normal;
						}
					}
					_lastTimelineActive = snap.ActiveIndex;
				}
				if (_tlBar != null)
				{
					_tlBar.Visibility = (_s.WidgetShowProgress && !snap.IsMessage) ? Visibility.Visible : Visibility.Collapsed;
					_tlBar.Value = pct;
				}
				if (_tlMeta != null)
				{
					string tm = string.IsNullOrEmpty(snap.HijriDate) ? snap.GregDate : $"{snap.HijriDate}  •  {snap.GregDate}";
					if (_tlMeta.Text != tm) _tlMeta.Text = tm;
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
		base.AppWindow.Show(false);
		WindowChrome.Apply(_hwnd);
		if (_style == "azkar") base.DispatcherQueue.TryEnqueue(UpdateAzkarDynamicHeight);
	}

	public void Shutdown()
	{
		_wantVisible = false;
		_shutdown = true;
		_keep?.Stop();
		_tasbihSaveTimer?.Stop();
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
