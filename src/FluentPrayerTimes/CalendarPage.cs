using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace FluentPrayerTimes;

internal sealed class CalendarPage : StackPanel
{
	private readonly Settings? _s;

	private readonly nint _ownerHwnd;

	private int _y;

	private int _m;

	private readonly TextBlock _title = new TextBlock
	{
		FontSize = 22.0,
		FontWeight = FontWeights.SemiBold,
		HorizontalAlignment = HorizontalAlignment.Center
	};

	private readonly TextBlock _sub = HijriUtil.Sec(new TextBlock
	{
		FontSize = 13.0,
		HorizontalAlignment = HorizontalAlignment.Center
	});

	private readonly Grid _grid = new Grid
	{
		FlowDirection = L.Flow,
		RowSpacing = 2.0,
		ColumnSpacing = 2.0
	};

	private readonly StackPanel _list = new StackPanel
	{
		Spacing = 6.0
	};

	private readonly TextBlock _dayPreviewTitle = new TextBlock
	{
		FontSize = 14.0,
		FontWeight = FontWeights.SemiBold,
		TextWrapping = TextWrapping.Wrap
	};

	private readonly TextBlock _dayPreviewBody = HijriUtil.Sec(new TextBlock
	{
		FontSize = 12.0,
		TextWrapping = TextWrapping.Wrap
	});

	private readonly Border _dayPreviewCard;

	private readonly TextBlock _exportStatus = HijriUtil.Sec(new TextBlock
	{
		FontSize = 12.0,
		HorizontalAlignment = HorizontalAlignment.Center,
		TextWrapping = TextWrapping.Wrap
	});

	private static string[] Head => new string[7]
	{
		L.T("السبت"),
		L.T("الأحد"),
		L.T("الاثنين"),
		L.T("الثلاثاء"),
		L.T("الأربعاء"),
		L.T("الخميس"),
		L.T("الجمعة")
	};

	private DateTime CityToday()
	{
		if (_s != null)
		{
			return Times.Now(_s.TzParam ?? _s.Location.Tz).Date;
		}
		return DateTime.Today;
	}

	private int HijriOffset => _s?.HijriOffset ?? 0;

