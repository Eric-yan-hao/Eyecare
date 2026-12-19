using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using EyeCare.Interop;

namespace EyeCare.Services
{
    public class FullscreenWatcher
    {
        private readonly GammaEngine _gammaEngine;
        private readonly Func<bool> _isEnabled;
        private readonly Func<IReadOnlyList<string>> _getWhitelist;

        public string ActiveWhitelistedApp { get; private set; }

        public FullscreenWatcher(GammaEngine gammaEngine, Func<bool> isEnabled, Func<IReadOnlyList<string>> getWhitelist)
        {
            _gammaEngine = gammaEngine;
            _isEnabled = isEnabled;
            _getWhitelist = getWhitelist;
        }

        public void Tick()
        {
            if (!_isEnabled())
            {
                ActiveWhitelistedApp = null;
                _gammaEngine.SetFullscreenPaused(false);
                return;
            }

            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero || NativeMethods.IsIconic(fg))
            {
                ActiveWhitelistedApp = null;
                _gammaEngine.SetFullscreenPaused(false);
                return;
            }

            // Check process name against whitelist
            string procName = GetProcessName(fg);
            var whitelist = _getWhitelist();
            if (!string.IsNullOrEmpty(procName) && whitelist != null)
            {
                bool matchedWhitelist = whitelist.Any(w =>
                    !string.IsNullOrWhiteSpace(w) &&
                    procName.IndexOf(w.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

                if (matchedWhitelist)
                {
                    ActiveWhitelistedApp = procName;
                    _gammaEngine.SetFullscreenPaused(true);
                    return;
                }
            }

            // Check if foreground window covers an entire monitor (fullscreen game/video)
            if (IsWindowFullscreen(fg, procName))
            {
                ActiveWhitelistedApp = procName + " (全屏)";
                _gammaEngine.SetFullscreenPaused(true);
                return;
            }

            ActiveWhitelistedApp = null;
            _gammaEngine.SetFullscreenPaused(false);
        }

        private bool IsWindowFullscreen(IntPtr hwnd, string procName)
        {
            if (string.Equals(procName, "explorer", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(procName, "EyeCare", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(procName, "SearchHost", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(procName, "ShellExperienceHost", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            NativeMethods.RECT rect;
            if (!NativeMethods.GetWindowRect(hwnd, out rect)) return false;
            int w = rect.Right - rect.Left;
            int h = rect.Bottom - rect.Top;
            if (w <= 0 || h <= 0) return false;

            foreach (var m in _gammaEngine.Monitors)
            {
                int mw = m.Bounds.Right - m.Bounds.Left;
                int mh = m.Bounds.Bottom - m.Bounds.Top;
                if (rect.Left <= m.Bounds.Left + 2 &&
                    rect.Top <= m.Bounds.Top + 2 &&
                    rect.Right >= m.Bounds.Right - 2 &&
                    rect.Bottom >= m.Bounds.Bottom - 2 &&
                    w >= mw - 4 && h >= mh - 4)
                {
                    return true;
                }
            }
            return false;
        }

        private static string GetProcessName(IntPtr hwnd)
        {
            try
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return "";
                using (var proc = Process.GetProcessById((int)pid))
                {
                    return proc.ProcessName;
                }
            }
            catch
            {
                return "";
            }
        }
    }
}
