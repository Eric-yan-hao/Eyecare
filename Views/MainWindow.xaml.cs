using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using EyeCare.Models;
using EyeCare.Services;

namespace EyeCare.Views
{
    public partial class MainWindow : Window
    {
        private readonly ConfigService _configService;
        private readonly GammaEngine _gammaEngine;
        private readonly TimerService _timerService;
        private readonly FocusRulerWindow _focusRuler;
        private readonly Action _applyModeAction;
        private readonly Action _reRegisterHotkeysAction;
        private bool _isInitializing = true;

        public ObservableCollection<MonitorInfoItem> MonitorItems { get; private set; }
        public bool AllowRealClose { get; set; }

        public MainWindow(
            ConfigService configService,
            GammaEngine gammaEngine,
            TimerService timerService,
            FocusRulerWindow focusRuler,
            Action applyModeAction,
            Action reRegisterHotkeysAction)
        {
            MonitorItems = new ObservableCollection<MonitorInfoItem>();
            InitializeComponent();
            _configService = configService;
            _gammaEngine = gammaEngine;
            _timerService = timerService;
            _focusRuler = focusRuler;
            _applyModeAction = applyModeAction;
            _reRegisterHotkeysAction = reRegisterHotkeysAction;

            MonitorsListControl.ItemsSource = MonitorItems;
            LoadUiFromConfig();
            _isInitializing = false;
        }

        public void LoadUiFromConfig()
        {
            _isInitializing = true;
            var cfg = _configService.Config;

            SelectModeButton(cfg.ActiveMode);
            TempSlider.Value = cfg.GlobalColorTemperature;
            BrightnessSlider.Value = cfg.GlobalBrightness;
            TempValueText.Text = string.Format("{0} K", cfg.GlobalColorTemperature);
            BrightnessValueText.Text = string.Format("{0} %", cfg.GlobalBrightness);

            RefreshCustomPresetCombo();
            UpdateSmartScheduleInfo();

            SyncMonitorsCheck.IsChecked = cfg.SyncAllMonitors;
            RefreshMonitorItems();

            AutoPauseFullscreenCheck.IsChecked = cfg.AutoPauseFullscreen;
            WhitelistBox.Text = string.Join(Environment.NewLine, cfg.WhitelistProcesses);

            TimerEnabledCheck.IsChecked = cfg.TimerEnabled;
            WorkMinutesSlider.Value = cfg.WorkMinutes;
            BreakSecondsSlider.Value = cfg.BreakSeconds;
            WorkMinutesText.Text = string.Format("{0} 分钟", cfg.WorkMinutes);
            BreakSecondsText.Text = string.Format("{0} 秒", cfg.BreakSeconds);
            StrictModeCheck.IsChecked = cfg.StrictBreakMode;
            IdleDetectionCheck.IsChecked = cfg.IdleDetectionEnabled;

            FocusRulerCheck.IsChecked = cfg.FocusRulerEnabled;
            RulerHeightSlider.Value = cfg.FocusRulerHeight;
            RulerDimnessSlider.Value = cfg.FocusRulerDimness;
            RulerHeightText.Text = string.Format("{0} px", cfg.FocusRulerHeight);
            RulerDimnessText.Text = string.Format("{0} %", cfg.FocusRulerDimness);

            HkBrightUpBox.Text = cfg.HotkeyBrightnessUp;
            HkBrightDownBox.Text = cfg.HotkeyBrightnessDown;
            HkTempUpBox.Text = cfg.HotkeyTempUp;
            HkTempDownBox.Text = cfg.HotkeyTempDown;
            HkRulerBox.Text = cfg.HotkeyFocusRuler;
            HkBreakBox.Text = cfg.HotkeyBreakNow;

            StartWithWindowsCheck.IsChecked = cfg.StartWithWindows;
            StartMinimizedCheck.IsChecked = cfg.StartMinimized;

            GammaUnlockStatusText.Text = GammaEngine.IsWideGammaRangeUnlocked()
                ? "状态：已解锁 (GdiICMGammaRange = 256)"
                : "状态：默认标准范围（1000K-2200K 需解锁注册表）";

            RefreshSidebarStatus();
            RefreshTimerDisplay();
            _isInitializing = false;
        }