	public CalendarPage(Settings? s = null, nint ownerHwnd = 0)
	{
		_s = s;
		_ownerHwnd = ownerHwnd;
		base.Spacing = 10.0;
		(_y, _m, _) = IslamicCalc.AdjustedHijri(CityToday(), HijriOffset);
		base.Children.Add(new TextBlock
		{
			Text = L.T("التقويم الهجري"),
			FontSize = 24.0,
			FontWeight = FontWeights.SemiBold
		});
		Grid grid = new Grid
		{
			ColumnDefinitions =
			{
				new ColumnDefinition { Width = GridLength.Auto },
				new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) },
				new ColumnDefinition { Width = GridLength.Auto }
			}
		};
		Button button = new Button
		{
			Content = new FontIcon { Glyph = (L.Rtl ? "\ue76c" : "\ue76b") }
		};
		Button button2 = new Button
		{
			Content = new FontIcon { Glyph = (L.Rtl ? "\ue76b" : "\ue76c") }
		};
		ControlIds.Set(button, "CalendarPrevious");
		ControlIds.Set(button2, "CalendarNext");
		ControlIds.Set(_title, "CalendarTitle");
		button.Click += delegate { Step(-1); };
		button2.Click += delegate { Step(1); };
		StackPanel stackPanel = new StackPanel { Spacing = 2.0 };
		stackPanel.Children.Add(_title);
		stackPanel.Children.Add(_sub);
		Grid.SetColumn(button, 0);
		Grid.SetColumn(stackPanel, 1);
		Grid.SetColumn(button2, 2);
		grid.Children.Add(button);
		grid.Children.Add(stackPanel);
		grid.Children.Add(button2);

		StackPanel actionRow = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		Button button3 = new Button
		{
			Content = L.T("اليوم"),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		ControlIds.Set(button3, "CalendarToday");
		button3.Click += delegate
		{
			(_y, _m, _) = IslamicCalc.AdjustedHijri(CityToday(), HijriOffset);
			Render();
		};
		Button btnExport = new Button
		{
			Content = L.T("تصدير الشهر (CSV)"),
			HorizontalAlignment = HorizontalAlignment.Center
		};
		ControlIds.Set(btnExport, "CalendarExport");
		btnExport.Click += delegate { ExportMonthCsv(); };
		actionRow.Children.Add(button3);
		actionRow.Children.Add(btnExport);

		StackPanel stackPanel2 = new StackPanel { Spacing = 8.0 };
		stackPanel2.Children.Add(grid);
		stackPanel2.Children.Add(_grid);
		base.Children.Add(HijriUtil.Card(stackPanel2, new Thickness(8.0, 12.0, 8.0, 12.0)));
		base.Children.Add(actionRow);
		base.Children.Add(_exportStatus);

		StackPanel previewStack = new StackPanel { Spacing = 4.0 };
		previewStack.Children.Add(_dayPreviewTitle);
		previewStack.Children.Add(_dayPreviewBody);
		_dayPreviewCard = HijriUtil.Card(previewStack, new Thickness(12.0, 10.0, 12.0, 10.0));
		_dayPreviewCard.Visibility = Visibility.Collapsed;
		base.Children.Add(_dayPreviewCard);

		StackPanel stackPanel3 = new StackPanel { Spacing = 8.0 };
		stackPanel3.Children.Add(new TextBlock
		{
			Text = L.T("المناسبات في هذا الشهر"),
			FontSize = 16.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel3.Children.Add(_list);
		base.Children.Add(HijriUtil.Card(stackPanel3));
		Render();
	}

	private void Step(int d)
	{
		int nextM = _m + d;
		int nextY = _y;
		if (nextM > 12)
		{
			nextM = 1;
			nextY++;
		}
		else if (nextM < 1)
		{
			nextM = 12;
			nextY--;
		}
		if (nextY < HijriUtil.MinYear || nextY > HijriUtil.MaxYear)
		{
			return;
		}
		_y = nextY;
		_m = nextM;
		Render();
	}

	private static Brush? TryResourceBrush(string key)
	{
		try
		{
			if (Application.Current.Resources.TryGetValue(key, out object value) && value is Brush b)
			{
				return b;
			}
		}
		catch { }
		return null;
	}

	private static Color AccentColor()
	{
		try
		{
			if (Application.Current.Resources.TryGetValue("SystemAccentColor", out object value) && value is Color c)
			{
				return c;
			}
		}
		catch { }
		return HijriUtil.Sky;
	}

	private void ShowDayPreview(DateTime gregDate, int hijriDay)
	{
		_dayPreviewTitle.Text = $"{hijriDay} {HijriUtil.HMonths[_m - 1]} {_y}  •  {gregDate.Day} {HijriUtil.GMonths[gregDate.Month - 1]} {gregDate.Year}";
		var lines = new List<string>();
		if (_s != null)
		{
			var local = Times.LocalDay(_s, gregDate, null);
			if (local != null)
			{
				var adj = Times.ApplyOffsets(local.T, _s);
				var parts = new List<string>();
				for (int i = 0; i < Times.Keys.Length; i++)
				{
					parts.Add($"{Times.Names[i]}: {Times.FormatTime(adj[Times.Keys[i]], _s.Use24HourFormat)}");
				}
				lines.Add(string.Join("  |  ", parts));
			}
		}
		var ev = HijriUtil.Events(_m, hijriDay);
		if (ev.Count > 0)
		{
			lines.Add(string.Join(" • ", ev));
		}
		_dayPreviewBody.Text = lines.Count > 0 ? string.Join("\n", lines) : HijriUtil.Days[(int)gregDate.DayOfWeek];
		_dayPreviewCard.Visibility = Visibility.Visible;
	}

	private async void ExportMonthCsv()
	{
		try
		{
			DateTime first = HijriUtil.ToGreg(_y, _m, 1).AddDays(-HijriOffset);
			int daysInMonth = HijriUtil.Cal.GetDaysInMonth(_y, _m);
			StringBuilder sb = new StringBuilder();
			sb.AppendLine("Hijri,Gregorian,Day,Fajr,Sunrise,Dhuhr,Asr,Maghrib,Isha");
			for (int d = 1; d <= daysInMonth; d++)
			{
				DateTime g = first.AddDays(d - 1);
				string hijriStr = $"{d} {HijriUtil.HMonths[_m - 1]} {_y}";
				string gregStr = g.ToString("yyyy-MM-dd");
				string dayName = HijriUtil.Days[(int)g.DayOfWeek];
				string[] cols = { "", "", "", "", "", "" };
				if (_s != null && Times.LocalDay(_s, g, null) is Day local)
				{
					var adj = Times.ApplyOffsets(local.T, _s);
					for (int i = 0; i < 6; i++)
					{
						cols[i] = Times.FormatTime(adj[Times.Keys[i]], _s.Use24HourFormat);
					}
				}
				sb.AppendLine($"\"{hijriStr}\",{gregStr},\"{dayName}\",{string.Join(",", cols)}");
			}
			string suggested = $"FluentPrayerTimes-{_y}-{_m:00}";
			string? path = null;
			if (_ownerHwnd != IntPtr.Zero && !App.TestMode)
			{
				path = await WindowsNative.PickCsvSavePathAsync(_ownerHwnd, suggested);
				if (string.IsNullOrEmpty(path)) return;
			}
			else
			{
				string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
				if (string.IsNullOrEmpty(docs)) docs = App.AppData;
				path = System.IO.Path.Combine(docs, suggested + ".csv");
			}
			File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
			_exportStatus.Text = L.T("تم حفظ الملف في: ") + path;
		}
		catch (Exception ex)
		{
			Log.Error("calendar-export", ex);
			_exportStatus.Text = L.T("تعذر تصدير الجدول.");
		}
	}

	private void Render()
	{
		DateTime dateTime = HijriUtil.ToGreg(_y, _m, 1).AddDays(-HijriOffset);
		int daysInMonth = HijriUtil.Cal.GetDaysInMonth(_y, _m);
		DateTime dateTime2 = dateTime.AddDays(daysInMonth - 1);
		_title.Text = HijriUtil.HMonths[_m - 1] + " " + _y;
		if (dateTime.Month == dateTime2.Month && dateTime.Year == dateTime2.Year)
		{
			_sub.Text = HijriUtil.GMonths[dateTime.Month - 1] + " " + dateTime.Year;
		}
		else if (dateTime.Year == dateTime2.Year)
		{
			_sub.Text = HijriUtil.GMonths[dateTime.Month - 1] + " - " + HijriUtil.GMonths[dateTime2.Month - 1] + " " + dateTime2.Year;
		}
		else
		{
			_sub.Text = $"{HijriUtil.GMonths[dateTime.Month - 1]} {dateTime.Year} - {HijriUtil.GMonths[dateTime2.Month - 1]} {dateTime2.Year}";
		}

		_grid.Children.Clear();
		_grid.RowDefinitions.Clear();
		_grid.ColumnDefinitions.Clear();
		for (int i = 0; i < 7; i++)
		{
			_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
		}
		int num = (int)(dateTime.DayOfWeek + 1) % 7;
		int num2 = (num + daysInMonth + 6) / 7;
		for (int j = 0; j < num2 + 1; j++)
		{
			_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		}

		Brush? secBrush = TryResourceBrush("TextFillColorSecondaryBrush");
		Brush? ctrlBrush = TryResourceBrush("ControlFillColorDefaultBrush");
		Brush transparentBrush = new SolidColorBrush(Microsoft.UI.Colors.Transparent);

		for (int k = 0; k < 7; k++)
		{
			TextBlock textBlock = new TextBlock
			{
				Text = Head[k],
				FontSize = 11.0,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
			};
			if (secBrush != null) textBlock.Foreground = secBrush;
			Grid.SetColumn(textBlock, k);
			Grid.SetRow(textBlock, 0);
			_grid.Children.Add(textBlock);
		}

		Color accent = AccentColor();
		SolidColorBrush accentBrush = new SolidColorBrush(accent);
		SolidColorBrush todayBg = new SolidColorBrush(Color.FromArgb(60, accent.R, accent.G, accent.B));
		DateTime today = CityToday();

		for (int l = 1; l <= daysInMonth; l++)
		{
			int hDay = l;
			DateTime dateTime3 = dateTime.AddDays(l - 1);
			int num3 = num + l - 1;
			bool flag = dateTime3.Date == today;
			bool flag2 = HijriUtil.Events(_m, l).Count > 0;
			StackPanel stackPanel = new StackPanel
			{
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Spacing = 0.0
			};
			stackPanel.Children.Add(new TextBlock
			{
				Text = l.ToString(),
				FontSize = 15.0,
				FontWeight = (flag ? FontWeights.Bold : FontWeights.Normal),
				HorizontalAlignment = HorizontalAlignment.Center
			});
			TextBlock gregLbl = new TextBlock
			{
				Text = dateTime3.Day.ToString(),
				FontSize = 10.0,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			if (secBrush != null) gregLbl.Foreground = secBrush;
			stackPanel.Children.Add(gregLbl);
			stackPanel.Children.Add(new Ellipse
			{
				Width = 6.0,
				Height = 6.0,
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0),
				HorizontalAlignment = HorizontalAlignment.Center,
				Fill = (flag2 ? accentBrush : transparentBrush)
			});

			Button cellBtn = new Button
			{
				Content = stackPanel,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch,
				HorizontalContentAlignment = HorizontalAlignment.Center,
				VerticalContentAlignment = VerticalAlignment.Center,
				CornerRadius = new CornerRadius(4.0),
				Padding = new Thickness(0.0, 3.0, 0.0, 2.0),
				MinHeight = 52.0,
				MinWidth = 0.0,
				BorderThickness = new Thickness(flag ? 1.5 : 0.0)
			};
			if (flag)
			{
				cellBtn.Background = todayBg;
				cellBtn.BorderBrush = accentBrush;
			}
			else if (ctrlBrush != null)
			{
				cellBtn.Background = ctrlBrush;
			}
			cellBtn.Click += delegate { ShowDayPreview(dateTime3, hDay); };
			Grid.SetColumn(cellBtn, num3 % 7);
			Grid.SetRow(cellBtn, 1 + num3 / 7);
			_grid.Children.Add(cellBtn);
		}

		_list.Children.Clear();
		bool flag3 = false;
		for (int m = 1; m <= daysInMonth; m++)
		{
			List<string> list = HijriUtil.Events(_m, m);
			DateTime dateTime4 = dateTime.AddDays(m - 1);
			foreach (string item in list)
			{
				flag3 = true;
				Grid grid = new Grid
				{
					ColumnSpacing = 10.0,
					FlowDirection = L.Flow
				};
				grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4.0) });
				grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56.0) });
				grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
				Border border2 = new Border
				{
					Background = accentBrush,
					CornerRadius = new CornerRadius(2.0)
				};
				StackPanel stackPanel2 = new StackPanel();
				stackPanel2.Children.Add(new TextBlock
				{
					Text = dateTime4.Day.ToString(),
					FontSize = 18.0,
					HorizontalAlignment = HorizontalAlignment.Center
				});
				TextBlock dayLbl = new TextBlock
				{
					Text = HijriUtil.Days[(int)dateTime4.DayOfWeek],
					FontSize = 11.0,
					HorizontalAlignment = HorizontalAlignment.Center
				};
				if (secBrush != null) dayLbl.Foreground = secBrush;
				stackPanel2.Children.Add(dayLbl);
				StackPanel stackPanel3 = new StackPanel { Spacing = 1.0 };
				stackPanel3.Children.Add(new TextBlock
				{
					Text = item,
					FontSize = 14.0,
					TextWrapping = TextWrapping.Wrap
				});
				TextBlock hijriLbl = new TextBlock
				{
					Text = m + " " + HijriUtil.HMonths[_m - 1],
					FontSize = 12.0
				};
				if (secBrush != null) hijriLbl.Foreground = secBrush;
				stackPanel3.Children.Add(hijriLbl);
				Grid.SetColumn(border2, 0);
				Grid.SetColumn(stackPanel2, 1);
				Grid.SetColumn(stackPanel3, 2);
				grid.Children.Add(border2);
				grid.Children.Add(stackPanel2);
				grid.Children.Add(stackPanel3);
				_list.Children.Add(grid);
			}
		}
		if (!flag3)
		{
			TextBlock emptyLbl = new TextBlock
			{
				Text = L.T("لا توجد مناسبات في هذا الشهر"),
				FontSize = 13.0
			};
			if (secBrush != null) emptyLbl.Foreground = secBrush;
			_list.Children.Add(emptyLbl);
		}
	}
}
