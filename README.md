<div align="center">

# EyeCare 护眼助手

**轻量、原生、零外部依赖的 Windows 桌面端护眼与屏幕专注管理软件**

[![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=flat-square&logo=windows)](https://github.com/Eric-yan-hao/Eyecare)
[![Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?style=flat-square&logo=dotnet)](https://github.com/Eric-yan-hao/Eyecare)
[![UI](https://img.shields.io/badge/UI-WPF%20%2B%20Win32%20GDI-38BDF8?style=flat-square)](https://github.com/Eric-yan-hao/Eyecare)
[![Build](https://img.shields.io/badge/Build-MSBuild%20x64-2EA44F?style=flat-square)](https://github.com/Eric-yan-hao/Eyecare)

[核心特性](#-核心特性) • [场景模式](#-8-种护眼场景模式) • [快捷键](#-全局快捷键) • [快速构建](#-快速构建与运行) • [项目结构](#-项目结构)

</div>

---

## ✨ 为什么选择 EyeCare？

长时间面对屏幕容易引起视觉疲劳、干眼与昼夜节律紊乱。**EyeCare** 参考 CareUEyes 的设计理念，基于 **C# / WPF (.NET Framework 4.8)** 与 **Win32 底层图形接口**打造：

- **硬件级 Gamma 调光**：直接调用 `SetDeviceGammaRamp` 修改显卡色彩查找表（LUT），**不产生屏幕泛白、鼠标穿透异常或截图污染**。
- **开箱即用、零第三方依赖**：仅依赖 Windows 内置 `.NET Framework 4.8`，无需安装额外运行时或包管理器，单文件绿色运行。
- **全天候护眼 + 专注工作流**：集蓝光过滤、多屏独立控制、20-20-20 休息锁屏与屏幕阅读标尺于一体。

---

## 🚀 核心特性

### 1. 屏幕色温与软件亮度引擎
- **1000K – 6500K 无级色温调节**：基于黑体辐射曲线平滑过滤高能蓝光。
- **0% – 100% 软件亮度调光**：通过 Gamma 曲线缩放突破显示器物理按键下限，夜间低亮度下仍保持清晰对比度。
- **极低色温注册表解锁**：支持检测并一键写入 `GdiICMGammaRange = 256`（无管理员权限时自动回退至安全兼容范围）。
- **多显示器独立控制**：通过 `EnumDisplayMonitors` + `GetMonitorInfo` + `CreateDC` 精准绑定每块屏幕，支持**全局同步**或**单屏独立设置**，并自动响应热插拔与睡眠唤醒恢复。
- **全屏应用自动暂停（白名单）**：自动识别全屏游戏或专业设计软件（默认内置 `photoshop`、`premiere`、`afterfx`、`illustrator`、`lightroom`、`davinci`、`resolve`），临时平滑恢复原生色彩，退出后自动还原护眼状态。

### 2. 番茄钟 & 20-20-20 用眼休息
- **科学护眼节律**：默认每工作 **20 分钟**提醒远眺休息 **20 秒**，支持自定义工作/休息周期。
- **休息前 15 秒温柔预告**：屏幕右下角弹出半透明倒计时气泡，支持**推迟 5 分钟**或**跳过本次**。
- **多屏全覆盖休息锁屏**：进入休息后在所有显示器显示呼吸放松环与护眼贴士，支持**普通模式**（`ESC` / 点击跳过）与**严格模式**（强制倒计时结束）。
- **键鼠空闲检测**：基于 `GetLastInputInfo` 监测离开电脑状态（默认 5 分钟无操作自动暂停计时，回来后自动重置）。

### 3. 屏幕专注阅读标尺（Focus Line）
- 基于 `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` 实现**完全鼠标穿透**的阅读高亮带。
- 跟随鼠标 Y 轴以显示器刷新率实时平滑移动，支持调节高亮区域高度（`20px – 300px`）与非聚焦区域暗度（`10% – 90%`），适合阅读长文档、代码与大型表格。

### 4. 系统托盘与配置持久化
- **最小化托盘驻留**：右键菜单支持一键切换 8 种模式、暂停护眼 1 小时、开关阅读标尺、立即休息。
- **静默开机自启**：写入当前用户注册表 `Run` 项（`--minimized` 启动）。
- **本地 JSON 持久化**：所有配置自动保存至 `%AppData%\EyeCare\config.json`。

---

## 🎨 8 种护眼场景模式

| 模式 | 默认色温 | 默认亮度 | 适用场景 |
| :--- | :---: | :---: | :--- |
| **常规模式 (Normal)** | `6500K` | `100%` | 恢复标准日光色温与原生亮度 |
| **智能模式 (Smart)** | 动态过渡 | 动态过渡 | 根据经纬度与日出日落时间，全天平滑切换日间/夜间参数 |
| **办公模式 (Office)** | `4500K` | `90%` | 适度过滤蓝光，保持白色文档清晰度，适合日常办公编码 |
| **游戏模式 (Game)** | `5800K` | `100%` | 保持高色彩还原与对比度增强，微调刺眼高光 |
| **电影模式 (Movie)** | `5000K` | `95%` | 平衡暖色调与暗部细节，提升观影舒适度 |
| **阅读模式 (Reading)** | `3800K` | `80%` | 叠加柔和纸张暖色调，模拟纸质书阅读体验 |
| **夜间模式 (Night)** | `2800K` | `55%` | 极低蓝光 + 低亮度，适合暗光或无环境光环境 |
| **自定义模式 (Custom)** | 自由调节 | 自由调节 | 支持自由调节并保存/管理多组自定义预设 |

---

## ⌨️ 全局快捷键

所有快捷键均可在主面板 **「系统与快捷键」** 页面自定义：

| 默认快捷键 | 功能说明 |
| :--- | :--- |
| `Alt + Up` / `Alt + Down` | 增加 / 降低软件亮度（步进 5%） |
| `Alt + Right` / `Alt + Left` | 升高 / 降低屏幕色温（步进 200K） |
| `Alt + F` | 开启 / 关闭专注阅读标尺 |
| `Alt + B` | 立即进入护眼休息 |

---

## 🛠 快速构建与运行

### 环境要求
- Windows 10 / Windows 11（x64）
- Windows 内置 `.NET Framework 4.8`（无需额外安装 SDK）

### 使用 MSBuild 编译
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "EyeCare.csproj" `
  /p:Configuration=Release `
  /p:Platform=x64 `
  /p:FrameworkPathOverride="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
```

编译完成后，运行输出的可执行文件即可：
```powershell
.\bin\Release\EyeCare.exe
```
> 传入 `--minimized` 参数可直接静默最小化到系统托盘启动。

---

## 📁 项目结构

```text
EyeCare/
├── Assets/
│   └── eyecare.ico                 # 多分辨率应用图标 (16/32/48/256px)
├── Interop/
│   └── NativeMethods.cs            # Win32 GDI / User32 P/Invoke 声明
├── Models/
│   └── AppConfig.cs                # 配置模型与 8 种预设参数定义
├── Services/
│   ├── ConfigService.cs            # JSON 配置持久化与开机自启管理
│   ├── FullscreenWatcher.cs        # 全屏应用与白名单进程监测
│   ├── GammaEngine.cs              # 核心 Gamma Ramp 调光与多屏控制引擎
│   ├── HotkeyService.cs            # 全局热键注册与消息分发
│   ├── SmartScheduleService.cs     # 日出日落时间计算与智能色温插值
│   ├── TimerService.cs             # 20-20-20 计时器与键鼠空闲检测
│   └── TrayService.cs              # 系统托盘图标与右键菜单
├── Views/
│   ├── BreakOverlayWindow.xaml(.cs)    # 多屏全覆盖休息锁屏界面
│   ├── FocusRulerWindow.xaml(.cs)      # 高刷新率鼠标穿透阅读标尺
│   ├── MainWindow.xaml(.cs)            # 现代深色主控制面板
│   └── PreBreakToastWindow.xaml(.cs)   # 休息前 15 秒倒计时气泡通知
├── App.xaml(.cs)                   # 应用生命周期与模块协调中心
└── EyeCare.csproj                  # 项目工程文件
```

---

<div align="center">

如果这个项目对你的眼睛有所帮助，欢迎点一个 ⭐ **Star** 支持！

</div>
