using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 迷你模式：只显示一行文字的小窗口
    /// </summary>
    public partial class MiniWindow : Window
    {
        private int bookMark;

        public MiniWindow(string text, int bookMark)
        {
            InitializeComponent();
            this.bookMark = Math.Max(0, Math.Min(bookMark, text.Length));

            txtText.FontFamily = new FontFamily(CommonFunc.Config.FontName);
            txtText.FontSize = WindowHelper.PointToPixel(CommonFunc.Config.FontSize);
            txtText.Text = text;

            this.Background = new SolidColorBrush(WindowHelper.ToColor(CommonFunc.Config.BackColor));
            this.Width = CommonFunc.Config.MiniWidth;
            this.Height = txtText.GetLineHeight();
            this.Top = CommonFunc.Config.MiniTop;
            this.Left = CommonFunc.Config.MiniLeft;
            WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
        }

        /// <summary>
        /// 获取当前的阅读位置
        /// </summary>
        public int BookMark
        {
            get { return bookMark; }
        }

        /// <summary>
        /// 以模态方式显示窗口，关闭后返回阅读位置
        /// </summary>
        public int MyShowDialog()
        {
            this.ShowDialog();
            // 保存状态
            CommonFunc.Config.MiniLeft = (int)Math.Round(this.Left);
            CommonFunc.Config.MiniTop = (int)Math.Round(this.Top);
            CommonFunc.Config.MiniWidth = (int)Math.Round(this.ActualWidth);
            return bookMark;
        }

        private void Window_ContentRendered(object sender, EventArgs e)
        {
            txtText.ScrollCharToTop(bookMark);
            this.Activate();
        }

        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // 宽度改变后换行位置也会改变，重新定位到书签所在行
            if (IsLoaded)
            {
                txtText.ScrollCharToTop(bookMark);
            }
        }

        /// <summary>
        /// 按行滚动（正数向下，负数向上）
        /// </summary>
        public void ScrollLines(int rows)
        {
            if (null == CommonFunc.ActiveFile || txtText.Text.Length == 0)
            {
                return;
            }
            txtText.UpdateLayout();
            int lineIndex = txtText.GetLineIndexFromCharacterIndex(bookMark);
            int lineCount = txtText.LineCount;
            if (lineIndex < 0 || lineCount <= 0)
            {
                return;
            }
            lineIndex = Math.Max(0, Math.Min(lineIndex + rows, lineCount - 1));
            bookMark = txtText.GetCharacterIndexFromLineIndex(lineIndex);
            txtText.ScrollLineToTop(lineIndex);
        }

        /// <summary>
        /// 系统热键“隐藏”：完全透明
        /// </summary>
        public void HideByHotKey()
        {
            WindowHelper.SetOpacity(this, 0);
        }

        /// <summary>
        /// 系统热键“显示”：恢复透明度并闪烁一下，提示窗口位置
        /// </summary>
        public void ShowByHotKey()
        {
            WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
            this.Activate();

            Brush background = txtText.Background;
            Brush foreground = txtText.Foreground;
            txtText.Background = Brushes.Black;
            txtText.Foreground = Brushes.White;
            DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                txtText.Background = background;
                txtText.Foreground = foreground;
            };
            timer.Start();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        private void Window_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            ScrollLines(e.Delta > 0 ? -1 : 1);
        }

        private void ThumbRightSize_DragDelta(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        {
            this.Width = Math.Max(this.MinWidth, this.ActualWidth + e.HorizontalChange);
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers != ModifierKeys.Control)
            {
                return;
            }
            switch (e.Key)
            {
                case Key.B:
                    CommonFunc.AutoScroll = !CommonFunc.AutoScroll;
                    CommonFunc.Timer.Interval = TimeSpan.FromSeconds(Math.Max(1, CommonFunc.Config.MiniAutoScrollInterval));
                    CommonFunc.Timer.IsEnabled = CommonFunc.AutoScroll;
                    e.Handled = true;
                    break;
                case Key.Up:
                    CommonFunc.Config.Opacity += 5;
                    WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
                    e.Handled = true;
                    break;
                case Key.Down:
                    CommonFunc.Config.Opacity -= 5;
                    WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
                    e.Handled = true;
                    break;
            }
        }

        private void MenuReturn_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }

        private void MenuTop_Click(object sender, RoutedEventArgs e)
        {
            this.Topmost = mnuItemTop.IsChecked;
        }

        private void MenuShowInTask_Click(object sender, RoutedEventArgs e)
        {
            this.ShowInTaskbar = mnuItemShowInTask.IsChecked;
        }

        private void MenuBookMark_Click(object sender, RoutedEventArgs e)
        {
            if (CommonFunc.ActiveFile != null)
            {
                CommonFunc.ActiveFile.BookMark = bookMark;
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
            }
        }
    }
}
