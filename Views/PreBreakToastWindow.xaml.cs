using System;
using System.Windows;

namespace EyeCare.Views
{
    public partial class PreBreakToastWindow : Window
    {
        public event Action PostponeClicked;
        public event Action SkipClicked;

        public PreBreakToastWindow()
        {
            InitializeComponent();
        }

        public void ShowNearTray(int remainingSeconds)
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 16;
            Top = workArea.Bottom - Height - 16;
            UpdateCountdown(remainingSeconds);
            if (!IsVisible) Show();
        }

        public void UpdateCountdown(int remainingSeconds)
        {
            CountdownText.Text = string.Format("{0} 秒后开始远眺休息，请准备保存手头工作", remainingSeconds);
        }

        private void OnPostponeClick(object sender, RoutedEventArgs e)
        {
            Hide();
            if (PostponeClicked != null) PostponeClicked();
        }

        private void OnSkipClick(object sender, RoutedEventArgs e)
        {
            Hide();
            if (SkipClicked != null) SkipClicked();
        }
    }
}