        private void SelectModeButton(EyeCareMode mode)
        {
            ModeNormalBtn.IsChecked = mode == EyeCareMode.Normal;
            ModeSmartBtn.IsChecked = mode == EyeCareMode.Smart;
            ModeOfficeBtn.IsChecked = mode == EyeCareMode.Office;
            ModeGameBtn.IsChecked = mode == EyeCareMode.Game;
            ModeMovieBtn.IsChecked = mode == EyeCareMode.Movie;
            ModeReadingBtn.IsChecked = mode == EyeCareMode.Reading;
            ModeNightBtn.IsChecked = mode == EyeCareMode.Night;
            ModeCustomBtn.IsChecked = mode == EyeCareMode.Custom;
        }

        public void RefreshSidebarStatus()
        {
            var cfg = _configService.Config;
            if (_gammaEngine.IsUserPaused)
            {
                SidebarStatusTitle.Text = "护眼已手动暂停";
                SidebarStatusTitle.Foreground = System.Windows.Media.Brushes.Orange;
                PauseToggleBtn.Content = "恢复护眼模式";
            }
            else if (_gammaEngine.IsFullscreenPaused)
            {
                SidebarStatusTitle.Text = "全屏/白名单自动暂停";
                SidebarStatusTitle.Foreground = System.Windows.Media.Brushes.Gold;
                PauseToggleBtn.Content = "暂停护眼 1 小时";
            }
            else
            {
                SidebarStatusTitle.Text = "护眼引擎运行中";
                SidebarStatusTitle.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(45, 212, 191));
                PauseToggleBtn.Content = "暂停护眼 1 小时";
            }
            SidebarStatusDetail.Text = string.Format("{0} · {1}K · {2}%", cfg.ActiveMode, cfg.GlobalColorTemperature, cfg.GlobalBrightness);
        }

        public void RefreshTimerDisplay()
        {
            int sec = _timerService.RemainingSeconds;
            TimerCountdownText.Text = string.Format("{0:D2}:{1:D2}", sec / 60, sec % 60);
            switch (_timerService.Phase)
            {
                case TimerPhase.Disabled: TimerPhaseText.Text = "已关闭"; break;
                case TimerPhase.Working: TimerPhaseText.Text = "专注工作中"; break;
                case TimerPhase.PreBreakWarning: TimerPhaseText.Text = "即将休息"; break;
                case TimerPhase.Breaking: TimerPhaseText.Text = "护眼休息中"; break;
                case TimerPhase.IdlePaused: TimerPhaseText.Text = "检测到离开电脑，已暂停"; break;
            }
        }

        private void UpdateSmartScheduleInfo()
        {
            var cfg = _configService.Config;
            TimeSpan sr, ss;
            SmartScheduleService.GetSunriseSunset(DateTime.Today, cfg.Latitude, cfg.Longitude, out sr, out ss);
            SmartScheduleInfoText.Text = string.Format(
                "智能模式参考：今日日出 {0:hh\\:mm} · 日落 {1:hh\\:mm}（日间 {2}K / 夜间 {3}K）",
                sr, ss, cfg.SmartDayTemp, cfg.SmartNightTemp);
        }

        private void RefreshCustomPresetCombo()
        {
            var cfg = _configService.Config;
            CustomPresetCombo.ItemsSource = null;
            CustomPresetCombo.ItemsSource = cfg.CustomPresets;
            CustomPresetCombo.DisplayMemberPath = "Name";
            if (cfg.CustomPresets.Count > 0)
            {
                var found = cfg.CustomPresets.FirstOrDefault(p => p.Id == cfg.ActiveCustomPresetId) ?? cfg.CustomPresets[0];
                CustomPresetCombo.SelectedItem = found;
            }
        }

        private void RefreshMonitorItems()
        {
            MonitorItems.Clear();
            foreach (var m in _gammaEngine.Monitors)
            {
                MonitorItems.Add(m);
            }
        }

