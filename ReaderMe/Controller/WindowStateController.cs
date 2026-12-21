using System;
using System.Windows;
using System.Windows.Threading;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;

namespace GPSoft.Tools.ReaderMe.Controller
{
    /// <summary>
    /// 保存、恢复主窗口的位置、大小与透明度
    /// </summary>
    public sealed class WindowStateController
    {
        private readonly Window window;
        // 拖动窗口时会连续触发事件，稍作延迟后再写入配置文件
        private readonly DispatcherTimer saveTimer;

        public WindowStateController(Window window)
        {
            this.window = window;
            saveTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background,
                (s, e) => { ((DispatcherTimer)s).Stop(); SaveState(); }, window.Dispatcher);
            saveTimer.Stop();
            window.LocationChanged += (s, e) => RequestSave();
            window.SizeChanged += (s, e) => RequestSave();
        }

        private void RequestSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        public void LoadState()
        {
            WindowHelper.FitToWorkArea(window, CommonFunc.Config.Left, CommonFunc.Config.Top,
                CommonFunc.Config.Width, CommonFunc.Config.Height);
            WindowHelper.SetOpacity(window, CommonFunc.Config.Opacity);
        }

        public void SaveState()
        {
            if (window.WindowState == WindowState.Normal && window.IsVisible)
            {
                CommonFunc.Config.Width = (int)Math.Round(window.ActualWidth);
                CommonFunc.Config.Height = (int)Math.Round(window.ActualHeight);
                CommonFunc.Config.Top = (int)Math.Round(window.Top);
                CommonFunc.Config.Left = (int)Math.Round(window.Left);
            }
        }
    }
}
