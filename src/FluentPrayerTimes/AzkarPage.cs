using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;

namespace FluentPrayerTimes;

internal sealed class AzkarPage : StackPanel
{
	private readonly Settings _s;

	private readonly Action _changed;

	private readonly Action? _tasbihChanged;

	private Microsoft.UI.Dispatching.DispatcherQueueTimer? _tasbihSaveTimer;

	private readonly TextBlock _text = new TextBlock
	{
		FontSize = 22.0,
		TextWrapping = TextWrapping.Wrap,
		TextAlignment = TextAlignment.Center,
		IsTextSelectionEnabled = true,
		LineHeight = 38.0
	};

	private readonly TextBlock _cat = HijriUtil.Sec(new TextBlock
	{
		FontSize = 12.0,
		HorizontalAlignment = HorizontalAlignment.Center
	});

	private readonly ComboBox _filter = new ComboBox
	{
		HorizontalAlignment = HorizontalAlignment.Stretch
	};

	private readonly ComboBox _cmb = new ComboBox
	{
		HorizontalAlignment = HorizontalAlignment.Stretch
	};

	private readonly NumberBox _custom = new NumberBox
	{
		Minimum = 1.0,
		Maximum = 1440.0,
		Value = 30.0,
		SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
		MinWidth = 120.0
	};

	private readonly ToggleSwitch _tgl = new ToggleSwitch
	{
		OnContent = L.T("مفع\u0651ل"),
		OffContent = L.T("متوقف")
	};

	private readonly TextBlock _status = HijriUtil.Sec(new TextBlock
	{
		FontSize = 12.0,
		TextWrapping = TextWrapping.Wrap
	});

	private readonly TextBlock _tasbihVal = new TextBlock
	{
		FontSize = 32.0,
		FontWeight = FontWeights.SemiBold,
		HorizontalAlignment = HorizontalAlignment.Center
	};

	private readonly ProgressBar _tasbihBar = new ProgressBar
	{
		Minimum = 0.0,
		Maximum = 33.0,
		Value = 0.0
	};

	private static readonly int[] Presets = new int[5] { 15, 30, 45, 60, 120 };

	private static readonly int[] Targets = new int[3] { 33, 100, 0 };

	private readonly List<string> _categories = new List<string>();

	private Dhikr _cur = AzkarData.Random();

	private bool _init = true;

	private static Border Card(UIElement child, Thickness? pad = null)
	{
		return HijriUtil.Card(child, pad);
	}

