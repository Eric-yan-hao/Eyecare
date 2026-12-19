using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;
using EyeCare.Interop;
using Microsoft.Win32;

namespace EyeCare.Services
{
    public class MonitorInfoItem
    {
        public string DeviceName { get; set; }
        public string FriendlyName { get; set; }
        public bool IsPrimary { get; set; }
        public NativeMethods.RECT Bounds { get; set; }
        public int CurrentTemp { get; set; }
        public int CurrentBrightness { get; set; }
        public int TargetTemp { get; set; }
        public int TargetBrightness { get; set; }
        public double CurrentContrast { get; set; }
        public double TargetContrast { get; set; }
        public double CurrentPaperTint { get; set; }
        public double TargetPaperTint { get; set; }
        public bool Enabled { get; set; }

        public MonitorInfoItem()
        {
            CurrentTemp = 6500;
            CurrentBrightness = 100;
            TargetTemp = 6500;
            TargetBrightness = 100;
            CurrentContrast = 1.0;
            TargetContrast = 1.0;
            CurrentPaperTint = 0.0;
            TargetPaperTint = 0.0;
            Enabled = true;
        }
    }

    public class GammaEngine : IDisposable
    {
        private const string IcmRegPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ICM";
        private const string IcmValueName = "GdiICMGammaRange";

        private readonly List<MonitorInfoItem> _monitors = new List<MonitorInfoItem>();
        private readonly Dictionary<string, NativeMethods.RAMP> _originalRamps = new Dictionary<string, NativeMethods.RAMP>();
        private readonly DispatcherTimer _animTimer;
        private bool _isPaused;
        private bool _isFullscreenPaused;
        private DateTime _pauseUntil = DateTime.MinValue;

        public IReadOnlyList<MonitorInfoItem> Monitors { get { return _monitors; } }
        public bool IsPaused { get { return _isPaused || _isFullscreenPaused; } }
        public bool IsUserPaused { get { return _isPaused; } }
        public bool IsFullscreenPaused { get { return _isFullscreenPaused; } }
        public DateTime PauseUntil { get { return _pauseUntil; } }
        public bool LastApplySucceeded { get; private set; }

        public event Action MonitorsChanged;
        public event Action StateChanged;

        public GammaEngine()
        {
            LastApplySucceeded = true;
            _animTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };
            _animTimer.Tick += OnAnimationTick;

