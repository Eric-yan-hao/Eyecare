using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using EyeCare.Models;
using Microsoft.Win32;

namespace EyeCare.Services
{
    public class ConfigService
    {
        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EyeCare");
        private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "EyeCare";

        public AppConfig Config { get; private set; }

        public ConfigService()
        {
            Config = Load();
        }

        public AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath, Encoding.UTF8).TrimStart('\uFEFF');
                    var serializer = new DataContractJsonSerializer(typeof(AppConfig));
                    using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        var loaded = serializer.ReadObject(stream) as AppConfig;
                        if (loaded != null)
                        {
                            EnsureDefaults(loaded);
                            return loaded;
                        }
                    }
                }
            }
            catch
            {
                // Fall back to defaults on corrupt config
            }

            var fresh = new AppConfig();
            EnsureDefaults(fresh);
            return fresh;
        }

        private void EnsureDefaults(AppConfig cfg)
        {
            if (cfg.MonitorSettings == null) cfg.MonitorSettings = new System.Collections.Generic.List<MonitorSetting>();
            if (cfg.CustomPresets == null) cfg.CustomPresets = new System.Collections.Generic.List<ModePreset>();
            if (cfg.WhitelistProcesses == null) cfg.WhitelistProcesses = new System.Collections.Generic.List<string>();
            if (cfg.CustomPresets.Count == 0)
            {
                cfg.CustomPresets.Add(new ModePreset
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Name = "深夜编码",
                    ColorTemperature = 3400,
                    Brightness = 72,
                    ContrastBoost = 1.0,
                    PaperTint = 0.0
                });
            }
            cfg.GlobalColorTemperature = Math.Max(1000, Math.Min(6500, cfg.GlobalColorTemperature));
            cfg.GlobalBrightness = Math.Max(0, Math.Min(100, cfg.GlobalBrightness));
            cfg.FocusRulerHeight = Math.Max(20, Math.Min(300, cfg.FocusRulerHeight));
            cfg.FocusRulerDimness = Math.Max(10, Math.Min(90, cfg.FocusRulerDimness));
            cfg.WorkMinutes = Math.Max(1, Math.Min(180, cfg.WorkMinutes));
            cfg.BreakSeconds = Math.Max(5, Math.Min(1800, cfg.BreakSeconds));
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                var serializer = new DataContractJsonSerializer(typeof(AppConfig));
                using (var ms = new MemoryStream())
                {
                    serializer.WriteObject(ms, Config);
                    File.WriteAllBytes(ConfigPath, ms.ToArray());
                }
            }
            catch
            {
                // Ignore transient IO failures
            }
        }

        public void ApplyStartupSetting(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        var exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        key.SetValue(AppRunName, string.Format("\"{0}\" --minimized", exePath));
                    }
                    else
                    {
                        key.DeleteValue(AppRunName, false);
                    }
                }
            }
            catch
            {
                // Ignore registry errors
            }
        }
    }
}
