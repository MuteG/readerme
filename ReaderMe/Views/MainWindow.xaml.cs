using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Controller;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;
using Microsoft.Win32;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 主窗口
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly WindowStateController windowStateController;
        private readonly TextBoxController textBoxController;
        private MiniWindow miniWindow;
        // 右键菜单弹出时的鼠标位置（用于“做书签”）
        private Point contextMenuPoint;

        public MainWindow()
        {
            InitializeComponent();
            windowStateController = new WindowStateController(this);
            textBoxController = new TextBoxController(txtText, this);
            CommonFunc.TextController = textBoxController;
            textBoxController.LoadStateChanged += (s, e) => ShowStatusBarText();

            // 窗口句柄在显示前即可创建：用于注册系统热键、设置透明度
            IntPtr handle = new WindowInteropHelper(this).EnsureHandle();
            CommonFunc.Init(handle);
            CommonFunc.HotKey.OnHotkey += HotKey_OnHotkey;
            CommonFunc.Timer.Tick += Timer_Tick;

            // 窗体属性设置
            windowStateController.LoadState();
            // 文本框属性设置
            textBoxController.LoadState();
        }

        #region 窗体事件

        // 窗体初始化
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // 自动换行
            mnuItemWordWrap.IsChecked = txtText.TextWrapping != TextWrapping.NoWrap;
            mnuItemReadOnly.IsChecked = textBoxController.IsReadOnly;

            SetMenuOpenHistory();
            SetMenuEncoding();
            txtText.Focus();
        }

        private void TextBox_SelectionChanged(object sender, RoutedEventArgs e)
        {
            tsslWordCount.Text = textBoxController.WordCountText;
        }

        private void TextBox_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (e.VerticalChange != 0)
            {
                tsslWordCount.Text = textBoxController.WordCountText;
            }
        }

        private void TextBox_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            contextMenuPoint = Mouse.GetPosition(txtText);
        }

        /// <summary>
        /// 动态生成“打开历史”菜单
        /// </summary>
        private void SetMenuOpenHistory()
        {
            mnuItemOpenHistory.Items.Clear();
            for (int i = 0; i < CommonFunc.Config.FileInfoList.Count; i++)
            {
                MenuItem item = new MenuItem();
                item.Header = EscapeAccessKey(Path.GetFileNameWithoutExtension(CommonFunc.Config.FileInfoList[i].Path));
                item.Tag = CommonFunc.Config.FileInfoList[i];
                item.Click += MenuOpenHistoryItem_Click;
                mnuItemOpenHistory.Items.Add(item);
            }
        }

        // 菜单文字中的下划线会被当作快捷键前缀，需要转义
        private static string EscapeAccessKey(string text)
        {
            return text.Replace("_", "__");
        }

        // “打开历史”菜单下的文件列表中的项的点击事件
        private void MenuOpenHistoryItem_Click(object sender, RoutedEventArgs e)
        {
            MenuItem item = (MenuItem)sender;
            FileInformation file = (FileInformation)item.Tag;
            if (File.Exists(file.Path))
            {
                CommonFunc.ActiveFile = file;
                ShowFileText();
            }
            else
            {
                CommonFunc.Config.RemoveFile(file);
                mnuItemOpenHistory.Items.Remove(item);
                MessageBox.Show(this, "此文件不存在", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // 动态生成“编码”菜单
        private void SetMenuEncoding()
        {
            mnuItemEncoding.Items.Clear();
            foreach (KeyValuePair<string, string> pair in CommonFunc.DictEncodingToMenu)
            {
                MenuItem item = new MenuItem();
                item.Header = pair.Value;
                item.Tag = pair.Key;
                item.Click += MenuEncoding_Click;
                mnuItemEncoding.Items.Add(item);
            }
        }

        // 窗体关闭
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            // 保存状态（首屏尚未显示时保留原书签）
            if (null != CommonFunc.ActiveFile && textBoxController.IsPositionReady)
            {
                CommonFunc.ActiveFile.BookMark = textBoxController.CaretIndex;
            }
            SaveStatus();
            textBoxController.CancelLoad();
            CommonFunc.Timer.Stop();
            // 注销热键
            CommonFunc.HotKey.UnregisterHotKeys();
        }

        /// <summary>
        /// 保存当前状态
        /// </summary>
        private void SaveStatus()
        {
            if (CommonFunc.ActiveFile != null)
            {
                CommonFunc.ActiveFile.UpdateTime = DateTime.Now.ToString(Constants.FORMAT_FILEINFO_UPDATETIME);
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
            }
            windowStateController.SaveState();
            textBoxController.SaveState();
        }

        // 拖放时改变鼠标样式
        private void Window_PreviewDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Link : DragDropEffects.None;
            e.Handled = true;
        }

        // 窗体拖放事件
        private void Window_PreviewDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0)
            {
                return;
            }
            string filePath = files[0];
            string fileExt = Path.GetExtension(filePath).ToUpper();
            if (!fileExt.Equals(Constants.EXT_TEXT_TXT))
            {
                if (MessageBox.Show(this, "您正在打开的文件可能不是文本文件，是否打开？", "警告",
                        MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.Cancel)
                {
                    return;
                }
            }
            OpenFile(filePath);
            ShowFileText();
        }

        // 窗口热键
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            ModifierKeys modifiers = Keyboard.Modifiers;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (modifiers == ModifierKeys.Control)
            {
                switch (key)
                {
                    case Key.M:
                        MakeBookMark(textBoxController.CaretIndex);
                        e.Handled = true;
                        break;
                    case Key.S:
                        textBoxController.SaveFile();
                        e.Handled = true;
                        break;
                    case Key.F:
                        ShowFindWindow();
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
                    case Key.B:
                        CommonFunc.AutoScroll = !CommonFunc.AutoScroll;
                        CommonFunc.Timer.Interval = TimeSpan.FromSeconds(Math.Max(1, CommonFunc.Config.NormalAutoScrollInterval));
                        CommonFunc.Timer.IsEnabled = CommonFunc.AutoScroll;
                        e.Handled = true;
                        break;
                }
            }
            else if (modifiers == ModifierKeys.None)
            {
                switch (key)
                {
                    case Key.F1:
                        ShowDialog(new HelpWindow());
                        e.Handled = true;
                        break;
                    case Key.F5:
                        ShowFileText();
                        e.Handled = true;
                        break;
                    case Key.F3:
                        textBoxController.FindNext();
                        e.Handled = true;
                        break;
                    case Key.Escape:
                        e.Handled = true;
                        if (MessageBox.Show(this, "您确定要退出程序？", "退出程序", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                        {
                            this.Close();
                        }
                        break;
                    case Key.Space:
                        if (txtText.IsReadOnly)
                        {
                            ScrollViewer viewer = txtText.GetScrollViewer();
                            if (viewer != null)
                            {
                                viewer.PageDown();
                            }
                            e.Handled = true;
                        }
                        break;
                }
            }
        }

        #endregion

        #region 系统热键与自动滚动

        // 系统热键响应
        private void HotKey_OnHotkey(int hotKeyID)
        {
            bool isMini = CommonFunc.IsMiniStatus && miniWindow != null;
            if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_HIDE))
            {
                if (!isMini)
                {
                    if (CommonFunc.AutoScroll && CommonFunc.Timer.IsEnabled)
                    {
                        CommonFunc.Timer.Stop();
                    }
                    this.Hide();
                }
                else
                {
                    miniWindow.HideByHotKey();
                }
            }
            else if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_SHOW))
            {
                if (!isMini)
                {
                    this.Show();
                    this.Activate();
                    if (CommonFunc.AutoScroll && !CommonFunc.Timer.IsEnabled)
                    {
                        CommonFunc.Timer.Start();
                    }
                }
                else
                {
                    miniWindow.ShowByHotKey();
                }
            }
            else if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_UP))
            {
                if (isMini)
                {
                    miniWindow.ScrollLines(-1);
                }
                else
                {
                    txtText.ScrollLines(-Math.Max(1, CommonFunc.Config.NormalAutoScrollRows));
                }
            }
            else if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_DOWN))
            {
                if (isMini)
                {
                    miniWindow.ScrollLines(1);
                }
                else
                {
                    txtText.ScrollLines(Math.Max(1, CommonFunc.Config.NormalAutoScrollRows));
                }
            }
            else if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_LEFT))
            {
                if (isMini)
                {
                    miniWindow.ScrollLines(-1);
                }
                else
                {
                    txtText.GetScrollViewer()?.LineLeft();
                }
            }
            else if (CommonFunc.IsHotKey(hotKeyID, Constants.HASH_KEY_HOT_KEY_RIGHT))
            {
                if (isMini)
                {
                    miniWindow.ScrollLines(1);
                }
                else
                {
                    txtText.GetScrollViewer()?.LineRight();
                }
            }
        }

        // 自动滚动
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (CommonFunc.IsMiniStatus && miniWindow != null)
            {
                miniWindow.ScrollLines(Math.Max(1, CommonFunc.Config.MiniAutoScrollRows));
            }
            else
            {
                txtText.ScrollLines(Math.Max(1, CommonFunc.Config.NormalAutoScrollRows));
            }
        }

        #endregion

        #region 主菜单

        #region 文件

        // 主菜单“打开”
        private void MenuOpen_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "txt|*.txt";
            if (dialog.ShowDialog(this) == true)
            {
                OpenFile(dialog.FileName);
                ShowFileText();
            }
        }

        // 主菜单“保存”
        private void MenuSave_Click(object sender, RoutedEventArgs e)
        {
            textBoxController.SaveFile();
        }

        // 主菜单“另存为”
        private void MenuSaveAs_Click(object sender, RoutedEventArgs e)
        {
            textBoxController.SaveAsFile();
            SetMenuOpenHistory();
            ShowStatusBarText();
        }

        // 主菜单“关闭当前文件”
        private void MenuCloseActiveFile_Click(object sender, RoutedEventArgs e)
        {
            textBoxController.SaveFile();
            CommonFunc.ActiveFile = null;
            textBoxController.CloseDocument();
            ShowStatusBarText();
        }

        // 主菜单“退出”
        private void MenuExit_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        #endregion

        #region 编辑

        // 主菜单“剪切”
        private void MenuCut_Click(object sender, RoutedEventArgs e)
        {
            txtText.Cut();
        }

        // 主菜单“拷贝”
        private void MenuCopy_Click(object sender, RoutedEventArgs e)
        {
            txtText.Copy();
        }

        // 主菜单“粘贴”
        private void MenuPaste_Click(object sender, RoutedEventArgs e)
        {
            if (Clipboard.ContainsText())
            {
                txtText.Paste();
            }
        }

        // 主菜单“查找”
        private void MenuFind_Click(object sender, RoutedEventArgs e)
        {
            ShowFindWindow();
        }

        // 主菜单“字体”
        private void MenuFont_Click(object sender, RoutedEventArgs e)
        {
            string fontName = CommonFunc.Config.FontName;
            float fontSize = CommonFunc.Config.FontSize;
            if (CommonDialogs.ShowFontDialog(this, ref fontName, ref fontSize))
            {
                CommonFunc.Config.FontName = fontName;
                CommonFunc.Config.FontSize = (int)fontSize;
                int caret = txtText.GetFirstVisibleCharIndex();
                textBoxController.ApplyFont();
                txtText.ScrollCharToTop(caret);
            }
        }

        // 主菜单“自动换行”
        private void MenuWordWrap_Click(object sender, RoutedEventArgs e)
        {
            int caret = txtText.GetFirstVisibleCharIndex();
            txtText.TextWrapping = mnuItemWordWrap.IsChecked ? TextWrapping.Wrap : TextWrapping.NoWrap;
            CommonFunc.Config.WordWrap = mnuItemWordWrap.IsChecked ? 1 : 0;
            txtText.ScrollCharToTop(caret);
        }

        // 主菜单“只读模式”
        private void MenuReadOnly_Click(object sender, RoutedEventArgs e)
        {
            textBoxController.SetReadOnly(mnuItemReadOnly.IsChecked);
            CommonFunc.Config.ReadOnly = mnuItemReadOnly.IsChecked;
        }

        // 主菜单"做书签"
        private void MenuBookMark_Click(object sender, RoutedEventArgs e)
        {
            MakeBookMark(textBoxController.CaretIndex);
        }

        // 主菜单“移至书签”
        private void MenuJumpToBookMark_Click(object sender, RoutedEventArgs e)
        {
            textBoxController.JumpToBookMark();
        }

        // “编码”菜单下的项的点击事件
        private void MenuEncoding_Click(object sender, RoutedEventArgs e)
        {
            MenuItem item = (MenuItem)sender;
            if (null == CommonFunc.ActiveFile)
            {
                CheckedMenuItemByName(string.Empty);
                return;
            }
            if (!item.IsChecked)
            {
                string encoding = (string)item.Tag;
                // 只有 ANSI 编码的文件才能在中文、日文之间切换
                if (CommonFunc.GetEncoding(CommonFunc.ActiveFile.Path).WebName == CommonFunc.AnsiEncoding.WebName &&
                    (encoding == Constants.ENCODE_GB2312 || encoding == Constants.ENCODE_SHIFT_JIS))
                {
                    CommonFunc.ActiveFile.Encode = encoding;
                    ShowFileText();
                }
            }
            CheckedMenuItemByName(CommonFunc.ActiveFile.Encode);
        }

        /// <summary>
        /// 根据提供的编码名称，使对应的编码选项选中
        /// </summary>
        private void CheckedMenuItemByName(string encodingName)
        {
            foreach (object obj in mnuItemEncoding.Items)
            {
                MenuItem item = obj as MenuItem;
                if (item != null)
                {
                    item.IsChecked = !string.IsNullOrEmpty(encodingName) && encodingName.Equals((string)item.Tag);
                }
            }
        }

        // 主菜单“智能去空行”
        private void MenuSmartClearSpaceLine_Click(object sender, RoutedEventArgs e)
        {
            if (CommonFunc.ActiveFile == null)
            {
                return;
            }
            try
            {
                StringBuilder fileText = new StringBuilder();
                Encoding encoding = Encoding.GetEncoding(CommonFunc.ActiveFile.Encode);
                using (StreamReader reader = new StreamReader(CommonFunc.ActiveFile.Path, encoding))
                {
                    encoding = reader.CurrentEncoding;
                    while (!reader.EndOfStream)
                    {
                        string line = reader.ReadLine();
                        if (line.Trim().Length > 0)
                        {
                            fileText.AppendLine(line);
                        }
                    }
                }

                using (StreamWriter writer = new StreamWriter(CommonFunc.ActiveFile.Path, false, encoding))
                {
                    writer.Write(fileText.ToString().TrimEnd());
                }

                FileInformation newFile = new FileInformation(CommonFunc.ActiveFile.Path);
                newFile.Encode = CommonFunc.ActiveFile.Encode;
                // 删除历史记录中所有与当前文件路径相同的记录
                List<FileInformation> existFiles = CommonFunc.Config.GetFileOnlyWithPath(newFile);
                for (int i = 0; i < existFiles.Count; i++)
                {
                    CommonFunc.Config.RemoveFile(existFiles[i]);
                }
                CommonFunc.ActiveFile = newFile;
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
                SetMenuOpenHistory();
                ShowFileText();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "去空行时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region 选项

        // 主菜单“迷你模式”
        private void MenuMini_Click(object sender, RoutedEventArgs e)
        {
            this.Hide();
            CommonFunc.IsMiniStatus = true;
            miniWindow = new MiniWindow(textBoxController.GetText(), textBoxController.CaretIndex);
            int bookMark = miniWindow.MyShowDialog();
            miniWindow = null;
            CommonFunc.IsMiniStatus = false;
            CommonFunc.Timer.Interval = TimeSpan.FromSeconds(Math.Max(1, CommonFunc.Config.NormalAutoScrollInterval));
            this.Show();
            this.Activate();
            textBoxController.MoveTo(bookMark);
        }

        // 主菜单“精简模式”
        private void MenuSimpleMode_Click(object sender, RoutedEventArgs e)
        {
            ChangeSimpleMode();
        }

        // 主菜单“管理打开历史”
        private void MenuConfigOpenHistory_Click(object sender, RoutedEventArgs e)
        {
            ShowDialog(new OpenHistoryWindow());
            SetMenuOpenHistory();
        }

        // 主菜单“设置”
        private void MenuConfig_Click(object sender, RoutedEventArgs e)
        {
            if (ShowDialog(new SettingWindow()) == true)
            {
                WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
                CommonFunc.Timer.Interval = TimeSpan.FromSeconds(Math.Max(1, CommonFunc.Config.NormalAutoScrollInterval));
                txtText.Background = new SolidColorBrush(WindowHelper.ToColor(CommonFunc.Config.BackColor));
                int caret = txtText.GetFirstVisibleCharIndex();
                textBoxController.ApplyFont();
                txtText.ScrollCharToTop(caret);
            }
        }

        private void MenuIntroduction_Click(object sender, RoutedEventArgs e)
        {
            ShowDialog(new ReleaseHistoryWindow());
        }

        private void MenuInfo_Click(object sender, RoutedEventArgs e)
        {
            ShowDialog(new AboutWindow());
        }

        private void MenuHelp_Click(object sender, RoutedEventArgs e)
        {
            ShowDialog(new HelpWindow());
        }

        #endregion

        #endregion

        #region 右键菜单

        // 右键菜单“做书签”：以右键点击的位置作为书签位置
        private void MenuPopBookMark_Click(object sender, RoutedEventArgs e)
        {
            int localIndex = txtText.GetCharacterIndexFromPoint(contextMenuPoint, true);
            int index = textBoxController.CaretIndex;
            if (localIndex >= 0)
            {
                txtText.Select(localIndex, 0);
                index = textBoxController.ToGlobalIndex(localIndex);
            }
            MakeBookMark(index);
        }

        // 右键菜单“总在最上”
        private void MenuTopMost_Click(object sender, RoutedEventArgs e)
        {
            this.Topmost = menuItemTopMost.IsChecked;
        }

        #endregion

        #region 功能函数

        /// <summary>
        /// 以模态方式显示子窗口
        /// </summary>
        private bool? ShowDialog(Window dialog)
        {
            dialog.Owner = this;
            return dialog.ShowDialog();
        }

        /// <summary>
        /// 在指定位置做书签并保存
        /// </summary>
        private void MakeBookMark(int index)
        {
            if (null != CommonFunc.ActiveFile && textBoxController.IsPositionReady)
            {
                CommonFunc.ActiveFile.BookMark = index;
            }
            SaveStatus();
        }

        /// <summary>
        /// 显示文本
        /// </summary>
        private void ShowFileText()
        {
            if (null != CommonFunc.ActiveFile)
            {
                try
                {
                    textBoxController.ShowFileText();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "读取文件时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                ShowStatusBarText();
            }
        }

        /// <summary>
        /// 显示状态信息
        /// </summary>
        private void ShowStatusBarText()
        {
            if (null != CommonFunc.ActiveFile)
            {
                this.Title = Path.GetFileNameWithoutExtension(CommonFunc.ActiveFile.Path) + " - ReaderMe";
                tsslWordCount.Text = textBoxController.WordCountText;
                CheckedMenuItemByName(CommonFunc.ActiveFile.Encode);
            }
            else
            {
                this.Title = "ReaderMe";
                tsslWordCount.Text = "0";
                CheckedMenuItemByName(string.Empty);
            }
        }

        /// <summary>
        /// 显示查询窗口
        /// </summary>
        private void ShowFindWindow()
        {
            if (null != CommonFunc.ActiveFile || textBoxController.HasText)
            {
                if (!string.IsNullOrEmpty(txtText.SelectedText))
                {
                    CommonFunc.FindStatus.SelectedString = txtText.SelectedText;
                }
                FindWindow window = FindWindow.GetInstance(this);
                window.LoadStatus();
                window.Show();
                window.Activate();
            }
        }

        /// <summary>
        /// 打开一个文件，并将文件添加到配置文件中去
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        private void OpenFile(string filePath)
        {
            textBoxController.OpenFile(filePath);
            SetMenuOpenHistory();
        }

        /// <summary>
        /// 切换精简模式（隐藏菜单、状态栏与标题栏）
        /// </summary>
        private void ChangeSimpleMode()
        {
            if (this.WindowStyle != WindowStyle.None)
            {
                this.WindowStyle = WindowStyle.None;
                menuMain.Visibility = Visibility.Collapsed;
                statusBar.Visibility = Visibility.Collapsed;
                mnuItemPopSimpleMode.IsChecked = true;
                this.ShowInTaskbar = false;
            }
            else
            {
                this.WindowStyle = WindowStyle.SingleBorderWindow;
                menuMain.Visibility = Visibility.Visible;
                statusBar.Visibility = Visibility.Visible;
                mnuItemPopSimpleMode.IsChecked = false;
                this.ShowInTaskbar = true;
            }
        }

        #endregion
    }
}
