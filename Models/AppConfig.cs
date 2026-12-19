using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace EyeCare.Models
{
    public enum EyeCareMode
    {
        Normal = 0,
        Smart = 1,
        Office = 2,
        Game = 3,
        Movie = 4,
        Reading = 5,
        Night = 6,
        Custom = 7
    }

    [DataContract]
    public class ModePreset
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Name { get; set; }
        [DataMember] public int ColorTemperature { get; set; }
        [DataMember] public int Brightness { get; set; }
        [DataMember] public double ContrastBoost { get; set; }
        [DataMember] public double PaperTint { get; set; }
    }

    [DataContract]
    public class MonitorSetting
    {
        [DataMember] public string DeviceName { get; set; }
        [DataMember] public string FriendlyName { get; set; }
        [DataMember] public int ColorTemperature { get; set; }
        [DataMember] public int Brightness { get; set; }
        [DataMember] public bool Enabled { get; set; }

        public MonitorSetting()
        {
            ColorTemperature = 4500;
            Brightness = 90;
            Enabled = true;
        }
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public EyeCareMode ActiveMode { get; set; }
        [DataMember] public int GlobalColorTemperature { get; set; }
        [DataMember] public int GlobalBrightness { get; set; }
        [DataMember] public bool SyncAllMonitors { get; set; }
        [DataMember] public List<MonitorSetting> MonitorSettings { get; set; }

        [DataMember] public List<ModePreset> CustomPresets { get; set; }
        [DataMember] public string ActiveCustomPresetId { get; set; }

        [DataMember] public double Latitude { get; set; }
        [DataMember] public double Longitude { get; set; }
        [DataMember] public int SmartDayTemp { get; set; }
        [DataMember] public int SmartDayBrightness { get; set; }
        [DataMember] public int SmartNightTemp { get; set; }
        [DataMember] public int SmartNightBrightness { get; set; }

        [DataMember] public bool AutoPauseFullscreen { get; set; }
        [DataMember] public List<string> WhitelistProcesses { get; set; }

        [DataMember] public bool TimerEnabled { get; set; }
        [DataMember] public int WorkMinutes { get; set; }
        [DataMember] public int BreakSeconds { get; set; }
        [DataMember] public int PreBreakWarningSeconds { get; set; }
        [DataMember] public bool StrictBreakMode { get; set; }
        [DataMember] public bool IdleDetectionEnabled { get; set; }
        [DataMember] public int IdleThresholdMinutes { get; set; }

        [DataMember] public bool FocusRulerEnabled { get; set; }
        [DataMember] public int FocusRulerHeight { get; set; }
        [DataMember] public int FocusRulerDimness { get; set; }

        [DataMember] public bool StartWithWindows { get; set; }
        [DataMember] public bool StartMinimized { get; set; }

        [DataMember] public string HotkeyBrightnessUp { get; set; }
        [DataMember] public string HotkeyBrightnessDown { get; set; }
        [DataMember] public string HotkeyTempUp { get; set; }
        [DataMember] public string HotkeyTempDown { get; set; }
        [DataMember] public string HotkeyFocusRuler { get; set; }
        [DataMember] public string HotkeyBreakNow { get; set; }

        public AppConfig()
        {
            ActiveMode = EyeCareMode.Office;
            GlobalColorTemperature = 4500;
            GlobalBrightness = 90;
            SyncAllMonitors = true;
            MonitorSettings = new List<MonitorSetting>();
            CustomPresets = new List<ModePreset>();
            ActiveCustomPresetId = "";

            Latitude = 39.9042;
            Longitude = 116.4074;
            SmartDayTemp = 6000;
            SmartDayBrightness = 100;
            SmartNightTemp = 3000;
            SmartNightBrightness = 65;

            AutoPauseFullscreen = true;
            WhitelistProcesses = new List<string>
            {
                "photoshop", "premiere", "afterfx", "illustrator", "lightroom", "davinci", "resolve"
            };

            TimerEnabled = true;
            WorkMinutes = 20;
            BreakSeconds = 20;
            PreBreakWarningSeconds = 15;
            StrictBreakMode = false;
            IdleDetectionEnabled = true;
            IdleThresholdMinutes = 5;

            FocusRulerEnabled = false;
            FocusRulerHeight = 100;
            FocusRulerDimness = 55;

            StartWithWindows = false;
            StartMinimized = false;

            HotkeyBrightnessUp = "Alt+Up";
            HotkeyBrightnessDown = "Alt+Down";
            HotkeyTempUp = "Alt+Right";
            HotkeyTempDown = "Alt+Left";
            HotkeyFocusRuler = "Alt+F";
            HotkeyBreakNow = "Alt+B";
        }

        public static ModePreset GetBuiltInPreset(EyeCareMode mode)
        {
            switch (mode)
            {
                case EyeCareMode.Normal:
                    return new ModePreset { Id = "Normal", Name = "常规模式", ColorTemperature = 6500, Brightness = 100, ContrastBoost = 1.0, PaperTint = 0.0 };
                case EyeCareMode.Office:
                    return new ModePreset { Id = "Office", Name = "办公模式", ColorTemperature = 4500, Brightness = 90, ContrastBoost = 1.0, PaperTint = 0.0 };
                case EyeCareMode.Game:
                    return new ModePreset { Id = "Game", Name = "游戏模式", ColorTemperature = 5800, Brightness = 100, ContrastBoost = 1.06, PaperTint = 0.0 };
                case EyeCareMode.Movie:
                    return new ModePreset { Id = "Movie", Name = "电影模式", ColorTemperature = 5000, Brightness = 95, ContrastBoost = 1.04, PaperTint = 0.0 };
                case EyeCareMode.Reading:
                    return new ModePreset { Id = "Reading", Name = "阅读模式", ColorTemperature = 3800, Brightness = 80, ContrastBoost = 0.96, PaperTint = 0.12 };
                case EyeCareMode.Night:
                    return new ModePreset { Id = "Night", Name = "夜间模式", ColorTemperature = 2800, Brightness = 55, ContrastBoost = 0.98, PaperTint = 0.0 };
                default:
                    return new ModePreset { Id = "Office", Name = "办公模式", ColorTemperature = 4500, Brightness = 90, ContrastBoost = 1.0, PaperTint = 0.0 };
            }
        }
    }
}
