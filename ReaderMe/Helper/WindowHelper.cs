using System;
using System.Windows;
using System.Windows.Interop;
using GPSoft.Tools.ReaderMe.Common;

namespace GPSoft.Tools.ReaderMe.Helper
{
    /// <summary>
    /// 窗口辅助功能
    /// </summary>
    public static class WindowHelper
    {
        /// <summary>
        /// 设置窗口透明度。
        /// WPF 的 Window.Opacity 只在 AllowsTransparency（无边框）时有效，
        /// 因此改用分层窗口（WS_EX_LAYERED），带标题栏的窗口也能半透明。
        /// </summary>
        /// <param name="window">窗口</param>
        /// <param name="percent">不透明度（0～100）</param>
        public static void SetOpacity(Window window, int percent)
        {
            percent = Math.Max(0, Math.Min(100, percent));
            IntPtr hwnd = new WindowInteropHelper(window).EnsureHandle();
            long exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            if ((exStyle & NativeMethods.WS_EX_LAYERED) == 0)
            {
                NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_LAYERED);
            }
            NativeMethods.SetLayeredWindowAttributes(hwnd, 0, (byte)(percent * 255 / 100), NativeMethods.LWA_ALPHA);
        }

        /// <summary>
        /// 使窗口的位置与大小不超出工作区
        /// </summary>
        public static void FitToWorkArea(Window window, double left, double top, double width, double height)
        {
            Rect area = SystemParameters.WorkArea;
            width = Math.Min(width, area.Width);
            height = Math.Min(height, area.Height);
            left = Math.Max(area.Left, Math.Min(left, area.Right - width));
            top = Math.Max(area.Top, Math.Min(top, area.Bottom - height));
            window.Width = width;
            window.Height = height;
            window.Left = left;
            window.Top = top;
        }

        /// <summary>
        /// 将 ARGB 整数转换为 WPF 颜色
        /// </summary>
        public static System.Windows.Media.Color ToColor(int argb)
        {
            return System.Windows.Media.Color.FromArgb(
                (byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
        }

        /// <summary>
        /// 将 WPF 颜色转换为 ARGB 整数
        /// </summary>
        public static int ToArgb(System.Windows.Media.Color color)
        {
            return (color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;
        }

        /// <summary>
        /// 字号：磅（配置文件中的单位）转换为 WPF 的设备无关像素
        /// </summary>
        public static double PointToPixel(double point)
        {
            return point * 96d / 72d;
        }

        /// <summary>
        /// 字号：WPF 的设备无关像素转换为磅
        /// </summary>
        public static double PixelToPoint(double pixel)
        {
            return pixel * 72d / 96d;
        }
    }
}