	public AzkarPage(Settings s, Action changed, Action? tasbihChanged = null)
	{
		_s = s;
		_changed = changed;
		_tasbihChanged = tasbihChanged;
		ControlIds.Set(_tgl, "AzkarToggle");
		ControlIds.Set(_cmb, "AzkarPreset");
		ControlIds.Set(_custom, "AzkarCustom");
		ControlIds.Set(_text, "AzkarText");
		base.Spacing = 10.0;
		base.Children.Add(new TextBlock
		{
			Text = L.T("منبه الأذكار"),
			FontSize = 24.0,
			FontWeight = FontWeights.SemiBold
		});

		_categories.Add("");
		_filter.Items.Add(L.T("كل الأذكار"));
		foreach (string cat in AzkarData.All.Select(d => d.Cat).Distinct())
		{
			_categories.Add(cat);
			_filter.Items.Add(cat);
		}
		_filter.SelectedIndex = 0;
		_filter.SelectionChanged += delegate
		{
			if (!_init) PickNext();
		};

		StackPanel dhikrCard = new StackPanel { Spacing = 8.0 };
		dhikrCard.Children.Add(_filter);
		dhikrCard.Children.Add(_text);
		dhikrCard.Children.Add(_cat);

		StackPanel dhikrBtns = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		Button btnAnother = new Button { Content = L.T("ذكر آخر") };
		ControlIds.Set(btnAnother, "AzkarAnother");
		btnAnother.Click += delegate { PickNext(); };

		Button btnCopy = new Button { Content = L.T("نسخ") };
		ControlIds.Set(btnCopy, "AzkarCopy");
		btnCopy.Click += delegate
		{
			try
			{
				DataPackage pkg = new DataPackage();
				pkg.SetText(_cur.Text);
				Clipboard.SetContent(pkg);
			}
			catch { }
		};
		dhikrBtns.Children.Add(btnAnother);
		dhikrBtns.Children.Add(btnCopy);
		dhikrCard.Children.Add(dhikrBtns);
		base.Children.Add(Card(dhikrCard, new Thickness(16.0, 16.0, 16.0, 16.0)));

		// Interactive Tasbih Counter Card
		StackPanel tasbihCard = new StackPanel { Spacing = 8.0 };
		tasbihCard.Children.Add(new TextBlock
		{
			Text = L.T("السبحة الإلكترونية"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		tasbihCard.Children.Add(_tasbihVal);
		tasbihCard.Children.Add(_tasbihBar);
		StackPanel tasbihRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		Button btnCount = new Button
		{
			Content = L.T("تسبيح (+1)"),
			MinWidth = 110.0,
			Style = (Style)Application.Current.Resources["AccentButtonStyle"]
		};
		ControlIds.Set(btnCount, "TasbihIncrement");
		btnCount.Click += delegate
		{
			_s.TasbihCount++;
			if (_s.TasbihTarget > 0 && _s.TasbihCount > _s.TasbihTarget)
			{
				_s.TasbihCount = 1;
			}
			ScheduleTasbihSave();
			UpdateTasbih();
			_tasbihChanged?.Invoke();
		};
		Button btnReset = new Button { Content = L.T("تصفير") };
		ControlIds.Set(btnReset, "TasbihReset");
		btnReset.Click += delegate
		{
			_s.TasbihCount = 0;
			ScheduleTasbihSave();
			UpdateTasbih();
			_tasbihChanged?.Invoke();
		};
		ComboBox cmbTarget = new ComboBox { MinWidth = 90.0 };
		cmbTarget.Items.Add("33");
		cmbTarget.Items.Add("100");
		cmbTarget.Items.Add("∞");
		cmbTarget.SelectedIndex = Math.Max(0, Array.IndexOf(Targets, _s.TasbihTarget));
		ControlIds.Set(cmbTarget, "TasbihTarget");
		cmbTarget.SelectionChanged += delegate
		{
			if (!_init && cmbTarget.SelectedIndex >= 0 && cmbTarget.SelectedIndex < Targets.Length)
			{
				_s.TasbihTarget = Targets[cmbTarget.SelectedIndex];
				_s.Save();
				UpdateTasbih();
				_tasbihChanged?.Invoke();
			}
		};
		tasbihRow.Children.Add(btnCount);
		tasbihRow.Children.Add(btnReset);
		tasbihRow.Children.Add(cmbTarget);
		tasbihCard.Children.Add(tasbihRow);
		base.Children.Add(Card(tasbihCard));

		StackPanel stackPanel2 = new StackPanel { Spacing = 10.0 };
		stackPanel2.Children.Add(new TextBlock
		{
			Text = L.T("التنبيه بالأذكار"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel2.Children.Add(_tgl);
		stackPanel2.Children.Add(new TextBlock
		{
			Text = L.T("إرسال تنبيه بالأذكار كل:"),
			FontWeight = FontWeights.SemiBold
		});
		foreach (int num2 in Presets)
		{
			_cmb.Items.Add(num2 + L.T(" دقيقة"));
		}
		stackPanel2.Children.Add(_cmb);
		stackPanel2.Children.Add(new TextBlock
		{
			Text = L.T("أو أدخل عدد\u064bا مخصص\u064bا من الدقائق:"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		});
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		stackPanel3.Children.Add(_custom);
		Button button2 = new Button { Content = L.T("تطبيق") };
		ControlIds.Set(button2, "AzkarApply");
		button2.Click += delegate { ApplyCustom(); };
		stackPanel3.Children.Add(button2);
		stackPanel2.Children.Add(stackPanel3);
		stackPanel2.Children.Add(_status);
		base.Children.Add(Card(stackPanel2));
		base.Children.Add(HijriUtil.Sec(new TextBlock
		{
			Text = L.T("المصدر: كتاب «حصن المسلم» للشيخ سعيد بن علي بن وهف القحطاني، وكتب الأذكار اليومية."),
			FontSize = 12.0,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(4.0, 2.0, 4.0, 0.0)
		}));
		int num3 = Array.IndexOf(Presets, _s.AzkarMinutes);
		_cmb.SelectedIndex = num3;
		if (num3 < 0)
		{
			_custom.Value = _s.AzkarMinutes;
		}
		_tgl.IsOn = _s.AzkarOn;
		_cmb.SelectionChanged += delegate
		{
			if (!_init && _cmb.SelectedIndex >= 0)
			{
				SetMinutes(Presets[_cmb.SelectedIndex]);
			}
		};
		_tgl.Toggled += delegate
		{
			if (!_init)
			{
				_s.AzkarOn = _tgl.IsOn;
				Save();
			}
		};
		_init = false;
		Show();
		UpdateStatus();
		UpdateTasbih();
	}

	private void PickNext()
	{
		string cat = _filter.SelectedIndex > 0 && _filter.SelectedIndex < _categories.Count
			? _categories[_filter.SelectedIndex]
			: "";
		if (string.IsNullOrEmpty(cat))
		{
			_cur = AzkarData.Random(_cur);
		}
		else
		{
			Dhikr[] pool = AzkarData.All.Where(d => d.Cat == cat).ToArray();
			if (pool.Length > 0)
			{
				int idx = Array.IndexOf(pool, _cur);
				_cur = pool[(idx + 1) % pool.Length];
			}
		}
		Show();
	}

	public void RefreshTasbih() => UpdateTasbih();

	private void ScheduleTasbihSave()
	{
		if (DispatcherQueue == null)
		{
			_s.Save();
			return;
		}
		if (_tasbihSaveTimer == null)
		{
			_tasbihSaveTimer = DispatcherQueue.CreateTimer();
			_tasbihSaveTimer.Interval = TimeSpan.FromMilliseconds(500);
			_tasbihSaveTimer.IsRepeating = false;
			_tasbihSaveTimer.Tick += delegate { _s.Save(); };
		}
		_tasbihSaveTimer.Start();
	}

	private void UpdateTasbih()
	{
		if (_s.TasbihTarget > 0)
		{
			_tasbihVal.Text = $"{_s.TasbihCount} / {_s.TasbihTarget}";
			_tasbihBar.Visibility = Visibility.Visible;
			_tasbihBar.Maximum = _s.TasbihTarget;
			_tasbihBar.Value = Math.Min(_s.TasbihCount, _s.TasbihTarget);
		}
		else
		{
			_tasbihVal.Text = _s.TasbihCount.ToString();
			_tasbihBar.Visibility = Visibility.Collapsed;
		}
	}

	private void Show()
	{
		_text.Text = _cur.Text;
		_cat.Text = _cur.Cat;
	}

	private void ApplyCustom()
	{
		if (!double.IsNaN(_custom.Value))
		{
			int num = (int)Math.Clamp(Math.Round(_custom.Value), 1.0, 1440.0);
			SetMinutes(num);
			_init = true;
			int selectedIndex = Array.IndexOf(Presets, num);
			_cmb.SelectedIndex = selectedIndex;
			_init = false;
		}
	}

	private void SetMinutes(int m)
	{
		_s.AzkarMinutes = m;
		Save();
	}

	private void Save()
	{
		_s.Save();
		_changed();
		UpdateStatus();
	}

	private void UpdateStatus()
	{
		_status.Text = (_s.AzkarOn ? (L.T("التنبيه مفع\u0651ل: كل ") + _s.AzkarMinutes + L.T(" دقيقة.")) : (L.T("التنبيه متوقف. فع\u0651له ليصلك ذكر كل ") + _s.AzkarMinutes + L.T(" دقيقة.")));
	}
}
