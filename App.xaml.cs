using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using EyeCare.Models;
using EyeCare.Services;
using EyeCare.Views;

namespace EyeCare
{
    public partial class App : Application
    {
        private Mutex _instanceMutex;
        private ConfigService _configService;
        private GammaEngine _gammaEngine;
        private FullscreenWatcher _fullscreenWatcher;
        private TimerService _timerService;
        private HotkeyService _hotkeyService;
        private TrayService _trayService;

        private MainWindow _mainWindow;
        private FocusRulerWindow _focusRuler;
        private PreBreakToastWindow _preBreakToast;
        private readonly List<BreakOverlayWindow> _breakOverlays = new List<BreakOverlayWindow>();
        private DispatcherTimer _secondTimer;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool createdNew;
            _instanceMutex = new Mutex(true, "EyeCareAppSingleInstanceMutex", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("EyeCare 已经在后台运行，请查看系统托盘图标。", "EyeCare", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }

            _configService = new ConfigService();
            _gammaEngine = new GammaEngine();
            _fullscreenWatcher = new FullscreenWatcher(
                _gammaEngine,
                () => _configService.Config.AutoPauseFullscreen,
                () => _configService.Config.WhitelistProcesses);
            _timerService = new TimerService(_configService.Config);
            _focusRuler = new FocusRulerWindow();
            _preBreakToast = new PreBreakToastWindow();

            _mainWindow = new MainWindow(
                _configService,
                _gammaEngine,
                _timerService,
                _focusRuler,
                ApplyActiveMode,
                RegisterHotkeys);

            var helper = new WindowInteropHelper(_mainWindow);
            helper.EnsureHandle();

            _hotkeyService = new HotkeyService();
            _hotkeyService.Initialize(helper.Handle);
            RegisterHotkeys();

            _trayService = new TrayService();
            WireEvents();

            ApplyActiveMode();
            if (_configService.Config.FocusRulerEnabled)
            {
                _focusRuler.Configure(_configService.Config.FocusRulerHeight, _configService.Config.FocusRulerDimness);
                _focusRuler.StartRuler();
            }

            _secondTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _secondTimer.Tick += OnSecondTick;
            _secondTimer.Start();

            bool startMin = _configService.Config.StartMinimized || e.Args.Contains("--minimized");
            if (!startMin)
            {
                _mainWindow.Show();
            }
        }

        private void WireEvents()
        {
            _trayService.OpenDashboardRequested += ShowDashboard;
            _trayService.ModeSelected += mode =>
            {
                _configService.Config.ActiveMode = mode;
                ApplyActiveMode();
                _mainWindow.LoadUiFromConfig();
                _configService.Save();
            };
            _trayService.PauseOneHourToggled += () =>
            {
                _gammaEngine.SetUserPaused(!_gammaEngine.IsUserPaused, 60);
                _mainWindow.RefreshSidebarStatus();
                UpdateTray();
            };
            _trayService.FocusRulerToggled += ToggleFocusRuler;
            _trayService.BreakNowRequested += () => _timerService.TriggerBreakNow();
            _trayService.ExitRequested += ExitApplication;

            _gammaEngine.StateChanged += () =>
            {
                _mainWindow.RefreshSidebarStatus();
                UpdateTray();
            };

            _timerService.PreBreakStarted += sec =>
            {
                _preBreakToast.ShowNearTray(sec);
            };
            _timerService.BreakStarted += sec =>
            {
                _preBreakToast.Hide();
                ShowBreakOverlays(sec);
            };
            _timerService.BreakEnded += HideBreakOverlays;
            _timerService.StateUpdated += () =>
            {
                if (_timerService.Phase == TimerPhase.PreBreakWarning && _preBreakToast.IsVisible)
                {
                    _preBreakToast.UpdateCountdown(_timerService.RemainingSeconds);
                }
                else if (_timerService.Phase == TimerPhase.Breaking)
                {
                    foreach (var ov in _breakOverlays) ov.UpdateCountdown(_timerService.RemainingSeconds);
                }
                _mainWindow.RefreshTimerDisplay();
            };

            _preBreakToast.PostponeClicked += () => _timerService.Postpone(5);
            _preBreakToast.SkipClicked += () => _timerService.SkipBreak();
        }

        private void OnSecondTick(object sender, EventArgs e)
        {
            _gammaEngine.CheckPauseExpiry();
            if (_configService.Config.ActiveMode == EyeCareMode.Smart)
            {
                ApplySmartMode(false);
            }
            _fullscreenWatcher.Tick();
            _timerService.TickOneSecond();
            UpdateTray();
        }

        private void ApplyActiveMode()
        {
            var cfg = _configService.Config;
            if (!cfg.SyncAllMonitors && cfg.MonitorSettings.Count > 0)
            {
                foreach (var ms in cfg.MonitorSettings)
                {
                    _gammaEngine.SetMonitorTarget(ms.DeviceName, ms.ColorTemperature, ms.Brightness, ms.Enabled);
                }
                UpdateTray();
                return;
            }

            if (cfg.ActiveMode == EyeCareMode.Smart)
            {
                ApplySmartMode(true);
            }
            else if (cfg.ActiveMode == EyeCareMode.Custom)
            {
                _gammaEngine.SetGlobalTarget(cfg.GlobalColorTemperature, cfg.GlobalBrightness);
            }
            else
            {
                var preset = AppConfig.GetBuiltInPreset(cfg.ActiveMode);
                cfg.GlobalColorTemperature = preset.ColorTemperature;
                cfg.GlobalBrightness = preset.Brightness;
                _gammaEngine.SetGlobalTarget(preset.ColorTemperature, preset.Brightness, preset.ContrastBoost, preset.PaperTint);
            }
            UpdateTray();
        }

