using System;
using System.Windows;
using System.Windows.Input;

namespace EyeCare.Views
{
    public partial class BreakOverlayWindow : Window
    {
        private static readonly string[] EyeTips =
        {
            "20-20-20 法则：远眺 20 英尺（约 6 米）外的景物至少 20 秒，让睫状肌彻底放松。",
            "有意识地多眨眼 5-10 次，促进泪膜均匀分布，缓解干眼与刺痛感。",
            "保持双肩下沉放松，闭目深呼吸 3 次，缓解颈肩与眼周紧张。",
            "顺时针与逆时针缓慢转动眼球各 5 圈，改善眼部微循环。",
            "检查坐姿与屏幕距离：建议眼睛距离屏幕 50-70 厘米，视线略微向下 15°。"
        };

        private bool _strictMode;
        public event Action SkipRequested;

        public BreakOverlayWindow()
        {
            InitializeComponent();
        }

        public void ShowOnBounds(double left, double top, double width, double height, int seconds, bool strictMode)
        {
            _strictMode = strictMode;
            Left = left;
            Top = top;
            Width = width;
            Height = height;

            TipText.Text = EyeTips[new Random().Next(EyeTips.Length)];
            SkipButton.Visibility = strictMode ? Visibility.Collapsed : Visibility.Visible;
            StrictNoticeText.Visibility = strictMode ? Visibility.Visible : Visibility.Collapsed;
            UpdateCountdown(seconds);

            if (!IsVisible) Show();
        }

        public void UpdateCountdown(int seconds)
        {
            int m = seconds / 60;
            int s = seconds % 60;
            CountdownLabel.Text = string.Format("{0:D2}:{1:D2}", m, s);
        }

        private void OnSkipClick(object sender, RoutedEventArgs e)
        {
            if (!_strictMode)
            {
                if (SkipRequested != null) SkipRequested();
            }
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !_strictMode)
            {
                if (SkipRequested != null) SkipRequested();
            }
        }
    }
}
