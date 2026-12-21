using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;
using Microsoft.Win32;

namespace GPSoft.Tools.ReaderMe.Controller
{
    /// <summary>
    /// 主窗口阅读区域（TextBox）的控制器。
    ///
    /// 流式读取：打开文件时在后台逐块解码，书签附近的内容一读到就先显示；
    /// 文本框里只放全文的一个“窗口”，滚动到窗口边缘时再按需补充前后的内容，
    /// 窗口过大时丢弃另一端，避免大文件一次性排版造成卡顿。
    /// 对外的位置（光标、书签、查找结果）一律使用全文索引。
    /// </summary>
    public sealed class TextBoxController
    {
        // 初次显示时书签之前/之后载入的字符数
        private const int InitialBefore = 4 * 1024;
        private const int InitialAfter = 16 * 1024;
        // 每次补充的字符数
        private const int ExtendSize = 64 * 1024;
        // 文本框中最多保留的字符数
        private const int MaxWindowSize = 512 * 1024;
        // 对齐到行首时最多查找的字符数
        private const int AlignScan = 4 * 1024;
        // 后台加载时每读入多少块通知一次界面
        private const int ProgressInterval = 16;

        private readonly TextBox textBox;
        private readonly Window owner;
        private HighlightAdorner highlightAdorner;

        private DocumentText document = DocumentText.CreateEmpty();
        // 文本框内容在全文中的范围 [windowStart, windowEnd)
        private int windowStart;
        private int windowEnd;
        // 文本框中有尚未写回 document 的编辑
        private bool windowDirty;
        // 文本被编辑过、尚未保存
        private bool modified;
        // 正在以代码设置文本框内容
        private bool updatingText;
        private bool extendPending;
        private bool userReadOnly;

        // 后台加载
        private int loadId;
        private CancellationTokenSource loadCancellation;
        private bool initialShown;
        private int pendingIndex;

        /// <summary>
        /// 加载状态改变（开始加载、首屏显示、加载完成）时发生
        /// </summary>
        public event EventHandler LoadStateChanged;

        public TextBoxController(TextBox textBox, Window owner)
        {
            this.textBox = textBox;
            this.owner = owner;
            textBox.TextChanged += TextBox_TextChanged;
            textBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler(TextBox_ScrollChanged));
        }

        #region 属性

        /// <summary>
        /// 获取受控的文本框
        /// </summary>
        public TextBox TextBox
        {
            get { return textBox; }
        }

        /// <summary>
        /// 读取当前阅读进度
        /// </summary>
        public string WordCountText
        {
            get { return GetWordCountText(); }
        }

        /// <summary>
        /// 获取光标在全文中的位置（书签使用的字符索引）
        /// </summary>
        public int CaretIndex
        {
            get { return windowStart + textBox.SelectionStart; }
        }

        /// <summary>
        /// 获取是否正在后台加载文件
        /// </summary>
        public bool IsLoading
        {
            get { return !document.IsComplete; }
        }

        /// <summary>
        /// 获取当前位置是否有效（文件开始加载后、首屏显示前为 false，此时不应覆盖书签）
        /// </summary>
        public bool IsPositionReady
        {
            get { return initialShown; }
        }

        /// <summary>
        /// 获取是否有文本
        /// </summary>
        public bool HasText
        {
            get { return GetTotalLength() > 0; }
        }

        /// <summary>
        /// 获取用户设置的只读模式（加载期间文本框总是只读）
        /// </summary>
        public bool IsReadOnly
        {
            get { return userReadOnly; }
        }

        #endregion

        public void LoadState()
        {
            // 文本区域设置
            textBox.Background = new SolidColorBrush(WindowHelper.ToColor(CommonFunc.Config.BackColor));
            // 字体
            ApplyFont();
            // 支持拖放打开文件
            textBox.AllowDrop = true;

            textBox.TextWrapping = 1 == CommonFunc.Config.WordWrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            SetReadOnly(CommonFunc.Config.ReadOnly);
        }

        public void SaveState()
        {
            CommonFunc.Config.WordWrap = textBox.TextWrapping == TextWrapping.NoWrap ? 0 : 1;
            CommonFunc.Config.ReadOnly = userReadOnly;
        }

