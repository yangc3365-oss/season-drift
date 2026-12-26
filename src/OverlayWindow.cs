using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media;

namespace SeasonDrift
{
    public class SnowCanvas : FrameworkElement
    {
        private readonly SnowEngine _engine;

        public SnowCanvas(SnowEngine engine)
        {
            _engine = engine;
            IsHitTestVisible = true;
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            var pt = hitTestParameters.HitPoint;
            if (_engine.IsGathering || _engine.IsPointInSnowInteractionZone(pt.X, pt.Y))
            {
                return new PointHitTestResult(this, pt);
            }
            return null;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            _engine.Render(drawingContext);
        }
    }

    public class OverlayWindow : Window
    {
        private const int HotkeyToggleSnow = 9001;
        private const int HotkeyToggleInteract = 9002;
        private const int HotkeyClearSnow = 9003;

        private readonly string _baseDir;
        private readonly string _configPath;
        private readonly bool _smokeTestMode;
        private int _smokeFrames = 0;

        private SnowConfig _config;
        private string _lastConfigWarning;
        private readonly SnowEngine _engine;
        private readonly SnowCanvas _canvas;

        private IntPtr _hwnd = IntPtr.Zero;
        private HwndSource _hwndSource;
        private bool _isClickThrough = true;
        private bool _isOverlayActive = false;

        private SettingsWindow _settingsWindow;
        private IntPtr _settingsHwnd = IntPtr.Zero;
        private IntPtr _lastValidActiveHwnd = IntPtr.Zero;

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double _lastFrameSeconds = 0.0;

        // Tray icon & menu items
        private NotifyIcon _trayIcon;
        private IntPtr _currentIconHandle = IntPtr.Zero;
        private string _currentIconTheme = "";
        private ToolStripMenuItem _miSnow;
        private ToolStripMenuItem _miInteract;
        private ToolStripMenuItem _miThemeWinter;
        private ToolStripMenuItem _miThemeSpring;
        private ToolStripMenuItem _miThemeSummer;
        private ToolStripMenuItem _miThemeAutumn;
        private ToolStripMenuItem _miClearManual;
        private ToolStripMenuItem _miClearAuto;
        private ToolStripMenuItem _miModeActive;
        private ToolStripMenuItem _miModeFull;
        private ToolStripMenuItem _miFullscreenPause;

        public OverlayWindow(string baseDir, bool smokeTestMode = false)
        {
            _baseDir = baseDir;
            _smokeTestMode = smokeTestMode;
            _configPath = Path.Combine(_baseDir, "config.json");
            _config = SnowConfig.Load(_configPath, out _lastConfigWarning);
            _engine = new SnowEngine(_config);
            _canvas = new SnowCanvas(_engine);

            Title = "SeasonDriftOverlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            Left = 0;
            Top = 0;
            Width = _smokeTestMode ? 640 : 100;
            Height = _smokeTestMode ? 360 : 100;

            Content = _canvas;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closed += OnClosed;

            SetupTrayIcon();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(_hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
            }

            ApplyWindowStyles(clickThrough: true);

            if (!_smokeTestMode)
            {
                RegisterHotkeySafe(HotkeyToggleSnow, Keys.S, "Ctrl+Shift+S");
                RegisterHotkeySafe(HotkeyToggleInteract, Keys.I, "Ctrl+Shift+I");
                RegisterHotkeySafe(HotkeyClearSnow, Keys.C, "Ctrl+Shift+C");
            }
        }

