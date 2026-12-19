using System;
using System.Runtime.InteropServices;
using EyeCare.Interop;
using EyeCare.Models;

namespace EyeCare.Services
{
    public enum TimerPhase
    {
        Disabled,
        Working,
        PreBreakWarning,
        Breaking,
        IdlePaused
    }

    public class TimerService
    {
        private readonly AppConfig _config;
        private int _remainingWorkSeconds;
        private int _remainingBreakSeconds;
        private bool _preBreakShown;

        public TimerPhase Phase { get; private set; }
        public int RemainingSeconds { get { return Phase == TimerPhase.Breaking ? _remainingBreakSeconds : _remainingWorkSeconds; } }

        public event Action<int> PreBreakStarted;
        public event Action<int> BreakStarted;
        public event Action BreakEnded;
        public event Action StateUpdated;

        public TimerService(AppConfig config)
        {
            _config = config;
            Phase = TimerPhase.Working;
            ResetWorkTimer();
        }

        public void ResetWorkTimer()
        {
            _remainingWorkSeconds = Math.Max(1, _config.WorkMinutes) * 60;
            _remainingBreakSeconds = Math.Max(5, _config.BreakSeconds);
            _preBreakShown = false;
            Phase = _config.TimerEnabled ? TimerPhase.Working : TimerPhase.Disabled;
            if (StateUpdated != null) StateUpdated();
        }

        public void Postpone(int minutes = 5)
        {
            _remainingWorkSeconds = Math.Max(1, minutes) * 60;
            _preBreakShown = false;
            Phase = TimerPhase.Working;
            if (StateUpdated != null) StateUpdated();
        }

        public void SkipBreak()
        {
            if (Phase == TimerPhase.Breaking)
            {
                if (BreakEnded != null) BreakEnded();
            }
            ResetWorkTimer();
        }

        public void TriggerBreakNow()
        {
            _remainingBreakSeconds = Math.Max(5, _config.BreakSeconds);
            _preBreakShown = false;
            Phase = TimerPhase.Breaking;
            if (BreakStarted != null) BreakStarted(_remainingBreakSeconds);
            if (StateUpdated != null) StateUpdated();
        }

        public void TickOneSecond()
        {
            if (!_config.TimerEnabled)
            {
                if (Phase != TimerPhase.Disabled)
                {
                    Phase = TimerPhase.Disabled;
                    if (StateUpdated != null) StateUpdated();
                }
                return;
            }

            if (Phase == TimerPhase.Disabled)
            {
                ResetWorkTimer();
                return;
            }

            if (_config.IdleDetectionEnabled && Phase != TimerPhase.Breaking)
            {
                uint idleSeconds = GetIdleSeconds();
                uint thresholdSeconds = (uint)Math.Max(1, _config.IdleThresholdMinutes) * 60;
                if (idleSeconds >= thresholdSeconds)
                {
                    if (Phase != TimerPhase.IdlePaused)
                    {
                        Phase = TimerPhase.IdlePaused;
                        _preBreakShown = false;
                        if (StateUpdated != null) StateUpdated();
                    }
                    return;
                }
                else if (Phase == TimerPhase.IdlePaused)
                {
                    ResetWorkTimer();
                    return;
                }
            }

            if (Phase == TimerPhase.Working || Phase == TimerPhase.PreBreakWarning)
            {
                if (_remainingWorkSeconds > 0)
                {
                    _remainingWorkSeconds--;
                }

                int warnSec = Math.Max(0, _config.PreBreakWarningSeconds);
                if (warnSec > 0 && _remainingWorkSeconds <= warnSec && _remainingWorkSeconds > 0 && !_preBreakShown)
                {
                    _preBreakShown = true;
                    Phase = TimerPhase.PreBreakWarning;
                    if (PreBreakStarted != null) PreBreakStarted(_remainingWorkSeconds);
                }

                if (_remainingWorkSeconds <= 0)
                {
                    TriggerBreakNow();
                    return;
                }

                if (StateUpdated != null) StateUpdated();
            }
            else if (Phase == TimerPhase.Breaking)
            {
                if (_remainingBreakSeconds > 0)
                {
                    _remainingBreakSeconds--;
                }

                if (_remainingBreakSeconds <= 0)
                {
                    if (BreakEnded != null) BreakEnded();
                    ResetWorkTimer();
                    return;
                }

                if (StateUpdated != null) StateUpdated();
            }
        }

        public static uint GetIdleSeconds()
        {
            var lii = new NativeMethods.LASTINPUTINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.LASTINPUTINFO))
            };
            if (!NativeMethods.GetLastInputInfo(ref lii)) return 0;

            uint tick = (uint)Environment.TickCount;
            uint elapsedMs = unchecked(tick - lii.dwTime);
            return elapsedMs / 1000;
        }
    }
}
