using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using EyeCare.Interop;

namespace EyeCare.Views
{
    public partial class FocusRulerWindow : Window
    {
        private int _bandHeight = 100;
        private int _dimnessPercent = 55;
        private double _lastY = -1;
        private double _dpiScaleY = 1.0;

        public FocusRulerWindow()
        {
            InitializeComponent();
            SourceInitialized += OnSourceInitialized;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE).ToInt64();
            exStyle |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GWL_EXSTYLE, new IntPtr(exStyle));

            var source = PresentationSource.FromVisual(this);
            if (source != null && source.CompositionTarget != null)
            {
                _dpiScaleY = source.CompositionTarget.TransformToDevice.M22;
            }
        }

        public void Configure(int bandHeightPx, int dimnessPercent)
        {
            _bandHeight = Math.Max(20, Math.Min(300, bandHeightPx));
            _dimnessPercent = Math.Max(10, Math.Min(90, dimnessPercent));

            HighlightRow.Height = new GridLength(_bandHeight);
            byte alpha = (byte)Math.Round(255.0 * (_dimnessPercent / 100.0));
            var brush = new SolidColorBrush(Color.FromArgb(alpha, 0, 0, 0));
            brush.Freeze();
            TopMask.Fill = brush;
            BottomMask.Fill = brush;
        }

        public void StartRuler()
        {
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;

            if (!IsVisible) Show();
            CompositionTarget.Rendering -= OnCompositionRendering;
            CompositionTarget.Rendering += OnCompositionRendering;
        }

        public void StopRuler()
        {
            CompositionTarget.Rendering -= OnCompositionRendering;
            if (IsVisible) Hide();
        }

        private void OnCompositionRendering(object sender, EventArgs e)
        {
            NativeMethods.POINT pt;
            if (!NativeMethods.GetCursorPos(out pt)) return;

            double logicalY = (pt.Y / _dpiScaleY) - Top;
            double topH = Math.Max(0, logicalY - (_bandHeight / 2.0));
            if (Math.Abs(topH - _lastY) < 0.5) return;

            _lastY = topH;
            TopRow.Height = new GridLength(topH);
        }
    }
}
