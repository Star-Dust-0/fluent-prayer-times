using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.UI;

namespace FluentPrayerTimes;

public sealed partial class MainWindow
{
	private static readonly int[] PreAdhanOptions = { 0, 5, 10, 15, 30 };

	private static readonly string[] ZOrderTags = { "topmost", "normal", "desktop" };

	private static readonly string[] WidgetBackdropTags = { "acrylic", "micaalt", "solid" };

	private static readonly CultureInfo ArEgCulture = new CultureInfo("ar-EG");

	private void BuildWidgetGallery()
	{
		L.Clear(PanelWidgetGallery);

		// Quick presets row
		PanelWidgetGallery.Children.Add(new TextBlock
		{
			Text = L.T("قوالب سريعة للويدجتس"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0, 4, 0, 2)
		});
		StackPanel presetsRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6.0 };
		(string id, string label)[] presets =
		{
			("minimal", "الوضع البسيط"),
			("full", "لوحة متكاملة"),
			("ramadan", "وضع رمضان")
		};
		foreach (var (pid, plabel) in presets)
		{
			string targetPreset = pid;
			Button b = new Button { Content = L.T(plabel), FontSize = 12.0, Padding = new Thickness(10, 4, 10, 4) };
			ControlIds.Set(b, "WidgetPreset_" + targetPreset);
			b.Click += delegate
			{
				_widgets.ApplyPreset(targetPreset);
				SyncWidgetToggle();
				BuildWidgetGallery();
			};
			presetsRow.Children.Add(b);
		}
		PanelWidgetGallery.Children.Add(presetsRow);

		PanelWidgetGallery.Children.Add(new TextBlock
		{
			Text = L.T("معرض الويدجتس (يمكن تفعيل أكثر من ويدجت)"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0, 6, 0, 2)
		});

		foreach (var spec in WidgetWindow.Styles)
		{
			string styleId = spec.Id;
			Grid row = new Grid { ColumnSpacing = 8.0 };
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			TextBlock lbl = new TextBlock
			{
				Text = L.T(spec.NameAr),
				VerticalAlignment = VerticalAlignment.Center,
				TextWrapping = TextWrapping.Wrap
			};
			ToggleSwitch tgl = new ToggleSwitch
			{
				IsOn = _widgets.IsStyleActive(styleId) || (_s.WidgetVisible && _s.ActiveWidgets.Contains(styleId)),
				OnContent = L.T("ظاهر"),
				OffContent = L.T("مخفي"),
				MinWidth = 0.0
			};
			ControlIds.Set(tgl, "WidgetStyleToggle_" + styleId);
			tgl.Toggled += delegate
			{
				if (!_loading)
				{
					_widgets.SetWidget(styleId, tgl.IsOn);
					SyncWidgetToggle();
				}
			};
			Grid.SetColumn(lbl, 0);
			Grid.SetColumn(tgl, 1);
			row.Children.Add(lbl);
			row.Children.Add(tgl);
			PanelWidgetGallery.Children.Add(row);
		}

		// Widget backdrop material
		PanelWidgetGallery.Children.Add(new TextBlock
		{
			Text = L.T("خلفية الويدجت"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0, 8, 0, 0)
		});
		ComboBox cmbBackdrop = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
		cmbBackdrop.Items.Add(L.T("Acrylic شفاف مموّه"));
		cmbBackdrop.Items.Add(L.T("Mica Alt متناغم مع الخلفية"));
		cmbBackdrop.Items.Add(L.T("بطاقة معتمة أنيقة"));
		cmbBackdrop.SelectedIndex = Math.Max(0, Array.IndexOf(WidgetBackdropTags, _s.WidgetBackdrop));
		ControlIds.Set(cmbBackdrop, "WidgetBackdropCombo");
		cmbBackdrop.SelectionChanged += delegate
		{
			if (!_loading && cmbBackdrop.SelectedIndex >= 0 && cmbBackdrop.SelectedIndex < WidgetBackdropTags.Length)
			{
				_s.WidgetBackdrop = WidgetBackdropTags[cmbBackdrop.SelectedIndex];
				_s.Save();
				_widgets.ApplyAppearance();
			}
		};
		PanelWidgetGallery.Children.Add(cmbBackdrop);