        /// <summary>
        /// 按配置文件设置字体
        /// </summary>
        public void ApplyFont()
        {
            textBox.FontFamily = new FontFamily(CommonFunc.Config.FontName);
            textBox.FontSize = WindowHelper.PointToPixel(CommonFunc.Config.FontSize);
        }

        /// <summary>
        /// 设置只读模式
        /// </summary>
        public void SetReadOnly(bool readOnly)
        {
            userReadOnly = readOnly;
            textBox.IsReadOnly = userReadOnly || IsLoading;
        }

        /// <summary>
        /// 把文本框中的位置转换为全文中的位置
        /// </summary>
        public int ToGlobalIndex(int localIndex)
        {
            return windowStart + localIndex;
        }

        /// <summary>
        /// 获取全文长度（加载中时为已加载部分的长度）
        /// </summary>
        public int TextLength
        {
            get { return GetTotalLength(); }
        }

        /// <summary>
        /// 获得全文中指定位置所在的行（只在文本框当前显示的范围内有效）
        /// </summary>
        /// <param name="index">全文中的位置</param>
        /// <param name="lineStart">该行行首在全文中的位置</param>
        /// <returns>该行的文字，位置不在显示范围内时返回 null</returns>
        public string GetLineAt(int index, out int lineStart)
        {
            string text = textBox.Text;
            int local = index - windowStart;
            lineStart = index;
            if (local < 0 || local > text.Length)
            {
                return null;
            }
            int start = local == 0 ? 0 : text.LastIndexOf('\n', local - 1) + 1;
            int end = text.IndexOf('\n', local);
            if (end < 0)
            {
                end = text.Length;
            }
            lineStart = windowStart + start;
            return text.Substring(start, end - start);
        }

        private int GetTotalLength()
        {
            return document.Length - (windowEnd - windowStart) + textBox.Text.Length;
        }

        private string GetWordCountText()
        {
            int currentIndex = windowStart + Math.Max(textBox.GetFirstVisibleCharIndex(), textBox.SelectionStart);
            if (IsLoading)
            {
                return string.Format("{0}/加载中…", currentIndex);
            }
            int length = GetTotalLength();
            return string.Format("{0}/{1}({2:#0.00}%)", currentIndex, length,
                length == 0 ? 0d : currentIndex * 100d / length);
        }