        private void OnNavChanged(object sender, RoutedEventArgs e)
        {
            if (PanelModes == null) return;
            PanelModes.Visibility = NavModes.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelMonitors.Visibility = NavMonitors.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelTimer.Visibility = NavTimer.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelRuler.Visibility = NavRuler.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PanelSettings.Visibility = NavSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnModeTileClick(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            var rb = sender as RadioButton;
            EyeCareMode mode;
            if (rb != null && rb.Tag != null && Enum.TryParse<EyeCareMode>(rb.Tag.ToString(), out mode))
            {
                _configService.Config.ActiveMode = mode;
                if (_applyModeAction != null) _applyModeAction();
                LoadUiFromConfig();
                _configService.Save();
            }
        }

        private void OnGlobalSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.GlobalColorTemperature = (int)Math.Round(TempSlider.Value);
            cfg.GlobalBrightness = (int)Math.Round(BrightnessSlider.Value);
            cfg.ActiveMode = EyeCareMode.Custom;
            SelectModeButton(EyeCareMode.Custom);

            TempValueText.Text = string.Format("{0} K", cfg.GlobalColorTemperature);
            BrightnessValueText.Text = string.Format("{0} %", cfg.GlobalBrightness);

            _gammaEngine.SetGlobalTarget(cfg.GlobalColorTemperature, cfg.GlobalBrightness, 1.0, 0.0, false);
            RefreshSidebarStatus();
            _configService.Save();
        }

        private void OnCustomPresetSelected(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;
            var preset = CustomPresetCombo.SelectedItem as ModePreset;
            if (preset != null)
            {
                var cfg = _configService.Config;
                cfg.ActiveCustomPresetId = preset.Id;
                cfg.ActiveMode = EyeCareMode.Custom;
                cfg.GlobalColorTemperature = preset.ColorTemperature;
                cfg.GlobalBrightness = preset.Brightness;
                if (_applyModeAction != null) _applyModeAction();
                LoadUiFromConfig();
                _configService.Save();
            }
        }