		// Z-order mode
		PanelWidgetGallery.Children.Add(new TextBlock
		{
			Text = L.T("وضع ظهور الويدجت"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0, 8, 0, 0)
		});
		ComboBox cmbZ = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
		cmbZ.Items.Add(L.T("فوق كل النوافذ"));
		cmbZ.Items.Add(L.T("عادي"));
		cmbZ.Items.Add(L.T("مثبّت على سطح المكتب (خلف النوافذ)"));
		cmbZ.SelectedIndex = Math.Max(0, Array.IndexOf(ZOrderTags, _s.EffectiveZOrder()));
		ControlIds.Set(cmbZ, "WidgetZOrderCombo");
		cmbZ.SelectionChanged += delegate
		{
			if (!_loading && cmbZ.SelectedIndex >= 0 && cmbZ.SelectedIndex < ZOrderTags.Length)
			{
				_s.WidgetZOrder = ZOrderTags[cmbZ.SelectedIndex];
				_s.WidgetPinned = _s.WidgetZOrder == "topmost";
				_s.Save();
				_widgets.ApplyAppearance();
			}
		};
		PanelWidgetGallery.Children.Add(cmbZ);

		// Opacity slider
		Slider sldOpacity = new Slider
		{
			Header = L.T("شفافية الويدجت"),
			Minimum = 35,
			Maximum = 100,
			StepFrequency = 5,
			Value = Math.Round(_s.WidgetOpacity * 100.0)
		};
		ControlIds.Set(sldOpacity, "WidgetOpacitySlider");
		sldOpacity.ValueChanged += delegate
		{
			if (!_loading)
			{
				_s.WidgetOpacity = Math.Clamp(sldOpacity.Value / 100.0, 0.35, 1.0);
				_s.Save();
				_widgets.ApplyAppearance();
			}
		};
		PanelWidgetGallery.Children.Add(sldOpacity);

		// Scale slider
		Slider sldScale = new Slider
		{
			Header = L.T("حجم الويدجت (%)"),
			Minimum = 80,
			Maximum = 135,
			StepFrequency = 5,
			Value = Math.Round(_s.WidgetScale * 100.0)
		};
		ControlIds.Set(sldScale, "WidgetScaleSlider");
		sldScale.ValueChanged += delegate
		{
			if (!_loading)
			{
				_s.WidgetScale = Math.Clamp(sldScale.Value / 100.0, 0.8, 1.35);
				_s.Save();
				_widgets.ApplyAppearance();
			}
		};
		PanelWidgetGallery.Children.Add(sldScale);

		// Rich display options
		ToggleSwitch MakeToggle(string headerAr, bool initial, Action<bool> onChanged)
		{
			ToggleSwitch t = new ToggleSwitch
			{
				Header = L.T(headerAr),
				IsOn = initial,
				OnContent = L.T("مفعّل"),
				OffContent = L.T("متوقف")
			};
			t.Toggled += delegate
			{
				if (!_loading) onChanged(t.IsOn);
			};
			return t;
		}

