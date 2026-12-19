# EyeCare 护眼助手

一款轻量级 Windows 桌面端护眼与屏幕管理软件（C# / WPF，.NET Framework 4.8）。

## 核心功能
- **硬件级色温与软件亮度调节**：基于 `SetDeviceGammaRamp` 实现 1000K–6500K 无级色温过滤与 0%–100% 亮度调光。
- **8 种护眼场景模式**：常规、智能（日出日落平滑过渡）、办公、游戏、电影、阅读、夜间、自定义预设。
- **多显示器独立控制**：支持全局同步或针对每块显示器独立调节色温与亮度，支持热插拔与睡眠唤醒恢复。
- **全屏应用自动暂停**：检测到全屏游戏或白名单专业软件（如 Photoshop、Premiere）时自动恢复原生色彩。
- **20-20-20 / 番茄钟休息提醒**：支持 15 秒休息前气泡预告、全屏休息锁屏（普通/严格模式）与键鼠空闲检测。
- **专注阅读标尺（Focus Line）**：鼠标穿透式全屏高亮阅读带，跟随鼠标 Y 轴实时平滑移动。
- **系统集成**：系统托盘驻留、自定义全局热键、开机自启与本地 JSON 配置持久化。

## 编译方式
在 Windows（已安装 .NET Framework 4.8）下使用 `MSBuild.exe` 编译：
```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" "EyeCare.csproj" /p:Configuration=Release /p:Platform=x64 /p:FrameworkPathOverride="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
```
输出可执行文件位于 `bin\Release\EyeCare.exe`。