        private void RegisterHotkeySafe(int id, Keys key, string label)
        {
            bool ok = NativeMethods.RegisterHotKey(_hwnd, id,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
                (uint)key);
            if (!ok)
            {
                AppLogger.Warn("Global hotkey already in use or failed to register: " + label);
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _lastFrameSeconds = _clock.Elapsed.TotalSeconds;
            if (_smokeTestMode)
            {
                _engine.Resize(Width, Height);
            }
            else if (!string.IsNullOrEmpty(_lastConfigWarning))
            {
                NotifyTrayWarning("SeasonDrift 配置提示", _lastConfigWarning);
            }
            CompositionTarget.Rendering += OnRenderTick;
        }

        private void OnClosed(object sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnRenderTick;
            if (_settingsWindow != null)
            {
                try { _settingsWindow.Close(); } catch (Exception ex) { AppLogger.Error("Closing settings window failed", ex); }
                _settingsWindow = null;
            }
            if (_hwnd != IntPtr.Zero && !_smokeTestMode)
            {
                NativeMethods.UnregisterHotKey(_hwnd, HotkeyToggleSnow);
                NativeMethods.UnregisterHotKey(_hwnd, HotkeyToggleInteract);
                NativeMethods.UnregisterHotKey(_hwnd, HotkeyClearSnow);
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            if (_currentIconHandle != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(_currentIconHandle);
                _currentIconHandle = IntPtr.Zero;
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HotkeyToggleSnow)
                {
                    ToggleSnow();
                    handled = true;
                }
                else if (id == HotkeyToggleInteract)
                {
                    ToggleInteraction();
                    handled = true;
                }
                else if (id == HotkeyClearSnow)
                {
                    _engine.TriggerClearSnow();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void ApplyWindowStyles(bool clickThrough)
        {
            if (_hwnd == IntPtr.Zero) return;
            long style = NativeMethods.GetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE);
            style |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            if (clickThrough)
                style |= NativeMethods.WS_EX_TRANSPARENT;
            else
                style &= ~NativeMethods.WS_EX_TRANSPARENT;

            NativeMethods.SetWindowLongPtr(_hwnd, NativeMethods.GWL_EXSTYLE, style);
            _isClickThrough = clickThrough;
        }

        private void GetDpiScale(out double scaleX, out double scaleY)
        {
            scaleX = 1.0;
            scaleY = 1.0;
            var src = PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                var m = src.CompositionTarget.TransformFromDevice;
                scaleX = m.M11;
                scaleY = m.M22;
            }
        }

        private void OnRenderTick(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double dt = now - _lastFrameSeconds;
            _lastFrameSeconds = now;
            if (dt <= 0) return;
            if (dt > 0.05) dt = 0.05;

            if (_smokeTestMode)
            {
                RunSmokeFrame(dt);
                return;
            }

            NativeMethods.RECT targetRect;
            bool shouldShow = TryGetTargetBounds(out targetRect);

            if (!shouldShow)
            {
                if (_isOverlayActive)
                {
                    _isOverlayActive = false;
                    Opacity = 0.0;
                    if (!_isClickThrough) ApplyWindowStyles(true);
                }
                return;
            }

            if (!_isOverlayActive)
            {
                _isOverlayActive = true;
                Opacity = 1.0;
            }

            double scaleX, scaleY;
            GetDpiScale(out scaleX, out scaleY);

            double dipLeft = targetRect.Left * scaleX;
            double dipTop = targetRect.Top * scaleY;
            double dipWidth = targetRect.Width * scaleX;
            double dipHeight = targetRect.Height * scaleY;

            if (Math.Abs(Left - dipLeft) > 0.5 || Math.Abs(Top - dipTop) > 0.5 ||
                Math.Abs(Width - dipWidth) > 0.5 || Math.Abs(Height - dipHeight) > 0.5)
            {
                Left = dipLeft;
                Top = dipTop;
                Width = dipWidth;
                Height = dipHeight;
                _engine.Resize(dipWidth, dipHeight);
            }

            NativeMethods.POINT cursorPx;
            if (NativeMethods.GetCursorPos(out cursorPx))
            {
                double localX = (cursorPx.X - targetRect.Left) * scaleX;
                double localY = (cursorPx.Y - targetRect.Top) * scaleY;
                bool inside = localX >= 0 && localX <= dipWidth && localY >= 0 && localY <= dipHeight;
                bool cursorOverSettings = IsCursorOverSettingsWindow(cursorPx);

                bool inInteractiveZone = inside && !cursorOverSettings && _config.interactionEnabled && _engine.IsPointInSnowInteractionZone(localX, localY);
                bool needCapture = _config.interactionEnabled && !cursorOverSettings && (inInteractiveZone || _engine.IsGathering);
                if (needCapture && _isClickThrough)
                {
                    ApplyWindowStyles(false);
                }
                else if (!needCapture && !_isClickThrough)
                {
                    ApplyWindowStyles(true);
                }

                bool leftDown = !cursorOverSettings && NativeMethods.IsKeyDown(NativeMethods.VK_LBUTTON);
                _engine.HandlePointerInput(localX, localY, inside && !cursorOverSettings, leftDown, dt);
            }

            _engine.Step(dt);
            _canvas.InvalidateVisual();
        }

        private void RunSmokeFrame(double dt)
        {
            // Exercise all 4 seasonal themes, icons, sweep & render pipeline on real WPF window
            string[] themes = { "winter", "spring", "summer", "autumn" };
            if (_smokeFrames % 3 == 0 && _smokeFrames / 3 < themes.Length)
            {
                string t = themes[_smokeFrames / 3];
                _config.theme = t;
                _engine.UpdateConfig(_config, preservePositions: false);
                UpdateTrayIconForTheme(t);
            }
            if (_smokeFrames == 2)
            {
                _engine.TriggerClearSnow();
            }

            _engine.Step(dt);
            _canvas.InvalidateVisual();
            _smokeFrames++;

            if (_smokeFrames >= 14)
            {
                Close();
            }
        }

        private bool IsCursorOverSettingsWindow(NativeMethods.POINT pt)
        {
            if (_settingsHwnd == IntPtr.Zero || _settingsWindow == null || !_settingsWindow.IsVisible)
                return false;
            NativeMethods.RECT sr;
            if (NativeMethods.GetWindowRect(_settingsHwnd, out sr))
            {
                return pt.X >= sr.Left && pt.X <= sr.Right && pt.Y >= sr.Top && pt.Y <= sr.Bottom;
            }
            return false;
        }

        private bool TryGetTargetBounds(out NativeMethods.RECT rect)
        {
            rect = new NativeMethods.RECT();

            if (string.Equals(_config.targetMode, "fullscreen", StringComparison.OrdinalIgnoreCase))
            {
                if (_config.pauseOnFullscreenApp && IsFullscreenAppRunning())
                {
                    return false;
                }

                var wa = Screen.PrimaryScreen.WorkingArea;
                rect.Left = wa.Left;
                rect.Top = wa.Top;
                rect.Right = wa.Right;
                rect.Bottom = wa.Bottom;
                return true;
            }

            IntPtr fg = NativeMethods.GetForegroundWindow();
            IntPtr target = IntPtr.Zero;

            if (fg != IntPtr.Zero && fg != _hwnd && fg != _settingsHwnd)
            {
                if (IsTrackableAppWindow(fg))
                {
                    if (_config.pauseOnFullscreenApp && IsWindowFullscreen(fg))
                    {
                        return false;
                    }
                    _lastValidActiveHwnd = fg;
                    target = fg;
                }
                else
                {
                    return false;
                }
            }
            else if (fg == _settingsHwnd || fg == _hwnd)
            {
                if (_lastValidActiveHwnd != IntPtr.Zero &&
                    NativeMethods.IsWindowVisible(_lastValidActiveHwnd) &&
                    !NativeMethods.IsIconic(_lastValidActiveHwnd))
                {
                    target = _lastValidActiveHwnd;
                }
            }

            if (target == IntPtr.Zero) return false;
            return NativeMethods.TryGetVisibleWindowBounds(target, out rect);
        }

        private bool IsTrackableAppWindow(IntPtr hWnd)
        {
            if (!NativeMethods.IsWindowVisible(hWnd)) return false;
            if (NativeMethods.IsIconic(hWnd)) return false;
            if (NativeMethods.IsWindowCloaked(hWnd)) return false;

            string cls = NativeMethods.GetWindowClassName(hWnd);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" ||
                cls == "Shell_SecondaryTrayWnd" || cls == "NotifyIconOverflowWindow" ||
                cls == "Windows.UI.Core.CoreWindow" || cls == "#32768")
            {
                return false;
            }

            NativeMethods.RECT r;
            if (!NativeMethods.TryGetVisibleWindowBounds(hWnd, out r)) return false;
            return r.Width >= 260 && r.Height >= 180;
        }

        private bool IsFullscreenAppRunning()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == _hwnd || fg == _settingsHwnd) return false;
            if (!NativeMethods.IsWindowVisible(fg) || NativeMethods.IsIconic(fg)) return false;