        private void ApplySmartMode(bool animate)
        {
            var cfg = _configService.Config;
            int temp, bright;
            SmartScheduleService.EvaluateSmartTarget(
                DateTime.Now,
                cfg.Latitude,
                cfg.Longitude,
                cfg.SmartDayTemp,
                cfg.SmartDayBrightness,
                cfg.SmartNightTemp,
                cfg.SmartNightBrightness,
                out temp,
                out bright);

            cfg.GlobalColorTemperature = temp;
            cfg.GlobalBrightness = bright;
            _gammaEngine.SetGlobalTarget(temp, bright, 1.0, 0.0, animate);
        }

        private void RegisterHotkeys()
        {
            var cfg = _configService.Config;
            _hotkeyService.RegisterAll(
                cfg,
                () => AdjustGlobalBrightness(5),
                () => AdjustGlobalBrightness(-5),
                () => AdjustGlobalTemp(200),
                () => AdjustGlobalTemp(-200),
                ToggleFocusRuler,
                () => _timerService.TriggerBreakNow());
        }

        private void AdjustGlobalBrightness(int delta)
        {
            var cfg = _configService.Config;
            cfg.GlobalBrightness = Math.Max(0, Math.Min(100, cfg.GlobalBrightness + delta));
            cfg.ActiveMode = EyeCareMode.Custom;
            _gammaEngine.SetGlobalTarget(cfg.GlobalColorTemperature, cfg.GlobalBrightness, 1.0, 0.0, false);
            _mainWindow.LoadUiFromConfig();
            UpdateTray();
            _configService.Save();
        }

        private void AdjustGlobalTemp(int delta)
        {
            var cfg = _configService.Config;
            cfg.GlobalColorTemperature = Math.Max(1000, Math.Min(6500, cfg.GlobalColorTemperature + delta));
            cfg.ActiveMode = EyeCareMode.Custom;
            _gammaEngine.SetGlobalTarget(cfg.GlobalColorTemperature, cfg.GlobalBrightness, 1.0, 0.0, false);
            _mainWindow.LoadUiFromConfig();
            UpdateTray();
            _configService.Save();
        }

        private void ToggleFocusRuler()
        {
            var cfg = _configService.Config;
            cfg.FocusRulerEnabled = !cfg.FocusRulerEnabled;
            _focusRuler.Configure(cfg.FocusRulerHeight, cfg.FocusRulerDimness);
            if (cfg.FocusRulerEnabled) _focusRuler.StartRuler();
            else _focusRuler.StopRuler();
            _mainWindow.LoadUiFromConfig();
            UpdateTray();
            _configService.Save();
        }

        private void ShowBreakOverlays(int seconds)
        {
            HideBreakOverlays();
            bool strict = _configService.Config.StrictBreakMode;

            foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            {
                var ov = new BreakOverlayWindow();
                ov.SkipRequested += () => _timerService.SkipBreak();
                ov.ShowOnBounds(screen.Bounds.Left, screen.Bounds.Top, screen.Bounds.Width, screen.Bounds.Height, seconds, strict);
                _breakOverlays.Add(ov);
            }
        }

        private void HideBreakOverlays()
        {
            foreach (var ov in _breakOverlays)
            {
                ov.Close();
            }
            _breakOverlays.Clear();
        }

        private void UpdateTray()
        {
            var cfg = _configService.Config;
            _trayService.UpdateState(cfg.ActiveMode, _gammaEngine.IsPaused, cfg.FocusRulerEnabled, cfg.GlobalColorTemperature, cfg.GlobalBrightness);
        }

        private void ShowDashboard()
        {
            _mainWindow.LoadUiFromConfig();
            if (!_mainWindow.IsVisible) _mainWindow.Show();
            if (_mainWindow.WindowState == WindowState.Minimized) _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }

        private void ExitApplication()
        {
            if (_secondTimer != null) _secondTimer.Stop();
            if (_focusRuler != null)
            {
                _focusRuler.StopRuler();
                _focusRuler.Close();
            }
            if (_preBreakToast != null) _preBreakToast.Close();
            HideBreakOverlays();
            if (_hotkeyService != null) _hotkeyService.Dispose();
            if (_trayService != null) _trayService.Dispose();
            if (_gammaEngine != null) _gammaEngine.Dispose();
            if (_configService != null) _configService.Save();

            if (_mainWindow != null)
            {
                _mainWindow.AllowRealClose = true;
                _mainWindow.Close();
            }

            if (_instanceMutex != null)
            {
                _instanceMutex.ReleaseMutex();
                _instanceMutex.Dispose();
            }
            Shutdown();
        }
    }
}
