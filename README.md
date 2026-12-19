<div align="center">

# EyeCare

**A lightweight, native, zero-dependency Windows desktop eye-care & screen management utility**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=flat-square&logo=windows)](https://github.com/Eric-yan-hao/Eyecare)
[![Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?style=flat-square&logo=dotnet)](https://github.com/Eric-yan-hao/Eyecare)
[![UI](https://img.shields.io/badge/UI-WPF%20%2B%20Win32%20GDI-38BDF8?style=flat-square)](https://github.com/Eric-yan-hao/Eyecare)
[![Build](https://img.shields.io/badge/Build-MSBuild%20x64-2EA44F?style=flat-square)](https://github.com/Eric-yan-hao/Eyecare)

[Features](#-features) • [Preset Modes](#-8-eye-care-preset-modes) • [Hotkeys](#-global-hotkeys) • [Build & Run](#-build--run) • [Project Structure](#-project-structure)

</div>

---

## ✨ Why EyeCare?

Extended screen time can lead to digital eye strain, dry eyes, and disrupted circadian rhythms. Inspired by CareUEyes, **EyeCare** is built with **C# / WPF (.NET Framework 4.8)** and native **Win32 GDI/User32 APIs** to deliver a clean, responsive, and distraction-free experience:

- **Hardware-Level Gamma Dimming**: Modifies the GPU hardware LUT directly via `SetDeviceGammaRamp`—avoiding washed-out colors, mouse hit-test issues, or screenshot tinting caused by overlay windows.
- **Zero External Dependencies**: Runs natively on the built-in Windows `.NET Framework 4.8` runtime with no extra installers or third-party packages required.
- **All-in-One Eye Protection & Focus Suite**: Combines blue-light filtering, per-monitor control, 20-20-20 break reminders, and a high-refresh-rate reading ruler.

---

## 🚀 Features

### 1. Color Temperature & Software Brightness Engine
- **1000K – 6500K Stepless Color Temperature**: Smooth blackbody-curve blue-light filtering.
- **0% – 100% Software Brightness Dimming**: Scales brightness via the Gamma curve to go below your monitor's hardware minimum without crushing contrast.
- **Extended Gamma Range Unlock**: Includes a helper to check and unlock `GdiICMGammaRange = 256` in the Windows registry for ultra-warm color temperatures (gracefully falls back to a safe GDI range when running without admin privileges).
- **Multi-Monitor Independent Control**: Uses `EnumDisplayMonitors`, `GetMonitorInfo`, and `CreateDC` to bind each physical display independently—supporting **Global Sync** or **Per-Monitor** temperature & brightness, plus automatic recovery on display hot-plug and sleep/wake.
- **Fullscreen Auto-Pause & Whitelist**: Detects fullscreen games or color-critical apps (preconfigured with `photoshop`, `premiere`, `afterfx`, `illustrator`, `lightroom`, `davinci`, `resolve`), smoothly restores native colors while active, and re-applies eye-care on exit.

### 2. Pomodoro & 20-20-20 Break Reminders
- **20-20-20 Rule by Default**: Reminds you every **20 minutes** to look away for **20 seconds**, with fully customizable work and break durations.
- **15-Second Pre-Break Toast**: Displays a subtle translucent notification near the system tray before a break starts, allowing you to **Postpone 5 min** or **Skip**.
- **Multi-Monitor Break Lock Overlay**: Covers all connected screens with a calming breathing-ring animation and eye-care tips; supports **Normal Mode** (`ESC` or click to skip) and **Strict Mode** (enforced countdown).
- **Idle Detection**: Uses `GetLastInputInfo` to automatically pause the work timer when you step away (default: 5 minutes of inactivity) and resets cleanly when you return.

### 3. Focus Reading Ruler (Focus Line)
- Click-through full-screen overlay powered by `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`.
- Tracks the mouse Y-axis smoothly at display refresh rate via `CompositionTarget.Rendering`, with adjustable highlight band height (`20px – 300px`) and dimness (`10% – 90%`) for reading long documents, code, or spreadsheets.

### 4. System Integration & Persistence
- **System Tray Resident**: Quick-switch between all 8 modes, Pause for 1 Hour, Toggle Focus Ruler, or Take a Break Now from the tray menu.
- **Silent Startup**: Optional launch with Windows via `HKCU\...\Run` (`--minimized`).
- **Local JSON Persistence**: Automatically saves all settings and custom presets to `%AppData%\EyeCare\config.json`.

---

## 🎨 8 Eye-Care Preset Modes

| Mode | Default Temp | Default Brightness | Best For |
| :--- | :---: | :---: | :--- |
| **Normal** | `6500K` | `100%` | Standard daylight white point & native brightness |
| **Smart** | Dynamic | Dynamic | Smoothly transitions between day & night based on sunrise/sunset times |
| **Office** | `4500K` | `90%` | Balanced blue-light reduction while keeping white documents crisp |
| **Game** | `5800K` | `100%` | Preserves color accuracy & contrast boost with subtle glare reduction |
| **Movie** | `5000K` | `95%` | Warm tone balance with enhanced shadow comfort for video playback |
| **Reading** | `3800K` | `80%` | Soft paper-like warmth for extended reading sessions |
| **Night** | `2800K` | `55%` | Ultra-low blue light & dim brightness for dark environments |
| **Custom** | User-defined | User-defined | Adjust freely and save/manage multiple custom presets |

---

## ⌨️ Global Hotkeys

All shortcuts can be customized in the **System & Hotkeys** tab:

| Default Shortcut | Action |
| :--- | :--- |
| `Alt + Up` / `Alt + Down` | Increase / Decrease brightness (`5%` step) |
| `Alt + Right` / `Alt + Left` | Increase / Decrease color temperature (`200K` step) |
| `Alt + F` | Toggle Focus Reading Ruler |
| `Alt + B` | Trigger Break Now |

---

## 🛠 Build & Run

### Prerequisites
- Windows 10 / Windows 11 (x64)
- Built-in `.NET Framework 4.8` (no external SDK required)

### Build with MSBuild
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "EyeCare.csproj" `
  /p:Configuration=Release `
  /p:Platform=x64 `
  /p:FrameworkPathOverride="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
```

Run the compiled binary:
```powershell
.\bin\Release\EyeCare.exe
```
> Pass `--minimized` to start silently in the system tray.

---

## 📁 Project Structure

```text
EyeCare/
├── Assets/
│   └── eyecare.ico                 # Multi-resolution application icon (16/32/48/256px)
├── Interop/
│   └── NativeMethods.cs            # Win32 GDI / User32 P/Invoke declarations
├── Models/
│   └── AppConfig.cs                # Configuration model & built-in presets
├── Services/
│   ├── ConfigService.cs            # JSON config persistence & Windows startup helper
│   ├── FullscreenWatcher.cs        # Fullscreen app & process whitelist detector
│   ├── GammaEngine.cs              # Hardware Gamma Ramp & multi-monitor controller
│   ├── HotkeyService.cs            # Global hotkey registration & WndProc dispatcher
│   ├── SmartScheduleService.cs     # Sunrise/sunset calculation & smart interpolation
│   ├── TimerService.cs             # 20-20-20 timer & idle detection state machine
│   └── TrayService.cs              # System tray icon & context menu
├── Views/
│   ├── BreakOverlayWindow.xaml(.cs)    # Multi-monitor fullscreen break overlay
│   ├── FocusRulerWindow.xaml(.cs)      # High-refresh click-through reading ruler
│   ├── MainWindow.xaml(.cs)            # Modern dark-themed dashboard UI
│   └── PreBreakToastWindow.xaml(.cs)   # 15-second pre-break tray notification
├── App.xaml(.cs)                   # Application lifecycle & service coordinator
└── EyeCare.csproj                  # MSBuild project file
```

---

<div align="center">

If you find this project helpful, please consider giving it a ⭐ **Star**!

</div>