		PanelWidgetGallery.Children.Add(MakeToggle("عرض الثواني في العدّاد", _s.WidgetShowSeconds, v => { _s.WidgetShowSeconds = v; _s.Save(); Tick(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("عرض شريط التقدم في الويدجتس", _s.WidgetShowProgress, v => { _s.WidgetShowProgress = v; _s.Save(); _widgets.ApplyAppearance(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("عرض المدينة والتاريخ الهجري في الويدجت", _s.WidgetShowMeta, v => { _s.WidgetShowMeta = v; _s.Save(); _widgets.ApplyAppearance(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("إطار بلون السمة حول الويدجت", _s.WidgetAccentBorder, v => { _s.WidgetAccentBorder = v; _s.Save(); _widgets.ApplyAppearance(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("إخفاء تلقائي عند ملء الشاشة", _s.WidgetHideFullscreen, v => { _s.WidgetHideFullscreen = v; _s.Save(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("قفل مكان الويدجت", _s.WidgetLocked, v => { _s.WidgetLocked = v; _s.Save(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("تجاهل نقرات الماوس (Click-Through)", _s.WidgetClickThrough, v => { _s.WidgetClickThrough = v; _s.Save(); _widgets.ApplyAppearance(); }));
		PanelWidgetGallery.Children.Add(MakeToggle("تحريك حر (بدون التصاق تلقائي)", _s.WidgetFreePosition, v => { _s.WidgetFreePosition = v; _s.Save(); }));

		Button btnResetPos = new Button { Content = L.T("إعادة ضبط مواقع الويدجتس"), Margin = new Thickness(0, 4, 0, 0) };
		ControlIds.Set(btnResetPos, "WidgetResetPositions");
		btnResetPos.Click += delegate { _widgets.ResetPositions(); };
		PanelWidgetGallery.Children.Add(btnResetPos);
	}

	private void AppendV2CalculationControls()
	{
		ToggleSwitch tgl24 = new ToggleSwitch
		{
			Header = L.T("تنسيق 24 ساعة"),
			IsOn = _s.Use24HourFormat,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		ControlIds.Set(tgl24, "Use24HourToggle");
		tgl24.Toggled += delegate
		{
			if (!_loading)
			{
				_s.Use24HourFormat = tgl24.IsOn;
				_s.Save();
				RefreshDisplayedTimes();
			}
		};
		CalculationControls.Children.Add(tgl24);

		ToggleSwitch tglExtras = new ToggleSwitch
		{
			Header = L.T("عرض الأوقات الإضافية والقبلة"),
			IsOn = _s.ShowExtraTimes,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		tglExtras.Toggled += delegate
		{
			if (!_loading)
			{
				_s.ShowExtraTimes = tglExtras.IsOn;
				_s.Save();
				CardExtras.Visibility = _s.ShowExtraTimes ? Visibility.Visible : Visibility.Collapsed;
			}
		};
		CalculationControls.Children.Add(tglExtras);

		NumberBox numHijri = new NumberBox
		{
			Header = L.T("تعديل التاريخ الهجري (أيام)"),
			Minimum = -2.0,
			Maximum = 2.0,
			Value = _s.HijriOffset,
			SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact
		};
		ControlIds.Set(numHijri, "HijriOffsetBox");
		numHijri.ValueChanged += delegate(NumberBox _, NumberBoxValueChangedEventArgs e)
		{
			if (!_loading && !double.IsNaN(e.NewValue))
			{
				_s.HijriOffset = (int)Math.Clamp(Math.Round(e.NewValue), -2, 2);
				_s.Save();
				L.Clear(PanelCalendar);
				PanelCalendar.Children.Add(new CalendarPage(_s, _hwnd));
				if (_res != null) ShowDatesAndCity(_res);
			}
		};
		CalculationControls.Children.Add(numHijri);

		// Manual Prayer Offsets Expander
		StackPanel offsetList = new StackPanel { Spacing = 6.0 };
		for (int i = 0; i < 6; i++)
		{
			int idx = i;
			Grid g = new Grid { ColumnSpacing = 8.0 };
			g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
			g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			TextBlock lbl = new TextBlock { Text = Times.Names[i], VerticalAlignment = VerticalAlignment.Center };
			NumberBox nb = new NumberBox
			{
				Minimum = -60.0,
				Maximum = 60.0,
				Value = _s.OffsetFor(i),
				SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
				Width = 120.0,
				FlowDirection = FlowDirection.LeftToRight
			};
			nb.ValueChanged += delegate(NumberBox _, NumberBoxValueChangedEventArgs e)
			{
				if (!_loading && !double.IsNaN(e.NewValue))
				{
					_s.PrayerOffsets[idx] = (int)Math.Clamp(Math.Round(e.NewValue), -60, 60);
					_s.Save();
					InvalidateOffsetCache();
					RefreshDisplayedTimes();
				}
			};
			Grid.SetColumn(lbl, 0);
			Grid.SetColumn(nb, 1);
			g.Children.Add(lbl);
			g.Children.Add(nb);
			offsetList.Children.Add(g);
		}
		Expander expOffsets = new Expander
		{
			Header = L.T("تعديل الدقائق يدويًا لكل صلاة"),
			Content = offsetList,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			HorizontalContentAlignment = HorizontalAlignment.Stretch
		};
		CalculationControls.Children.Add(expOffsets);
	}

	private void AppendV2SoundControls()
	{
		Slider sldVol = new Slider
		{
			Header = L.T("مستوى صوت الأذان والإقامة (%)"),
			Minimum = 0,
			Maximum = 100,
			StepFrequency = 5,
			Value = Math.Round(_s.SoundVolume * 100.0)
		};
		sldVol.ValueChanged += delegate
		{
			if (!_loading)
			{
				_s.SoundVolume = Math.Clamp(sldVol.Value / 100.0, 0.0, 1.0);
				_s.Save();
			}
		};
		PanelSounds.Children.Add(sldVol);

		ToggleSwitch tglFade = new ToggleSwitch
		{
			Header = L.T("تدرّج الصوت عند بدء الأذان"),
			IsOn = _s.SoundFadeIn,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		tglFade.Toggled += delegate
		{
			if (!_loading) { _s.SoundFadeIn = tglFade.IsOn; _s.Save(); }
		};
		PanelSounds.Children.Add(tglFade);

		// Pre-Adhan reminder
		PanelSounds.Children.Add(new TextBlock
		{
			Text = L.T("تنبيه قبل الأذان (للاستعداد والوضوء)"),
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0, 4, 0, 0)
		});
		ComboBox cmbPre = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
		cmbPre.Items.Add(L.T("متوقف"));
		cmbPre.Items.Add("5 " + L.T("دقيقة"));
		cmbPre.Items.Add("10 " + L.T("دقيقة"));
		cmbPre.Items.Add("15 " + L.T("دقيقة"));
		cmbPre.Items.Add("30 " + L.T("دقيقة"));
		cmbPre.SelectedIndex = Math.Max(0, Array.IndexOf(PreAdhanOptions, _s.PreAdhanMinutes));
		cmbPre.SelectionChanged += delegate
		{
			if (!_loading && cmbPre.SelectedIndex >= 0 && cmbPre.SelectedIndex < PreAdhanOptions.Length)
			{
				_s.PreAdhanMinutes = PreAdhanOptions[cmbPre.SelectedIndex];
				_s.Save();
			}
		};
		PanelSounds.Children.Add(cmbPre);

		// Friday Surah Al-Kahf reminder
		ToggleSwitch tglKahf = new ToggleSwitch
		{
			Header = L.T("تذكير سورة الكهف يوم الجمعة"),
			IsOn = _s.FridayKahfReminder,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		tglKahf.Toggled += delegate
		{
			if (!_loading) { _s.FridayKahfReminder = tglKahf.IsOn; _s.Save(); }
		};
		PanelSounds.Children.Add(tglKahf);

		// Windows Focus Assist awareness
		ToggleSwitch tglFocus = new ToggleSwitch
		{
			Header = L.T("احترام وضع عدم الإزعاج وملء الشاشة في ويندوز"),
			IsOn = _s.RespectFocusAssist,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		tglFocus.Toggled += delegate
		{
			if (!_loading) { _s.RespectFocusAssist = tglFocus.IsOn; _s.Save(); }
		};
		PanelSounds.Children.Add(tglFocus);

		// Global Windows Hotkey (Ctrl+Alt+P)
		ToggleSwitch tglHotkey = new ToggleSwitch
		{
			Header = L.T("اختصار فتح سريع من أي مكان (Ctrl+Alt+P)"),
			IsOn = _s.GlobalHotkeyEnabled,
			OnContent = L.T("مفعّل"),
			OffContent = L.T("متوقف")
		};
		tglHotkey.Toggled += delegate
		{
			if (!_loading)
			{
				_s.GlobalHotkeyEnabled = tglHotkey.IsOn;
				_s.Save();
				_tray?.SetGlobalHotkey(_s.GlobalHotkeyEnabled);
			}
		};
		PanelSounds.Children.Add(tglHotkey);

		// Custom Adhan audio file with Native Windows FileOpenPicker
		TextBox txtCustomAdhan = new TextBox
		{
			Header = L.T("مسار ملف أذان مخصص (اختياري)"),
			PlaceholderText = @"C:\path\to\adhan.mp3",
			Text = _s.CustomAdhanPath
		};
		StackPanel adhanBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8.0 };
		Button btnBrowseAdhan = new Button { Content = L.T("استعراض…") };
		btnBrowseAdhan.Click += async delegate
		{
			string? picked = await WindowsNative.PickAudioFileAsync(_hwnd);
			if (!string.IsNullOrEmpty(picked))
			{
				txtCustomAdhan.Text = picked;
				_s.CustomAdhanPath = picked;
				_s.AdhanSound = "custom";
				_s.Save();
			}
		};
		Button btnSaveAudio = new Button { Content = L.T("حفظ المسار") };
		btnSaveAudio.Click += delegate
		{
			_s.CustomAdhanPath = txtCustomAdhan.Text.Trim().Trim('"');
			if (!string.IsNullOrEmpty(_s.CustomAdhanPath)) _s.AdhanSound = "custom";
			_s.Save();
		};
		adhanBtns.Children.Add(btnBrowseAdhan);
		adhanBtns.Children.Add(btnSaveAudio);
		PanelSounds.Children.Add(txtCustomAdhan);
		PanelSounds.Children.Add(adhanBtns);

		// Custom Iqama audio file with Native Windows FileOpenPicker
		TextBox txtCustomIqama = new TextBox
		{
			Header = L.T("مسار ملف إقامة مخصص (اختياري)"),
			PlaceholderText = @"C:\path\to\iqama.mp3",
			Text = _s.CustomIqamaPath
		};
		StackPanel iqamaBtns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8.0 };
		Button btnBrowseIqama = new Button { Content = L.T("استعراض…") };
		btnBrowseIqama.Click += async delegate
		{
			string? picked = await WindowsNative.PickAudioFileAsync(_hwnd);
			if (!string.IsNullOrEmpty(picked))
			{
				txtCustomIqama.Text = picked;
				_s.CustomIqamaPath = picked;
				_s.IqamaSound = "custom";
				_s.Save();
			}
		};
		Button btnSaveIqama = new Button { Content = L.T("حفظ المسار") };
		btnSaveIqama.Click += delegate
		{
			_s.CustomIqamaPath = txtCustomIqama.Text.Trim().Trim('"');
			if (!string.IsNullOrEmpty(_s.CustomIqamaPath)) _s.IqamaSound = "custom";
			_s.Save();
		};
		iqamaBtns.Children.Add(btnBrowseIqama);
		iqamaBtns.Children.Add(btnSaveIqama);
		PanelSounds.Children.Add(txtCustomIqama);
		PanelSounds.Children.Add(iqamaBtns);
	}

	private void RefreshSavedLocationsUi()
	{
		PanelSavedLocations.Children.Clear();
		if (_s.SavedLocations == null || _s.SavedLocations.Count == 0)
		{
			PanelSavedLocations.Visibility = Visibility.Collapsed;
			return;
		}
		PanelSavedLocations.Visibility = Visibility.Visible;
		foreach (Loc saved in _s.SavedLocations.Take(5))
		{
			Loc target = saved;
			Button chip = new Button
			{
				Content = target.Display,
				FontSize = 11.0,
				Padding = new Thickness(8, 3, 8, 3),
				CornerRadius = new CornerRadius(12)
			};
			chip.Click += delegate
			{
				_s.Location = new Loc
				{
					Name = target.Name,
					NameAr = target.NameAr,
					Lat = target.Lat,
					Lon = target.Lon,
					UseCity = target.UseCity,
					CountryAr = target.CountryAr,
					Cc = target.Cc,
					Tz = target.Tz
				};
				LocationChanged();
			};
			PanelSavedLocations.Children.Add(chip);
		}
	}

	private void SaveCurrentLocation()
	{
		if (_s.LocationPending) return;
		string key = _s.Location.Key;
		if (!_s.SavedLocations.Any(x => x.Key == key))
		{
			_s.SavedLocations.Add(new Loc
			{
				Name = _s.Location.Name,
				NameAr = _s.Location.NameAr,
				Lat = _s.Location.Lat,
				Lon = _s.Location.Lon,
				UseCity = _s.Location.UseCity,
				CountryAr = _s.Location.CountryAr,
				Cc = _s.Location.Cc,
				Tz = _s.Location.Tz
			});
			_s.Save();
			RefreshSavedLocationsUi();
		}
	}

	private void UpdateExtrasUi(DateTime now, Dictionary<string, string>? today, Dictionary<string, string>? tomorrow)
	{
		CardExtras.Visibility = _s.ShowExtraTimes ? Visibility.Visible : Visibility.Collapsed;
		if (!_s.ShowExtraTimes) return;

		var extras = IslamicCalc.ComputeExtraTimes(now, today, tomorrow);
		if (extras != null)
		{
			TxtImsak.Text = Times.FormatTime(extras.Imsak, _s.Use24HourFormat);
			TxtDuha.Text = Times.FormatTime(extras.Duha, _s.Use24HourFormat);
			TxtMidnight.Text = Times.FormatTime(extras.Midnight, _s.Use24HourFormat);
			TxtLastThird.Text = Times.FormatTime(extras.LastThird, _s.Use24HourFormat);
		}
		else
		{
			TxtImsak.Text = "--:--";
			TxtDuha.Text = "--:--";
			TxtMidnight.Text = "--:--";
			TxtLastThird.Text = "--:--";
		}

		double angle = IslamicCalc.QiblaAngle(_s.Location.Lat, _s.Location.Lon);
		double distKm = IslamicCalc.DistanceToKaabaKm(_s.Location.Lat, _s.Location.Lon);
		string dir = L.T(IslamicCalc.CardinalKey(angle));
		TxtQibla.Text = $"{L.T("القبلة")}: {angle:F0}° ({dir})  •  {distKm:N0} {L.T("كم")}";
	}

	private void RefreshDisplayedTimes()
	{
		InvalidateOffsetCache();
		if (_res?.Today != null)
		{
			var adj = GetAdjustedToday(_res.Today.T);
			for (int i = 0; i < 6; i++)
			{
				_rowTime[i].Text = Times.FormatTime(adj[Times.Keys[i]], _s.Use24HourFormat);
			}
			var tomAdj = _res.Tomorrow != null ? GetAdjustedTomorrow(_res.Tomorrow.T) : null;
			UpdateExtrasUi(Times.Now(_s.TzParam ?? _s.Location.Tz), adj, tomAdj);
		}
		_hl = -2;
		Tick();
	}

	private void CheckV2Reminders(DateTime now, Dictionary<string, string> today)
	{
		if (_s.NotifyAdhan && _s.PreAdhanMinutes > 0)
		{
			for (int i = 0; i < Times.Keys.Length; i++)
			{
				if (i == 1) continue;
				DateTime adhan = Times.PrayerAt(now.Date, today, i);
				DateTime pre = adhan.AddMinutes(-_s.PreAdhanMinutes);
				string key = now.Date.ToString("yyyyMMdd") + "-pre-" + i;
				if (now >= pre && (now - pre).TotalSeconds < 90 && key != _s.LastPreAdhanKey)
				{
					_s.LastPreAdhanKey = key;
					_s.Save();
					try
					{
						Notify2("pre-adhan", L.T("مواقيت الصلاة"),
							$"{L.T("اقترب موعد صلاة ")}{Times.Names[i]} ({_s.PreAdhanMinutes} {L.T("دقيقة")})", false);
					}
					catch (Exception ex) { Log.Error("pre-adhan-notification", ex); }
				}
			}
		}

		if (_s.FridayKahfReminder && now.DayOfWeek == DayOfWeek.Friday && now.Hour >= 9 && now.Hour <= 13)
		{
			string todayKey = now.ToString("yyyyMMdd");
			if (_s.LastKahfDate != todayKey)
			{
				_s.LastKahfDate = todayKey;
				_s.Save();
				try
				{
					Notify2("kahf", L.T("جمعة مباركة"), L.T("لا تنسَ قراءة سورة الكهف والإكثار من الصلاة على النبي ﷺ."), false);
				}
				catch (Exception ex) { Log.Error("kahf-notification", ex); }
			}
		}
	}

	private WidgetSnapshot BuildWidgetSnapshot(
		string name, string time, string count, string header, Color? color, bool msg, string unit,
		DateTime now, Dictionary<string, string>? today, Dictionary<string, string>? tomorrow, int activeIdx, double progress,
		string countWithSeconds = "", Times.Phase phase = Times.Phase.Next)
	{
		string hijri = "";
		if (_res?.Today != null)
		{
			if (_s.HijriOffset == 0) hijri = L.LocHijri(_res.Today.Hijri);
			else
			{
				var (hy, hm, hd) = IslamicCalc.AdjustedHijri(now, _s.HijriOffset);
				hijri = $"{hd} {HijriUtil.HMonths[hm - 1]} {hy} {L.T("هـ")}";
			}
		}
		string greg = L.IsArabic
			? now.ToString("dddd d MMMM yyyy", ArEgCulture)
			: $"{HijriUtil.Days[(int)now.DayOfWeek]} {now.Day} {HijriUtil.GMonths[now.Month - 1]} {now.Year}";
		var (solarProg, isDay) = IslamicCalc.SolarProgress(now, today);
		var fasting = IslamicCalc.GetFastingInfo(now, today, tomorrow, _s.HijriOffset);
		var occasion = IslamicCalc.NextOccasion(now, _s.HijriOffset);
		var extras = IslamicCalc.ComputeExtraTimes(now, today, tomorrow);
		double qAngle = IslamicCalc.QiblaAngle(_s.Location.Lat, _s.Location.Lon);
		double qDist = IslamicCalc.DistanceToKaabaKm(_s.Location.Lat, _s.Location.Lon);
		string qDir = L.T(IslamicCalc.CardinalKey(qAngle));

		return new WidgetSnapshot(
			name, time, count, header, color, msg, unit,
			progress, now, hijri, greg, _s.Location.Display,
			today, activeIdx, _s.Use24HourFormat, Sounds.Playing,
			fasting, occasion, solarProg, isDay,
			countWithSeconds, extras, qAngle, qDir, qDist, phase);
	}
}
