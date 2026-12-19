using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EyeCare.Models;

namespace EyeCare.Services
{
    public class TrayService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private ToolStripMenuItem _pauseItem;
        private ToolStripMenuItem _rulerItem;
        private readonly ToolStripMenuItem[] _modeItems = new ToolStripMenuItem[8];

        public event Action OpenDashboardRequested;
        public event Action<EyeCareMode> ModeSelected;
        public event Action PauseOneHourToggled;
        public event Action FocusRulerToggled;
        public event Action BreakNowRequested;
        public event Action ExitRequested;

        public TrayService()
        {
            _menu = new ContextMenuStrip();
            BuildMenu();

            _notifyIcon = new NotifyIcon
            {
                Icon = CreateEyeIcon(),
                Text = "EyeCare 护眼助手",
                Visible = true,
                ContextMenuStrip = _menu
            };
            _notifyIcon.DoubleClick += (s, e) => { if (OpenDashboardRequested != null) OpenDashboardRequested(); };
        }

        private void BuildMenu()
        {
            var openItem = new ToolStripMenuItem("打开主面板") { Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold) };
            openItem.Click += (s, e) => { if (OpenDashboardRequested != null) OpenDashboardRequested(); };
            _menu.Items.Add(openItem);
            _menu.Items.Add(new ToolStripSeparator());

            var modes = new[]
            {
                EyeCareMode.Normal, EyeCareMode.Smart, EyeCareMode.Office, EyeCareMode.Game,
                EyeCareMode.Movie, EyeCareMode.Reading, EyeCareMode.Night, EyeCareMode.Custom
            };
            var labels = new[]
            {
                "常规模式 (Normal)", "智能模式 (Smart)", "办公模式 (Office)", "游戏模式 (Game)",
                "电影模式 (Movie)", "阅读模式 (Reading)", "夜间模式 (Night)", "自定义模式 (Custom)"
            };

            for (int i = 0; i < modes.Length; i++)
            {
                var mode = modes[i];
                var item = new ToolStripMenuItem(labels[i]);
                item.Click += (s, e) => { if (ModeSelected != null) ModeSelected(mode); };
                _modeItems[i] = item;
                _menu.Items.Add(item);
            }

            _menu.Items.Add(new ToolStripSeparator());

            _pauseItem = new ToolStripMenuItem("暂停护眼 1 小时");
            _pauseItem.Click += (s, e) => { if (PauseOneHourToggled != null) PauseOneHourToggled(); };
            _menu.Items.Add(_pauseItem);

            _rulerItem = new ToolStripMenuItem("开启专注阅读标尺");
            _rulerItem.Click += (s, e) => { if (FocusRulerToggled != null) FocusRulerToggled(); };
            _menu.Items.Add(_rulerItem);

            var breakItem = new ToolStripMenuItem("立即进入护眼休息");
            breakItem.Click += (s, e) => { if (BreakNowRequested != null) BreakNowRequested(); };
            _menu.Items.Add(breakItem);

            _menu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("退出 EyeCare");
            exitItem.Click += (s, e) => { if (ExitRequested != null) ExitRequested(); };
            _menu.Items.Add(exitItem);
        }

        public void UpdateState(EyeCareMode activeMode, bool isPaused, bool isRulerEnabled, int currentTemp, int currentBrightness)
        {
            for (int i = 0; i < _modeItems.Length; i++)
            {
                _modeItems[i].Checked = ((int)activeMode == i);
            }
            _pauseItem.Checked = isPaused;
            _pauseItem.Text = isPaused ? "恢复护眼模式" : "暂停护眼 1 小时";
            _rulerItem.Checked = isRulerEnabled;
            _rulerItem.Text = isRulerEnabled ? "关闭专注阅读标尺" : "开启专注阅读标尺";

            string statusText = isPaused
                ? "EyeCare - 已暂停"
                : string.Format("EyeCare - {0}K | {1}%", currentTemp, currentBrightness);
            _notifyIcon.Text = statusText.Length > 63 ? statusText.Substring(0, 63) : statusText;
        }

        private static Icon CreateEyeIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (var bgBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, 32, 32),
                    Color.FromArgb(255, 45, 165, 145),
                    Color.FromArgb(255, 25, 110, 130),
                    45f))
                {
                    g.FillEllipse(bgBrush, 2, 2, 28, 28);
                }

                using (var whitePen = new Pen(Color.White, 2.2f))
                {
                    var path = new GraphicsPath();
                    path.AddBezier(6, 16, 11, 9, 21, 9, 26, 16);
                    path.AddBezier(26, 16, 21, 23, 11, 23, 6, 16);
                    g.DrawPath(whitePen, path);
                }

                using (var pupilBrush = new SolidBrush(Color.FromArgb(255, 255, 200, 100)))
                {
                    g.FillEllipse(pupilBrush, 12.5f, 12.5f, 7f, 7f);
                }

                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
        }
    }
}