        private void OnSaveCustomPresetClick(object sender, RoutedEventArgs e)
        {
            string name = NewPresetNameBox.Text.Trim();
            if (string.IsNullOrEmpty(name)) name = string.Format("自定义 {0}", _configService.Config.CustomPresets.Count + 1);

            var preset = new ModePreset
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = name,
                ColorTemperature = _configService.Config.GlobalColorTemperature,
                Brightness = _configService.Config.GlobalBrightness,
                ContrastBoost = 1.0,
                PaperTint = 0.0
            };
            _configService.Config.CustomPresets.Add(preset);
            _configService.Config.ActiveCustomPresetId = preset.Id;
            NewPresetNameBox.Text = "";
            RefreshCustomPresetCombo();
            _configService.Save();
        }

        private void OnDeleteCustomPresetClick(object sender, RoutedEventArgs e)
        {
            var preset = CustomPresetCombo.SelectedItem as ModePreset;
            if (preset != null && _configService.Config.CustomPresets.Count > 1)
            {
                _configService.Config.CustomPresets.Remove(preset);
                RefreshCustomPresetCombo();
                _configService.Save();
            }
        }

        private void OnSyncMonitorsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _configService.Config.SyncAllMonitors = SyncMonitorsCheck.IsChecked == true;
            if (_applyModeAction != null) _applyModeAction();
            _configService.Save();
        }

        private void OnRefreshMonitorsClick(object sender, RoutedEventArgs e)
        {
            _gammaEngine.RefreshMonitors();
            RefreshMonitorItems();
            if (_applyModeAction != null) _applyModeAction();
        }

        private void OnMonitorItemChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            SavePerMonitorSettings();
        }

        private void OnMonitorSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            SavePerMonitorSettings();
        }

        private void SavePerMonitorSettings()
        {
            var cfg = _configService.Config;
            cfg.SyncAllMonitors = false;
            SyncMonitorsCheck.IsChecked = false;
            cfg.MonitorSettings.Clear();
            foreach (var m in _gammaEngine.Monitors)
            {
                _gammaEngine.SetMonitorTarget(m.DeviceName, m.TargetTemp, m.TargetBrightness, m.Enabled, false);
                cfg.MonitorSettings.Add(new MonitorSetting
                {
                    DeviceName = m.DeviceName,
                    FriendlyName = m.FriendlyName,
                    ColorTemperature = m.TargetTemp,
                    Brightness = m.TargetBrightness,
                    Enabled = m.Enabled
                });
            }
            _configService.Save();
        }

        private void OnFullscreenSettingChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            _configService.Config.AutoPauseFullscreen = AutoPauseFullscreenCheck.IsChecked == true;
            _configService.Save();
        }

        private void OnSaveWhitelistClick(object sender, RoutedEventArgs e)
        {
            var lines = WhitelistBox.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            _configService.Config.WhitelistProcesses = lines;
            _configService.Save();
            MessageBox.Show("白名单已保存。", "EyeCare", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnTimerSettingsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.TimerEnabled = TimerEnabledCheck.IsChecked == true;
            cfg.StrictBreakMode = StrictModeCheck.IsChecked == true;
            cfg.IdleDetectionEnabled = IdleDetectionCheck.IsChecked == true;
            _timerService.ResetWorkTimer();
            _configService.Save();
        }

        private void OnTimerSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.WorkMinutes = (int)Math.Round(WorkMinutesSlider.Value);
            cfg.BreakSeconds = (int)Math.Round(BreakSecondsSlider.Value);
            WorkMinutesText.Text = string.Format("{0} 分钟", cfg.WorkMinutes);
            BreakSecondsText.Text = string.Format("{0} 秒", cfg.BreakSeconds);
            _timerService.ResetWorkTimer();
            _configService.Save();
        }

        private void OnBreakNowClick(object sender, RoutedEventArgs e) { _timerService.TriggerBreakNow(); }
        private void OnResetTimerClick(object sender, RoutedEventArgs e) { _timerService.ResetWorkTimer(); }

        private void OnFocusRulerChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.FocusRulerEnabled = FocusRulerCheck.IsChecked == true;
            _focusRuler.Configure(cfg.FocusRulerHeight, cfg.FocusRulerDimness);
            if (cfg.FocusRulerEnabled) _focusRuler.StartRuler();
            else _focusRuler.StopRuler();
            _configService.Save();
        }

        private void OnFocusRulerSliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.FocusRulerHeight = (int)Math.Round(RulerHeightSlider.Value);
            cfg.FocusRulerDimness = (int)Math.Round(RulerDimnessSlider.Value);
            RulerHeightText.Text = string.Format("{0} px", cfg.FocusRulerHeight);
            RulerDimnessText.Text = string.Format("{0} %", cfg.FocusRulerDimness);
            _focusRuler.Configure(cfg.FocusRulerHeight, cfg.FocusRulerDimness);
            _configService.Save();
        }

        private void OnSaveHotkeysClick(object sender, RoutedEventArgs e)
        {
            var cfg = _configService.Config;
            cfg.HotkeyBrightnessUp = HkBrightUpBox.Text.Trim();
            cfg.HotkeyBrightnessDown = HkBrightDownBox.Text.Trim();
            cfg.HotkeyTempUp = HkTempUpBox.Text.Trim();
            cfg.HotkeyTempDown = HkTempDownBox.Text.Trim();
            cfg.HotkeyFocusRuler = HkRulerBox.Text.Trim();
            cfg.HotkeyBreakNow = HkBreakBox.Text.Trim();
            if (_reRegisterHotkeysAction != null) _reRegisterHotkeysAction();
            _configService.Save();
            MessageBox.Show("全局快捷键已更新并生效。", "EyeCare", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnSystemSettingsChanged(object sender, RoutedEventArgs e)
        {
            if (_isInitializing) return;
            var cfg = _configService.Config;
            cfg.StartWithWindows = StartWithWindowsCheck.IsChecked == true;
            cfg.StartMinimized = StartMinimizedCheck.IsChecked == true;
            _configService.ApplyStartupSetting(cfg.StartWithWindows);
            _configService.Save();
        }

        private void OnUnlockGammaClick(object sender, RoutedEventArgs e)
        {
            string msg;
            GammaEngine.TryUnlockWideGammaRange(out msg);
            GammaUnlockStatusText.Text = GammaEngine.IsWideGammaRangeUnlocked()
                ? "状态：已解锁 (GdiICMGammaRange = 256)"
                : "状态：未解锁（需管理员权限）";
            MessageBox.Show(msg, "EyeCare", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnPauseToggleClick(object sender, RoutedEventArgs e)
        {
            _gammaEngine.SetUserPaused(!_gammaEngine.IsUserPaused, 60);
            RefreshSidebarStatus();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!AllowRealClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }
    }
}