            RefreshMonitors();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            RefreshMonitors();
            ApplyAllImmediate();
            if (MonitorsChanged != null) MonitorsChanged();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                RefreshMonitors();
                ApplyAllImmediate();
            }
        }

        public void RefreshMonitors()
        {
            var discovered = new List<MonitorInfoItem>();
            int index = 1;

            NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
                (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData) =>
                {
                    var mi = new NativeMethods.MONITORINFOEX();
                    mi.cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MONITORINFOEX));
                    if (NativeMethods.GetMonitorInfo(hMonitor, ref mi))
                    {
                        bool isPrimary = (mi.dwFlags & 1) != 0;
                        string friendly = isPrimary
                            ? string.Format("显示器 {0} (主屏)", index)
                            : string.Format("显示器 {0}", index);
                        var existing = _monitors.FirstOrDefault(m => m.DeviceName == mi.szDevice);
                        var item = new MonitorInfoItem
                        {
                            DeviceName = mi.szDevice,
                            FriendlyName = friendly,
                            IsPrimary = isPrimary,
                            Bounds = mi.rcMonitor,
                            CurrentTemp = existing != null ? existing.CurrentTemp : 6500,
                            CurrentBrightness = existing != null ? existing.CurrentBrightness : 100,
                            TargetTemp = existing != null ? existing.TargetTemp : 6500,
                            TargetBrightness = existing != null ? existing.TargetBrightness : 100,
                            CurrentContrast = existing != null ? existing.CurrentContrast : 1.0,
                            TargetContrast = existing != null ? existing.TargetContrast : 1.0,
                            CurrentPaperTint = existing != null ? existing.CurrentPaperTint : 0.0,
                            TargetPaperTint = existing != null ? existing.TargetPaperTint : 0.0,
                            Enabled = existing != null ? existing.Enabled : true
                        };
                        discovered.Add(item);

                        if (!_originalRamps.ContainsKey(mi.szDevice))
                        {
                            CaptureOriginalRamp(mi.szDevice);
                        }
                        index++;
                    }
                    return true;
                }, IntPtr.Zero);

            _monitors.Clear();
            _monitors.AddRange(discovered);
        }

        private void CaptureOriginalRamp(string deviceName)
        {
            IntPtr hdc = NativeMethods.CreateDC("DISPLAY", deviceName, null, IntPtr.Zero);
            if (hdc == IntPtr.Zero) return;
            try
            {
                var ramp = new NativeMethods.RAMP
                {
                    Red = new ushort[256],
                    Green = new ushort[256],
                    Blue = new ushort[256]
                };
                if (NativeMethods.GetDeviceGammaRamp(hdc, ref ramp))
                {
                    _originalRamps[deviceName] = ramp;
                }
            }
            finally
            {
                NativeMethods.DeleteDC(hdc);
            }
        }

        public void SetGlobalTarget(int colorTemp, int brightness, double contrast = 1.0, double paperTint = 0.0, bool animate = true)
        {
            foreach (var m in _monitors)
            {
                m.TargetTemp = Clamp(colorTemp, 1000, 6500);
                m.TargetBrightness = Clamp(brightness, 0, 100);
                m.TargetContrast = contrast;
                m.TargetPaperTint = paperTint;
            }
            if (animate)
                _animTimer.Start();
            else
                ApplyAllImmediate();
        }

        public void SetMonitorTarget(string deviceName, int colorTemp, int brightness, bool enabled = true, bool animate = true)
        {
            var m = _monitors.FirstOrDefault(x => x.DeviceName == deviceName);
            if (m == null) return;
            m.TargetTemp = Clamp(colorTemp, 1000, 6500);
            m.TargetBrightness = Clamp(brightness, 0, 100);
            m.Enabled = enabled;
            if (animate)
                _animTimer.Start();
            else
                ApplyAllImmediate();
        }

        public void SetUserPaused(bool paused, int durationMinutes = 0)
        {
            _isPaused = paused;
            _pauseUntil = (paused && durationMinutes > 0) ? DateTime.Now.AddMinutes(durationMinutes) : DateTime.MinValue;
            _animTimer.Start();
            if (StateChanged != null) StateChanged();
        }

        public void SetFullscreenPaused(bool paused)
        {
            if (_isFullscreenPaused == paused) return;
            _isFullscreenPaused = paused;
            _animTimer.Start();
            if (StateChanged != null) StateChanged();
        }

        public void CheckPauseExpiry()
        {
            if (_isPaused && _pauseUntil != DateTime.MinValue && DateTime.Now >= _pauseUntil)
            {
                SetUserPaused(false);
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            bool anyMoving = false;
            const double step = 0.22;

            foreach (var m in _monitors)
            {
                int goalTemp = (IsPaused || !m.Enabled) ? 6500 : m.TargetTemp;
                int goalBright = (IsPaused || !m.Enabled) ? 100 : m.TargetBrightness;
                double goalContrast = (IsPaused || !m.Enabled) ? 1.0 : m.TargetContrast;
                double goalPaper = (IsPaused || !m.Enabled) ? 0.0 : m.TargetPaperTint;

                if (Math.Abs(m.CurrentTemp - goalTemp) <= 12)
                    m.CurrentTemp = goalTemp;
                else
                {
                    m.CurrentTemp += (int)Math.Round((goalTemp - m.CurrentTemp) * step);
                    anyMoving = true;
                }

                if (Math.Abs(m.CurrentBrightness - goalBright) <= 1)
                    m.CurrentBrightness = goalBright;
                else
                {
                    m.CurrentBrightness += (int)Math.Round((goalBright - m.CurrentBrightness) * step);
                    anyMoving = true;
                }

                m.CurrentContrast += (goalContrast - m.CurrentContrast) * step;
                if (Math.Abs(m.CurrentContrast - goalContrast) < 0.005) m.CurrentContrast = goalContrast;
                else anyMoving = true;

                m.CurrentPaperTint += (goalPaper - m.CurrentPaperTint) * step;
                if (Math.Abs(m.CurrentPaperTint - goalPaper) < 0.005) m.CurrentPaperTint = goalPaper;
                else anyMoving = true;

                ApplyGammaToMonitor(m);
            }

            if (!anyMoving)
            {
                _animTimer.Stop();
            }
        }

        public void ApplyAllImmediate()
        {
            _animTimer.Stop();
            foreach (var m in _monitors)
            {
                m.CurrentTemp = (IsPaused || !m.Enabled) ? 6500 : m.TargetTemp;
                m.CurrentBrightness = (IsPaused || !m.Enabled) ? 100 : m.TargetBrightness;
                m.CurrentContrast = (IsPaused || !m.Enabled) ? 1.0 : m.TargetContrast;
                m.CurrentPaperTint = (IsPaused || !m.Enabled) ? 0.0 : m.TargetPaperTint;
                ApplyGammaToMonitor(m);
            }
        }

        private void ApplyGammaToMonitor(MonitorInfoItem monitor)
        {
            IntPtr hdc = NativeMethods.CreateDC("DISPLAY", monitor.DeviceName, null, IntPtr.Zero);
            if (hdc == IntPtr.Zero) return;
            try
            {
                var ramp = BuildGammaRamp(monitor.CurrentTemp, monitor.CurrentBrightness, monitor.CurrentContrast, monitor.CurrentPaperTint);
                bool ok = NativeMethods.SetDeviceGammaRamp(hdc, ref ramp);
                if (!ok)
                {
                    var safeRamp = BuildGammaRamp(
                        Math.Max(2200, monitor.CurrentTemp),
                        Math.Max(25, monitor.CurrentBrightness),
                        1.0,
                        monitor.CurrentPaperTint);
                    ok = NativeMethods.SetDeviceGammaRamp(hdc, ref safeRamp);
                }
                LastApplySucceeded = ok;
            }
            finally
            {
                NativeMethods.DeleteDC(hdc);
            }
        }

        public static NativeMethods.RAMP BuildGammaRamp(int kelvin, int brightnessPercent, double contrast = 1.0, double paperTint = 0.0)
        {
            double rMul, gMul, bMul;
            KelvinToRgbMultipliers(kelvin, out rMul, out gMul, out bMul);

            if (paperTint > 0.0)
            {
                gMul *= (1.0 - paperTint * 0.12);
                bMul *= (1.0 - paperTint * 0.35);
            }

            double brightFactor = brightnessPercent <= 0
                ? 0.04
                : 0.04 + 0.96 * (brightnessPercent / 100.0);

            var ramp = new NativeMethods.RAMP
            {
                Red = new ushort[256],
                Green = new ushort[256],
                Blue = new ushort[256]
            };

            double invContrast = 1.0 / Math.Max(0.5, Math.Min(1.5, contrast));

            for (int i = 0; i < 256; i++)
            {
                double normalized = i / 255.0;
                double curved = Math.Pow(normalized, invContrast);

                ramp.Red[i] = (ushort)Clamp((int)Math.Round(curved * rMul * brightFactor * 65535.0), 0, 65535);
                ramp.Green[i] = (ushort)Clamp((int)Math.Round(curved * gMul * brightFactor * 65535.0), 0, 65535);
                ramp.Blue[i] = (ushort)Clamp((int)Math.Round(curved * bMul * brightFactor * 65535.0), 0, 65535);
            }

            return ramp;
        }

        public static void KelvinToRgbMultipliers(int kelvin, out double r, out double g, out double b)
        {
            kelvin = Clamp(kelvin, 1000, 6500);
            if (kelvin >= 6500)
            {
                r = 1.0; g = 1.0; b = 1.0;
                return;
            }

            double temp = kelvin / 100.0;
            r = 1.0;

            double rawG = 99.4708025861 * Math.Log(temp) - 161.1195681661;
            g = ClampDouble(rawG / 255.0, 0.08, 1.0);

            if (temp <= 19.0)
            {
                b = 0.03;
            }
            else
            {
                double rawB = 138.5177312231 * Math.Log(temp - 10.0) - 305.0447927307;
                b = ClampDouble(rawB / 255.0, 0.03, 1.0);
            }

            const double refG = 0.985;
            const double refB = 0.992;
            g = Math.Min(1.0, g / refG);
            b = Math.Min(1.0, b / refB);
        }

        public static bool IsWideGammaRangeUnlocked()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(IcmRegPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(IcmValueName);
                    return (val is int) && ((int)val == 256);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool TryUnlockWideGammaRange(out string message)
        {
            try
            {
                using (var key = Registry.LocalMachine.CreateSubKey(IcmRegPath, true))
                {
                    if (key == null)
                    {
                        message = "无法打开 ICM 注册表项。";
                        return false;
                    }
                    key.SetValue(IcmValueName, 256, RegistryValueKind.DWord);
                    message = "已成功写入 GdiICMGammaRange=256，重启电脑后即可解锁极低色温硬件调光。";
                    return true;
                }
            }
            catch (UnauthorizedAccessException)
            {
                message = "需要管理员权限才能写入 HKLM 注册表（GdiICMGammaRange=256）。当前将自动使用安全兼容范围。";
                return false;
            }
            catch (Exception ex)
            {
                message = "写入失败：" + ex.Message;
                return false;
            }
        }

        public void RestoreOriginalRamps()
        {
            _animTimer.Stop();
            foreach (var m in _monitors)
            {
                IntPtr hdc = NativeMethods.CreateDC("DISPLAY", m.DeviceName, null, IntPtr.Zero);
                if (hdc == IntPtr.Zero) continue;
                try
                {
                    NativeMethods.RAMP orig;
                    if (_originalRamps.TryGetValue(m.DeviceName, out orig))
                    {
                        NativeMethods.SetDeviceGammaRamp(hdc, ref orig);
                    }
                    else
                    {
                        var linear = BuildGammaRamp(6500, 100);
                        NativeMethods.SetDeviceGammaRamp(hdc, ref linear);
                    }
                }
                finally
                {
                    NativeMethods.DeleteDC(hdc);
                }
            }
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static double ClampDouble(double v, double min, double max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public void Dispose()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            RestoreOriginalRamps();
        }
    }
}