        /// <summary>
        /// 打开一个文件，并将文件添加到配置文件中去
        /// </summary>
        /// <param name="filePath">文件完整路径</param>
        public void OpenFile(string filePath)
        {
            try
            {
                FileInformation newFile = new FileInformation(filePath);
                // 获得历史记录中所有与当前文件路径相同的记录集
                List<FileInformation> existFiles = CommonFunc.Config.GetFileOnlyWithPath(newFile);
                // 获得已经获得的记录集中与当前文件MD5相同的记录
                FileInformation existFile = CommonFunc.CheckFileMD5(newFile, existFiles);
                if (existFiles.Count > 0)
                {
                    if (null == existFile)
                    {
                        StringBuilder message = new StringBuilder();
                        message.AppendLine("正在打开的文件与历史记录中的信息不符，是覆盖历史记录？");
                        message.AppendLine("如果选择“是”，将覆盖历史记录。");
                        message.AppendLine("如果选择“否”，将生成一条新记录。");
                        message.AppendLine("如果选择“取消”，将停止打开文件。");
                        MessageBoxResult dr = MessageBox.Show(owner, message.ToString(), "文件已改变", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                        switch (dr)
                        {
                            case MessageBoxResult.No:
                                CommonFunc.ActiveFile = newFile;
                                break;
                            case MessageBoxResult.Yes:
                                foreach (FileInformation info in existFiles)
                                {
                                    // 章节信息按 MD5 保存，跟随新的 MD5
                                    ChapterStore.Rename(info.MD5, newFile.MD5);
                                    info.MD5 = newFile.MD5;
                                }
                                CommonFunc.ActiveFile = existFiles[0];
                                CommonFunc.ActiveFile.UpdateTime = newFile.UpdateTime;
                                break;
                            default:
                                return;
                        }
                    }
                    else
                    {
                        CommonFunc.ActiveFile = existFile;
                    }
                }
                else // 新的文件
                {
                    if (CommonFunc.ActiveFile != null
                        && IsPositionReady
                        && File.Exists(filePath)
                        && MessageBox.Show(owner, "打开新文件前，是否在当位置作书签？", "确认",
                                MessageBoxButton.YesNo, MessageBoxImage.Asterisk) == MessageBoxResult.Yes)
                    {
                        CommonFunc.ActiveFile.BookMark = CaretIndex;
                        CommonFunc.ActiveFile.UpdateTime = DateTime.Now.ToString(Constants.FORMAT_FILEINFO_UPDATETIME);
                        CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
                    }
                    CommonFunc.ActiveFile = newFile;
                }
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
            }
            catch
            {
                MessageBox.Show(owner, "打开文件时发生了错误。", "异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region 流式读取

        /// <summary>
        /// 显示当前文件：后台开始读取，书签附近的内容读到后立即显示
        /// </summary>
        public void ShowFileText()
        {
            FileInformation file = CommonFunc.ActiveFile;
            if (null == file)
            {
                return;
            }
            Encoding encoding = Encoding.GetEncoding(file.Encode);
            string path = file.Path;

            ResetDocument(new DocumentText());
            ApplyFont();
            pendingIndex = (0 == file.BookMark) ? 0 : file.BookMark - 2;
            int target = Math.Max(0, pendingIndex);

            int id = loadId;
            DocumentText doc = document;
            CancellationToken token = loadCancellation.Token;
            LoadStateChanged?.Invoke(this, EventArgs.Empty);

            Task.Run(() =>
            {
                try
                {
                    int chunkCount = 0;
                    bool initialPosted = false;
                    doc.Load(path, encoding, token, () =>
                    {
                        chunkCount++;
                        if (!initialPosted && doc.Length >= target + InitialAfter)
                        {
                            initialPosted = true;
                            Post(id, ShowInitialWindow);
                        }
                        else if (chunkCount % ProgressInterval == 0)
                        {
                            Post(id, OnLoadProgress);
                        }
                    });
                    Post(id, OnLoadCompleted);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    Post(id, () => OnLoadFailed(ex));
                }
            });
        }

        /// <summary>
        /// 关闭当前文本
        /// </summary>
        public void CloseDocument()
        {
            ResetDocument(DocumentText.CreateEmpty());
            LoadStateChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 停止后台读取
        /// </summary>
        public void CancelLoad()
        {
            loadId++;
            if (loadCancellation != null)
            {
                loadCancellation.Cancel();
                loadCancellation.Dispose();
                loadCancellation = null;
            }
        }

        private void ResetDocument(DocumentText newDocument)
        {
            CancelLoad();
            loadCancellation = new CancellationTokenSource();
            document = newDocument;
            initialShown = newDocument.IsComplete;
            windowStart = 0;
            windowEnd = 0;
            windowDirty = false;
            modified = false;
            ClearAllHighLight();
            SetTextBoxText(string.Empty);
            SetReadOnly(userReadOnly);
        }

        private void Post(int id, Action action)
        {
            textBox.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (id == loadId)
                {
                    action();
                }
            }));
        }

        // 书签附近的内容已经读到：立即显示
        private void ShowInitialWindow()
        {
            if (initialShown)
            {
                return;
            }
            initialShown = true;
            int length = document.Length;
            int target = Math.Max(0, Math.Min(pendingIndex, length));
            int start = Math.Max(0, target - InitialBefore);
            start = document.LineStartAtOrAfter(start, target - start);
            int end = document.LineStartAtOrAfter(Math.Min(length, target + InitialAfter), AlignScan);
            SetWindow(start, end, target, target, 0);
            LoadStateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnLoadProgress()
        {
            if (initialShown)
            {
                ScheduleCheckWindow();
            }
        }

        private void OnLoadCompleted()
        {
            document.Consolidate();
            if (!initialShown)
            {
                ShowInitialWindow();
            }
            SetReadOnly(userReadOnly);
            LoadStateChanged?.Invoke(this, EventArgs.Empty);
            ScheduleCheckWindow();
        }

        private void OnLoadFailed(Exception ex)
        {
            ResetDocument(DocumentText.CreateEmpty());
            LoadStateChanged?.Invoke(this, EventArgs.Empty);
            MessageBox.Show(owner, "读取文件时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        #endregion

        #region 文本窗口

        private void SetTextBoxText(string text)
        {
            updatingText = true;
            try
            {
                textBox.Text = text;
            }
            finally
            {
                updatingText = false;
            }
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (updatingText)
            {
                return;
            }
            // 用户编辑了文本
            windowDirty = true;
            modified = true;
            ClearAllHighLight();
        }

        private void TextBox_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (!updatingText && (e.VerticalChange != 0 || e.ExtentHeightChange != 0 || e.ViewportHeightChange != 0))
            {
                ScheduleCheckWindow();
            }
        }

        /// <summary>
        /// 把文本框中的编辑写回全文
        /// </summary>
        private void SyncBack()
        {
            if (!windowDirty)
            {
                return;
            }
            document.Replace(windowStart, windowEnd - windowStart, textBox.Text);
            windowEnd = windowStart + textBox.Text.Length;
            windowDirty = false;
        }

        /// <summary>
        /// 设置文本框显示的范围
        /// </summary>
        /// <param name="start">起始位置（全文索引）</param>
        /// <param name="end">结束位置（全文索引，不含）</param>
        /// <param name="top">显示在最上方的位置（全文索引）</param>
        /// <param name="selectionStart">选择起点（全文索引）</param>
        /// <param name="selectionLength">选择长度</param>
        private void SetWindow(int start, int end, int top, int selectionStart, int selectionLength)
        {
            SyncBack();
            SetTextBoxText(document.Substring(start, end - start));
            windowStart = start;
            windowEnd = end;
            if (highlightAdorner != null)
            {
                highlightAdorner.Offset = windowStart;
            }

            int length = end - start;
            int localSelection = selectionStart - start;
            if (localSelection >= 0 && localSelection + selectionLength <= length)
            {
                textBox.Select(localSelection, selectionLength);
            }
            else
            {
                textBox.Select(Math.Max(0, Math.Min(top - start, length)), 0);
            }
            updatingText = true;
            try
            {
                textBox.ScrollCharToTop(Math.Max(0, Math.Min(top - start, length)));
            }
            finally
            {
                updatingText = false;
            }
        }

        private void ScheduleCheckWindow()
        {
            if (extendPending)
            {
                return;
            }
            extendPending = true;
            textBox.Dispatcher.BeginInvoke(new Action(() =>
            {
                extendPending = false;
                CheckWindow();
            }), DispatcherPriority.Background);
        }

        /// <summary>
        /// 滚动到窗口边缘附近时补充前后的内容
        /// </summary>
        private void CheckWindow()
        {
            if (!initialShown || updatingText)
            {
                return;
            }
            ScrollViewer viewer = textBox.GetScrollViewer();
            if (viewer == null || viewer.ViewportHeight <= 0)
            {
                return;
            }
            int length = document.Length;
            bool nearBottom = viewer.VerticalOffset + viewer.ViewportHeight * 3 >= viewer.ExtentHeight;
            bool nearTop = viewer.VerticalOffset <= viewer.ViewportHeight * 2;
            if (nearBottom && windowEnd < length)
            {
                ExtendEnd();
            }
            else if (nearTop && windowStart > 0)
            {
                ExtendStart();
            }
        }

        private void ExtendEnd()
        {
            SyncBack();
            int top = windowStart + textBox.GetFirstVisibleCharIndex();
            int selectionStart = CaretIndex;
            int selectionLength = textBox.SelectionLength;
            int length = document.Length;

            int end = document.LineStartAtOrAfter(Math.Min(length, windowEnd + ExtendSize), AlignScan);
            if (end <= windowEnd)
            {
                end = length;
            }
            int start = windowStart;
            if (end - start > MaxWindowSize)
            {
                start = document.LineStartAtOrAfter(end - MaxWindowSize, AlignScan);
                start = Math.Min(start, document.LineStartAtOrBefore(top, AlignScan));
            }
            SetWindow(start, end, top, selectionStart, selectionLength);
        }

        private void ExtendStart()
        {
            SyncBack();
            int top = windowStart + textBox.GetFirstVisibleCharIndex();
            int selectionStart = CaretIndex;
            int selectionLength = textBox.SelectionLength;

            int start = document.LineStartAtOrBefore(Math.Max(0, windowStart - ExtendSize), AlignScan);
            if (start >= windowStart)
            {
                start = 0;
            }
            int end = windowEnd;
            if (end - start > MaxWindowSize)
            {
                end = document.LineStartAtOrAfter(start + MaxWindowSize, AlignScan);
                end = Math.Max(end, Math.Min(windowEnd, top + ExtendSize));
            }
            SetWindow(start, end, top, selectionStart, selectionLength);
        }

        /// <summary>
        /// 把光标移到指定位置（全文索引），并把该行滚动到最上方
        /// </summary>
        /// <param name="index">位置</param>
        /// <param name="selectionLength">选择长度</param>
        public void MoveTo(int index, int selectionLength = 0)
        {
            if (!initialShown)
            {
                pendingIndex = index;
                return;
            }
            SyncBack();
            int length = document.Length;
            index = Math.Max(0, Math.Min(index, length));
            if (index >= windowStart && index + selectionLength <= windowEnd)
            {
                textBox.Select(index - windowStart, selectionLength);
                textBox.ScrollCharToTop(index - windowStart);
                return;
            }
            int start = Math.Max(0, index - InitialBefore);
            start = document.LineStartAtOrAfter(start, index - start);
            int end = document.LineStartAtOrAfter(Math.Min(length, index + selectionLength + ExtendSize), AlignScan);
            SetWindow(start, end, index, index, selectionLength);
        }

        /// <summary>
        /// 获得全文（加载中时为已加载的部分）
        /// </summary>
        public string GetText()
        {
            if (!IsLoading)
            {
                SyncBack();
            }
            return document.GetText();
        }

        #endregion

        #region 保存

        /// <summary>
        /// 保存文本（只有编辑过才写入文件）
        /// </summary>
        public void SaveFile()
        {
            if (null == CommonFunc.ActiveFile)
            {
                SaveAsFile();
            }
            else if (modified)
            {
                WriteFile(CommonFunc.ActiveFile.Path, CommonFunc.ActiveFile.Encode);
            }
        }

        private bool CheckLoaded()
        {
            if (IsLoading)
            {
                MessageBox.Show(owner, "文件仍在加载中，请稍后再保存。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
            return true;
        }

        private void WriteFile(string path, string encodingName)
        {
            if (!CheckLoaded())
            {
                return;
            }
            using (StreamWriter writer = new StreamWriter(path, false, Encoding.GetEncoding(encodingName)))
            {
                writer.Write(GetText());
            }
            modified = false;
        }

        /// <summary>
        /// 另存为文本
        /// </summary>
        public void SaveAsFile()
        {
            if (!CheckLoaded())
            {
                return;
            }
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.DefaultExt = "txt";
            saveFileDialog.Filter = "文本文件|*.txt|所有文件|*.*";
            if (saveFileDialog.ShowDialog(owner) == true)
            {
                if (null == CommonFunc.ActiveFile)
                {
                    FileInformation newFile = new FileInformation();
                    WriteFile(saveFileDialog.FileName, newFile.Encode);
                    CommonFunc.ActiveFile = new FileInformation(saveFileDialog.FileName);
                }
                else
                {
                    CommonFunc.ActiveFile.Path = saveFileDialog.FileName;
                    WriteFile(CommonFunc.ActiveFile.Path, CommonFunc.ActiveFile.Encode);
                }
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
            }
        }

        #endregion

        /// <summary>
        /// 跳转到书签位置
        /// </summary>
        public void JumpToBookMark()
        {
            if (null != CommonFunc.ActiveFile)
            {
                MoveTo(CommonFunc.ActiveFile.BookMark);
            }
        }

        #region 字符串查找

        /// <summary>
        /// 查找匹配到的下一个字符串
        /// </summary>
        public void FindNext()
        {
            FindStatus status = CommonFunc.FindStatus;
            if (string.IsNullOrEmpty(status.SelectedString))
            {
                return;
            }
            string text = GetText();
            int selectionStart = Math.Min(CaretIndex, text.Length);
            if (status.Reverse)
            {
                status.StartIndex = 0;
                status.EndIndex = selectionStart;
            }
            else
            {
                status.StartIndex = Math.Min(text.Length, selectionStart + textBox.SelectionLength);
                status.EndIndex = text.Length;
            }

            if (status.StartIndex != status.EndIndex)
            {
                int index = Find(text, status, status.StartIndex, status.EndIndex);
                if (index >= 0)
                {
                    MoveTo(index, status.SelectedString.Length);
                }
            }
            owner.Activate();
        }

        /// <summary>
        /// 统计所有匹配的字符串个数
        /// </summary>
        public int CountMatches()
        {
            return FindAll(GetText(), CommonFunc.FindStatus).Count;
        }

        /// <summary>
        /// 高亮显示所有匹配的字符串
        /// </summary>
        /// <returns>匹配到的字符串个数</returns>
        public int HighLightAll()
        {
            FindStatus status = CommonFunc.FindStatus;
            List<int> matches = FindAll(GetText(), status);
            HighlightAdorner adorner = GetHighlightAdorner();
            if (adorner != null)
            {
                adorner.Offset = windowStart;
                adorner.SetMatches(matches, status.SelectedString.Length);
            }
            return matches.Count;
        }

        /// <summary>
        /// 取消所有高亮的字符串
        /// </summary>
        public void ClearAllHighLight()
        {
            if (highlightAdorner != null)
            {
                highlightAdorner.Clear();
            }
        }

        private HighlightAdorner GetHighlightAdorner()
        {
            if (highlightAdorner == null)
            {
                AdornerLayer layer = AdornerLayer.GetAdornerLayer(textBox);
                if (layer == null)
                {
                    return null;
                }
                highlightAdorner = new HighlightAdorner(textBox);
                layer.Add(highlightAdorner);
            }
            return highlightAdorner;
        }

        /// <summary>
        /// 在 [start, end) 范围内查找，返回匹配位置，找不到返回 -1
        /// </summary>
        public static int Find(string text, FindStatus status, int start, int end)
        {
            string word = status.SelectedString;
            StringComparison comparison = status.MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            if (string.IsNullOrEmpty(word) || end - start < word.Length)
            {
                return -1;
            }
            if (status.Reverse)
            {
                int index = end - word.Length;
                while (index >= start)
                {
                    index = text.LastIndexOf(word, index + word.Length - 1, index + word.Length - start, comparison);
                    if (index < 0)
                    {
                        return -1;
                    }
                    if (!status.WholeWord || IsWholeWord(text, index, word.Length))
                    {
                        return index;
                    }
                    index--;
                }
            }
            else
            {
                int index = start;
                while (index <= end - word.Length)
                {
                    index = text.IndexOf(word, index, end - index, comparison);
                    if (index < 0)
                    {
                        return -1;
                    }
                    if (!status.WholeWord || IsWholeWord(text, index, word.Length))
                    {
                        return index;
                    }
                    index++;
                }
            }
            return -1;
        }

        /// <summary>
        /// 查找所有匹配项的起始位置
        /// </summary>
        public static List<int> FindAll(string text, FindStatus status)
        {
            List<int> result = new List<int>();
            if (string.IsNullOrEmpty(status.SelectedString))
            {
                return result;
            }
            FindStatus forward = new FindStatus(status);
            forward.Reverse = false;
            int index = 0;
            while ((index = Find(text, forward, index, text.Length)) >= 0)
            {
                result.Add(index);
                index += status.SelectedString.Length;
            }
            return result;
        }

        private static bool IsWholeWord(string text, int index, int length)
        {
            bool startOk = index == 0 || !IsWordChar(text[index - 1]);
            bool endOk = index + length >= text.Length || !IsWordChar(text[index + length]);
            return startOk && endOk;
        }

        private static bool IsWordChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }

        #endregion
    }
}
