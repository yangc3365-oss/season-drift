using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SeasonDrift
{
    public class SettingsWindow : Window
    {
        private readonly SnowConfig _config;
        private readonly Action _onLiveChanged;
        private readonly Func<string> _onSaveClicked; // returns null on success, or error message
        private readonly Action _onResetClicked;
        private bool _suppressEvents = false;

        private static readonly SolidColorBrush SuccessBrush = FreezeBrush(Color.FromRgb(118, 214, 156));
        private static readonly SolidColorBrush ErrorBrush = FreezeBrush(Color.FromRgb(245, 118, 118));
        private static readonly SolidColorBrush InfoBrush = FreezeBrush(Color.FromRgb(145, 185, 240));

        private ComboBox _cbTheme;
        private ComboBox _cbTargetMode;
        private ComboBox _cbClearMode;
        private Slider _slCount;
        private Slider _slSpeed;
        private Slider _slWind;
        private Slider _slAccum;
        private Slider _slOffset;
        private Slider _slSweep;
        private CheckBox _chkGust;
        private CheckBox _chkWake;
        private CheckBox _chkSnowman;
        private CheckBox _chkIcicle;
        private CheckBox _chkFullscreenPause;

        private TextBlock _lblCount;
        private TextBlock _lblSpeed;
        private TextBlock _lblWind;
        private TextBlock _lblAccum;
        private TextBlock _lblOffset;
        private TextBlock _lblSweep;
        private TextBlock _lblStatus;

        public SettingsWindow(SnowConfig config, Action onLiveChanged, Func<string> onSaveClicked, Action onResetClicked, string initialNotice = null)
        {
            _config = config;
            _onLiveChanged = onLiveChanged;
            _onSaveClicked = onSaveClicked;
            _onResetClicked = onResetClicked;

            Title = "SeasonDrift 设置";
            Width = 380;
            Height = 620;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            Background = new SolidColorBrush(Color.FromRgb(18, 22, 31));
            Foreground = new SolidColorBrush(Color.FromRgb(230, 238, 248));
            FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");

            BuildUi();
            SyncFromConfig();

            if (!string.IsNullOrEmpty(initialNotice))
            {
                SetStatus(initialNotice, ErrorBrush);
            }
        }

        private static SolidColorBrush FreezeBrush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private void SetStatus(string text, SolidColorBrush brush)
        {
            _lblStatus.Foreground = brush;
            _lblStatus.Text = text;
        }

        private void BuildUi()
        {
            var outer = new DockPanel { Margin = new Thickness(16, 14, 16, 14) };

            var header = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            header.Children.Add(new TextBlock
            {
                Text = "❄️ SeasonDrift",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(240, 247, 255))
            });
            header.Children.Add(new TextBlock
            {
                Text = "拖动滑块可实时预览，点击保存写入 config.json",
                FontSize = 11.5,
                Margin = new Thickness(0, 3, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(145, 160, 180))
            });
            DockPanel.SetDock(header, Dock.Top);
            outer.Children.Add(header);

            var footer = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            _lblStatus = new TextBlock
            {
                Text = "",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = SuccessBrush,
                Margin = new Thickness(0, 0, 0, 6)
            };
            footer.Children.Add(_lblStatus);

            var btnRow = new Grid();
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            btnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var btnSave = CreateButton("保存配置", Color.FromRgb(42, 118, 206), Colors.White);
            btnSave.Click += (s, e) =>
            {
                string err = _onSaveClicked != null ? _onSaveClicked() : null;
                if (string.IsNullOrEmpty(err))
                {
                    SetStatus("✓ 已保存到 config.json", SuccessBrush);
                }
                else
                {
                    SetStatus("✗ 保存失败：" + err, ErrorBrush);
                }
            };
            Grid.SetColumn(btnSave, 0);

            var btnReset = CreateButton("恢复默认", Color.FromRgb(42, 50, 66), Color.FromRgb(220, 230, 242));
            btnReset.Click += (s, e) =>
            {
                if (_onResetClicked != null) _onResetClicked();
                SyncFromConfig();
                SetStatus("↺ 已恢复默认参数（点击保存可持久化）", InfoBrush);
            };
            Grid.SetColumn(btnReset, 2);

            var btnClose = CreateButton("关闭", Color.FromRgb(34, 40, 52), Color.FromRgb(200, 212, 228));
            btnClose.Click += (s, e) => Close();
            Grid.SetColumn(btnClose, 4);

            btnRow.Children.Add(btnSave);
            btnRow.Children.Add(btnReset);
            btnRow.Children.Add(btnClose);
            footer.Children.Add(btnRow);
            DockPanel.SetDock(footer, Dock.Bottom);
            outer.Children.Add(footer);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            var body = new StackPanel();

            _cbTheme = CreateComboBox();
            _cbTheme.Items.Add(new ComboBoxItem { Content = "❄️ 冬日细雪 (Winter)", Tag = "winter" });
            _cbTheme.Items.Add(new ComboBoxItem { Content = "🌸 春日樱花 (Spring)", Tag = "spring" });
            _cbTheme.Items.Add(new ComboBoxItem { Content = "✨ 夏夜萤火虫 (Summer)", Tag = "summer" });
            _cbTheme.Items.Add(new ComboBoxItem { Content = "🍂 秋日枫叶 (Autumn)", Tag = "autumn" });
            _cbTheme.SelectionChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                var item = _cbTheme.SelectedItem as ComboBoxItem;
                if (item != null && item.Tag is string)
                {
                    _config.theme = (string)item.Tag;
                    NotifyLive();
                }
            };
            body.Children.Add(CreateLabel("氛围主题（四季粒子）"));
            body.Children.Add(_cbTheme);

            _cbTargetMode = CreateComboBox();
            _cbTargetMode.Items.Add(new ComboBoxItem { Content = "仅限当前窗口（自动跟随任意活动窗口）", Tag = "active" });
            _cbTargetMode.Items.Add(new ComboBoxItem { Content = "全屏工作区（覆盖整个屏幕）", Tag = "fullscreen" });
            _cbTargetMode.SelectionChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                var item = _cbTargetMode.SelectedItem as ComboBoxItem;
                if (item != null && item.Tag is string)
                {
                    _config.targetMode = (string)item.Tag;
                    NotifyLive();
                }
            };
            body.Children.Add(CreateLabel("跟随模式"));
            body.Children.Add(_cbTargetMode);

            body.Children.Add(CreateSliderRow("粒子数量", 15, 220, 1, out _slCount, out _lblCount, v =>
            {
                _config.snowflakeCount = (int)Math.Round(v);
                _lblCount.Text = _config.snowflakeCount.ToString();
            }));

            body.Children.Add(CreateSliderRow("飘落速度倍率", 0.2, 2.5, 0.05, out _slSpeed, out _lblSpeed, v =>
            {
                _config.snowSpeedScale = Math.Round(v, 2);
                _lblSpeed.Text = _config.snowSpeedScale.ToString("0.00") + "x";
            }));

            body.Children.Add(CreateSliderRow("水平风力", -1.5, 1.5, 0.05, out _slWind, out _lblWind, v =>
            {
                _config.windStrength = Math.Round(v, 2);
                _lblWind.Text = _config.windStrength.ToString("0.00");
            }));

            body.Children.Add(CreateSliderRow("底部雪面偏移 (对齐底栏/输入框)", 0, 180, 1, out _slOffset, out _lblOffset, v =>
            {
                _config.ridgeBottomOffset = Math.Round(v, 0);
                _lblOffset.Text = _config.ridgeBottomOffset.ToString("0") + " px";
            }));

            body.Children.Add(CreateSliderRow("积雪速率 (px/分钟)", 0, 90, 1, out _slAccum, out _lblAccum, v =>
            {
                _config.snowAccumulationPerMinute = Math.Round(v, 0);
                _lblAccum.Text = _config.snowAccumulationPerMinute.ToString("0");
            }));

            body.Children.Add(CreateSliderRow("扫雪扬起强度", 0.2, 2.2, 0.1, out _slSweep, out _lblSweep, v =>
            {
                _config.sweepParticleScale = Math.Round(v, 1);
                _lblSweep.Text = _config.sweepParticleScale.ToString("0.0") + "x";
            }));

            _cbClearMode = CreateComboBox();
            _cbClearMode.Items.Add(new ComboBoxItem { Content = "手动扫雪（点击右侧边框铲雪图标）", Tag = "manual" });
            _cbClearMode.Items.Add(new ComboBoxItem { Content = "自动扫雪（积深后自动清扫归零）", Tag = "auto" });
            _cbClearMode.SelectionChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                var item = _cbClearMode.SelectedItem as ComboBoxItem;
                if (item != null && item.Tag is string)
                {
                    _config.snowClearMode = (string)item.Tag;
                    NotifyLive();
                }
            };
            body.Children.Add(CreateLabel("扫雪模式"));
            body.Children.Add(_cbClearMode);

            _chkGust = CreateCheckBox("开启自然阵风（每隔十几秒轻吹微风）");
            _chkGust.Checked += (s, e) => { if (!_suppressEvents) { _config.gustEnabled = true; NotifyLive(); } };
            _chkGust.Unchecked += (s, e) => { if (!_suppressEvents) { _config.gustEnabled = false; NotifyLive(); } };
            body.Children.Add(_chkGust);

            _chkWake = CreateCheckBox("开启光标空气扰动（轻推周围粒子）");
            _chkWake.Checked += (s, e) => { if (!_suppressEvents) { _config.cursorWakeStrength = 1.0; NotifyLive(); } };
            _chkWake.Unchecked += (s, e) => { if (!_suppressEvents) { _config.cursorWakeStrength = 0.0; NotifyLive(); } };
            body.Children.Add(_chkWake);

            _chkSnowman = CreateCheckBox("角落极简小雪人彩蛋（轻落雪球/双击雪面）");
            _chkSnowman.Checked += (s, e) => { if (!_suppressEvents) { _config.snowmanEasterEggEnabled = true; NotifyLive(); } };
            _chkSnowman.Unchecked += (s, e) => { if (!_suppressEvents) { _config.snowmanEasterEggEnabled = false; NotifyLive(); } };
            body.Children.Add(_chkSnowman);

            _chkIcicle = CreateCheckBox("顶部小冰锥 + 雪球打靶彩蛋（冬日主题）");
            _chkIcicle.Checked += (s, e) => { if (!_suppressEvents) { _config.icicleTargetEnabled = true; NotifyLive(); } };
            _chkIcicle.Unchecked += (s, e) => { if (!_suppressEvents) { _config.icicleTargetEnabled = false; NotifyLive(); } };
            body.Children.Add(_chkIcicle);

            _chkFullscreenPause = CreateCheckBox("全屏视频/游戏自动休眠（免打扰）");
            _chkFullscreenPause.Checked += (s, e) => { if (!_suppressEvents) { _config.pauseOnFullscreenApp = true; NotifyLive(); } };
            _chkFullscreenPause.Unchecked += (s, e) => { if (!_suppressEvents) { _config.pauseOnFullscreenApp = false; NotifyLive(); } };
            body.Children.Add(_chkFullscreenPause);

            scroll.Content = body;
            outer.Children.Add(scroll);
            Content = outer;
        }

        public void SyncFromConfig()
        {
            _suppressEvents = true;
            try
            {
                SelectByTag(_cbTheme, _config.theme);
                SelectByTag(_cbTargetMode, _config.targetMode);
                SelectByTag(_cbClearMode, _config.snowClearMode);

                _slCount.Value = _config.snowflakeCount;
                _lblCount.Text = _config.snowflakeCount.ToString();

                _slSpeed.Value = _config.snowSpeedScale;
                _lblSpeed.Text = _config.snowSpeedScale.ToString("0.00") + "x";

                _slWind.Value = _config.windStrength;
                _lblWind.Text = _config.windStrength.ToString("0.00");

                _slOffset.Value = _config.ridgeBottomOffset;
                _lblOffset.Text = _config.ridgeBottomOffset.ToString("0") + " px";

                _slAccum.Value = _config.snowAccumulationPerMinute;
                _lblAccum.Text = _config.snowAccumulationPerMinute.ToString("0");

                _slSweep.Value = _config.sweepParticleScale;
                _lblSweep.Text = _config.sweepParticleScale.ToString("0.0") + "x";

                _chkGust.IsChecked = _config.gustEnabled;
                _chkWake.IsChecked = _config.cursorWakeStrength > 0.01;
                _chkSnowman.IsChecked = _config.snowmanEasterEggEnabled;
                _chkIcicle.IsChecked = _config.icicleTargetEnabled;
                _chkFullscreenPause.IsChecked = _config.pauseOnFullscreenApp;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void NotifyLive()
        {
            _lblStatus.Text = "";
            if (_onLiveChanged != null) _onLiveChanged();
        }

        private static ComboBox CreateComboBox()
        {
            return new ComboBox
            {
                Height = 28,
                Margin = new Thickness(0, 4, 0, 9),
                Background = new SolidColorBrush(Color.FromRgb(28, 35, 48)),
                Foreground = new SolidColorBrush(Color.FromRgb(22, 26, 34))
            };
        }

        private static void SelectByTag(ComboBox cb, string tag)
        {
            foreach (var obj in cb.Items)
            {
                var item = obj as ComboBoxItem;
                if (item != null && string.Equals(item.Tag as string, tag, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedItem = item;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private TextBlock CreateLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(196, 210, 228))
            };
        }

        private UIElement CreateSliderRow(string title, double min, double max, double step,
            out Slider slider, out TextBlock valueLabel, Action<double> onChanged)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            var top = new DockPanel();
            var lblVal = new TextBlock
            {
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(126, 186, 255)),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(lblVal, Dock.Right);
            top.Children.Add(lblVal);
            top.Children.Add(CreateLabel(title));

            var sl = new Slider
            {
                Minimum = min,
                Maximum = max,
                SmallChange = step,
                TickFrequency = step,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 3, 0, 0)
            };
            sl.ValueChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                onChanged(e.NewValue);
                NotifyLive();
            };

            panel.Children.Add(top);
            panel.Children.Add(sl);

            slider = sl;
            valueLabel = lblVal;
            return panel;
        }

        private CheckBox CreateCheckBox(string text)
        {
            return new CheckBox
            {
                Content = text,
                Margin = new Thickness(0, 3, 0, 4),
                FontSize = 11.8,
                Foreground = new SolidColorBrush(Color.FromRgb(208, 220, 236))
            };
        }

        private Button CreateButton(string text, Color bg, Color fg)
        {
            return new Button
            {
                Content = text,
                Height = 30,
                Background = new SolidColorBrush(bg),
                Foreground = new SolidColorBrush(fg),
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                FontSize = 12
            };
        }
    }
}