            string cls = NativeMethods.GetWindowClassName(fg);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                return false;

            return IsWindowFullscreen(fg);
        }

        private static bool IsWindowFullscreen(IntPtr hWnd)
        {
            NativeMethods.RECT r;
            if (!NativeMethods.GetWindowRect(hWnd, out r)) return false;
            var scr = Screen.FromHandle(hWnd);
            var b = scr.Bounds;
            return r.Left <= b.Left + 2 && r.Top <= b.Top + 2 &&
                   r.Right >= b.Right - 2 && r.Bottom >= b.Bottom - 2;
        }

        private void OpenSettingsWindow()
        {
            if (_settingsWindow != null && _settingsWindow.IsVisible)
            {
                _settingsWindow.SyncFromConfig();
                _settingsWindow.Activate();
                return;
            }

            _settingsWindow = new SettingsWindow(
                _config,
                onLiveChanged: () =>
                {
                    _engine.UpdateConfig(_config, preservePositions: true);
                    UpdateTrayIconForTheme(_config.theme);
                    SyncMenuLabels();
                },
                onSaveClicked: () =>
                {
                    string err;
                    if (_config.TrySave(_configPath, out err))
                    {
                        _lastConfigWarning = null;
                        SyncMenuLabels();
                        return null;
                    }
                    return err ?? "未知写入错误";
                },
                onResetClicked: () =>
                {
                    var def = new SnowConfig();
                    _config.theme = def.theme;
                    _config.targetMode = def.targetMode;
                    _config.snowflakeCount = def.snowflakeCount;
                    _config.snowSpeedScale = def.snowSpeedScale;
                    _config.windStrength = def.windStrength;
                    _config.ridgeBottomOffset = def.ridgeBottomOffset;
                    _config.snowAccumulationPerMinute = def.snowAccumulationPerMinute;
                    _config.sweepParticleScale = def.sweepParticleScale;
                    _config.snowClearMode = def.snowClearMode;
                    _config.gustEnabled = def.gustEnabled;
                    _config.cursorWakeStrength = def.cursorWakeStrength;
                    _config.pauseOnFullscreenApp = def.pauseOnFullscreenApp;
                    _config.snowmanEasterEggEnabled = def.snowmanEasterEggEnabled;
                    _config.icicleTargetEnabled = def.icicleTargetEnabled;
                    _engine.UpdateConfig(_config, preservePositions: false);
                    UpdateTrayIconForTheme(_config.theme);
                    SyncMenuLabels();
                },
                initialNotice: _lastConfigWarning);

            _settingsWindow.SourceInitialized += (s, e) =>
            {
                _settingsHwnd = new WindowInteropHelper(_settingsWindow).Handle;
            };
            _settingsWindow.Closed += (s, e) =>
            {
                _settingsHwnd = IntPtr.Zero;
                _settingsWindow = null;
            };
            _settingsWindow.Show();
            _settingsWindow.Activate();
        }

        private void NotifyTrayWarning(string title, string text)
        {
            if (_trayIcon == null || _smokeTestMode) return;
            try
            {
                _trayIcon.ShowBalloonTip(4000, title, text, ToolTipIcon.Warning);
            }
            catch (Exception ex)
            {
                AppLogger.Error("ShowBalloonTip failed", ex);
            }
        }

        private void SetupTrayIcon()
        {
            var menu = new ContextMenuStrip();

            var miSettings = new ToolStripMenuItem("设置面板... (实时调节)", null, (s, e) => OpenSettingsWindow());
            _miSnow = new ToolStripMenuItem("暂停粒子 (Ctrl+Shift+S)", null, (s, e) => ToggleSnow());
            _miInteract = new ToolStripMenuItem("关闭鼠标交互 (Ctrl+Shift+I)", null, (s, e) => ToggleInteraction());
            var miClearNow = new ToolStripMenuItem("立即扫雪 (Ctrl+Shift+C)", null, (s, e) => _engine.TriggerClearSnow());

            var miThemeMenu = new ToolStripMenuItem("氛围主题（四季粒子）");
            _miThemeWinter = new ToolStripMenuItem("❄️ 冬日细雪", null, (s, e) => SetTheme("winter"));
            _miThemeSpring = new ToolStripMenuItem("🌸 春日樱花", null, (s, e) => SetTheme("spring"));
            _miThemeSummer = new ToolStripMenuItem("✨ 夏夜萤火虫", null, (s, e) => SetTheme("summer"));
            _miThemeAutumn = new ToolStripMenuItem("🍂 秋日枫叶", null, (s, e) => SetTheme("autumn"));
            miThemeMenu.DropDownItems.Add(_miThemeWinter);
            miThemeMenu.DropDownItems.Add(_miThemeSpring);
            miThemeMenu.DropDownItems.Add(_miThemeSummer);
            miThemeMenu.DropDownItems.Add(_miThemeAutumn);

            _miClearManual = new ToolStripMenuItem("扫雪模式：手动（点击边框铲雪图标）", null, (s, e) => SetClearMode("manual"));
            _miClearAuto = new ToolStripMenuItem("扫雪模式：自动（积深后自动清扫）", null, (s, e) => SetClearMode("auto"));

            _miModeActive = new ToolStripMenuItem("跟随模式：仅限当前窗口", null, (s, e) => SetTargetMode("active"));
            _miModeFull = new ToolStripMenuItem("跟随模式：全屏工作区", null, (s, e) => SetTargetMode("fullscreen"));
            _miFullscreenPause = new ToolStripMenuItem("全屏应用自动休眠（免打扰）", null, (s, e) => ToggleFullscreenPause());

            var miReload = new ToolStripMenuItem("重新加载 config.json", null, (s, e) => ReloadConfig());
            var miOpenDir = new ToolStripMenuItem("打开配置目录", null, (s, e) =>
            {
                try
                {
                    Process.Start("explorer.exe", _baseDir);
                }
                catch (Exception ex)
                {
                    AppLogger.Error("Failed to open config directory: " + _baseDir, ex);
                    NotifyTrayWarning("无法打开配置目录", ex.Message);
                }
            });
            var miExit = new ToolStripMenuItem("退出", null, (s, e) => Close());

            menu.Items.Add(miSettings);
            menu.Items.Add(miThemeMenu);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miSnow);
            menu.Items.Add(_miInteract);
            menu.Items.Add(miClearNow);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miClearManual);
            menu.Items.Add(_miClearAuto);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miModeActive);
            menu.Items.Add(_miModeFull);
            menu.Items.Add(_miFullscreenPause);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miReload);
            menu.Items.Add(miOpenDir);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _trayIcon = new NotifyIcon
            {
                Text = "SeasonDrift v1.3.2",
                ContextMenuStrip = menu,
                Visible = !_smokeTestMode
            };
            _trayIcon.DoubleClick += (s, e) => OpenSettingsWindow();

            UpdateTrayIconForTheme(_config.theme);
            SyncMenuLabels();
        }

        private void UpdateTrayIconForTheme(string theme)
        {
            string norm = string.IsNullOrWhiteSpace(theme) ? "winter" : theme.Trim().ToLowerInvariant();
            if (_trayIcon == null || _currentIconTheme == norm) return;
            _currentIconTheme = norm;

            IntPtr newHandle;
            var newIcon = CreateSeasonIcon(norm, out newHandle);
            var oldHandle = _currentIconHandle;
            _currentIconHandle = newHandle;

            _trayIcon.Icon = newIcon;
            if (oldHandle != IntPtr.Zero)
            {
                NativeMethods.DestroyIcon(oldHandle);
            }
        }

        private void SyncMenuLabels()
        {
            if (_miSnow != null)
                _miSnow.Text = _config.snowEnabled ? "暂停粒子 (Ctrl+Shift+S)" : "继续粒子 (Ctrl+Shift+S)";
            if (_miInteract != null)
                _miInteract.Text = _config.interactionEnabled ? "关闭鼠标交互 (Ctrl+Shift+I)" : "开启鼠标交互 (Ctrl+Shift+I)";

            string t = (_config.theme ?? "winter").ToLowerInvariant();
            if (_miThemeWinter != null) _miThemeWinter.Checked = (t == "winter");
            if (_miThemeSpring != null) _miThemeSpring.Checked = (t == "spring");
            if (_miThemeSummer != null) _miThemeSummer.Checked = (t == "summer");
            if (_miThemeAutumn != null) _miThemeAutumn.Checked = (t == "autumn");

            bool isAutoClear = string.Equals(_config.snowClearMode, "auto", StringComparison.OrdinalIgnoreCase);
            if (_miClearManual != null) _miClearManual.Checked = !isAutoClear;
            if (_miClearAuto != null) _miClearAuto.Checked = isAutoClear;

            bool isFull = string.Equals(_config.targetMode, "fullscreen", StringComparison.OrdinalIgnoreCase);
            if (_miModeActive != null) _miModeActive.Checked = !isFull;
            if (_miModeFull != null) _miModeFull.Checked = isFull;

            if (_miFullscreenPause != null) _miFullscreenPause.Checked = _config.pauseOnFullscreenApp;

            if (_settingsWindow != null && _settingsWindow.IsVisible)
            {
                _settingsWindow.SyncFromConfig();
            }
        }

        private void SetTheme(string theme)
        {
            _config.theme = theme;
            _engine.UpdateConfig(_config, preservePositions: false);
            UpdateTrayIconForTheme(_config.theme);
            SyncMenuLabels();
        }

        private void ToggleSnow()
        {
            _config.snowEnabled = !_config.snowEnabled;
            SyncMenuLabels();
        }

        private void ToggleInteraction()
        {
            _config.interactionEnabled = !_config.interactionEnabled;
            if (!_config.interactionEnabled && !_isClickThrough)
            {
                ApplyWindowStyles(true);
            }
            SyncMenuLabels();
        }

        private void SetClearMode(string mode)
        {
            _config.snowClearMode = mode;
            SyncMenuLabels();
        }

        private void SetTargetMode(string mode)
        {
            _config.targetMode = mode;
            SyncMenuLabels();
        }

        private void ToggleFullscreenPause()
        {
            _config.pauseOnFullscreenApp = !_config.pauseOnFullscreenApp;
            SyncMenuLabels();
        }

        private void ReloadConfig()
        {
            string warn;
            _config = SnowConfig.Load(_configPath, out warn);
            _lastConfigWarning = warn;
            _engine.UpdateConfig(_config, preservePositions: false);
            UpdateTrayIconForTheme(_config.theme);
            SyncMenuLabels();
            if (!string.IsNullOrEmpty(warn))
            {
                NotifyTrayWarning("重新加载配置失败", warn);
            }
        }

        private static System.Drawing.Icon CreateSeasonIcon(string theme, out IntPtr hIcon)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(System.Drawing.Color.Transparent);

                if (theme == "spring")
                {
                    using (var petalBrush = new SolidBrush(System.Drawing.Color.FromArgb(245, 255, 182, 210)))
                    using (var centerBrush = new SolidBrush(System.Drawing.Color.FromArgb(250, 255, 240, 180)))
                    {
                        float cx = 16f, cy = 16f;
                        for (int i = 0; i < 5; i++)
                        {
                            double a = i * Math.PI * 2.0 / 5.0 - Math.PI / 2.0;
                            float px = cx + (float)(Math.Cos(a) * 6.5);
                            float py = cy + (float)(Math.Sin(a) * 6.5);
                            g.FillEllipse(petalBrush, px - 5.2f, py - 5.2f, 10.4f, 10.4f);
                        }
                        g.FillEllipse(centerBrush, cx - 3.2f, cy - 3.2f, 6.4f, 6.4f);
                    }
                }
                else if (theme == "summer")
                {
                    using (var glowBrush = new SolidBrush(System.Drawing.Color.FromArgb(95, 255, 224, 102)))
                    using (var coreBrush = new SolidBrush(System.Drawing.Color.FromArgb(250, 255, 244, 168)))
                    using (var rayPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(220, 255, 232, 132), 2.0f))
                    {
                        rayPen.StartCap = LineCap.Round;
                        rayPen.EndCap = LineCap.Round;
                        g.FillEllipse(glowBrush, 4f, 4f, 24f, 24f);
                        g.DrawLine(rayPen, 16f, 4f, 16f, 28f);
                        g.DrawLine(rayPen, 4f, 16f, 28f, 16f);
                        g.FillEllipse(coreBrush, 11.5f, 11.5f, 9f, 9f);
                    }
                }
                else if (theme == "autumn")
                {
                    using (var leafBrush = new SolidBrush(System.Drawing.Color.FromArgb(245, 235, 118, 54)))
                    using (var stemPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(245, 198, 92, 42), 2.2f))
                    {
                        stemPen.StartCap = LineCap.Round;
                        stemPen.EndCap = LineCap.Round;
                        var pts = new[]
                        {
                            new PointF(16f, 3f),
                            new PointF(20f, 11f),
                            new PointF(28f, 10f),
                            new PointF(23f, 17f),
                            new PointF(26f, 23f),
                            new PointF(16f, 21f),
                            new PointF(6f, 23f),
                            new PointF(9f, 17f),
                            new PointF(4f, 10f),
                            new PointF(12f, 11f)
                        };
                        g.FillPolygon(leafBrush, pts);
                        g.DrawLine(stemPen, 16f, 20f, 16f, 29f);
                    }
                }
                else
                {
                    using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(245, 220, 240, 255), 2.2f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        float cx = 16f, cy = 16f, r = 11f;
                        for (int i = 0; i < 6; i++)
                        {
                            double a = i * Math.PI / 3.0;
                            float x2 = cx + (float)(Math.Cos(a) * r);
                            float y2 = cy + (float)(Math.Sin(a) * r);
                            g.DrawLine(pen, cx, cy, x2, y2);

                            float bx = cx + (float)(Math.Cos(a) * (r * 0.62f));
                            float by = cy + (float)(Math.Sin(a) * (r * 0.62f));
                            double a1 = a + 0.65;
                            double a2 = a - 0.65;
                            g.DrawLine(pen, bx, by, bx + (float)(Math.Cos(a1) * 3.8f), by + (float)(Math.Sin(a1) * 3.8f));
                            g.DrawLine(pen, bx, by, bx + (float)(Math.Cos(a2) * 3.8f), by + (float)(Math.Sin(a2) * 3.8f));
                        }
                    }
                }

                hIcon = bmp.GetHicon();
                return System.Drawing.Icon.FromHandle(hIcon);
            }
        }
    }
}
