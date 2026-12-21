using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;
using Microsoft.Win32;

namespace GPSoft.Tools.ReaderMe.Controller
{
    /// <summary>
    /// 主窗口阅读区域（TextBox）的控制器
    /// </summary>
    public sealed class TextBoxController
    {
        private readonly TextBox textBox;
        private readonly Window owner;
        private HighlightAdorner highlightAdorner;

        public TextBoxController(TextBox textBox, Window owner)
        {
            this.textBox = textBox;
            this.owner = owner;
        }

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
        /// 获取光标位置（书签使用的字符索引）
        /// </summary>
        public int CaretIndex
        {
            get { return textBox.SelectionStart; }
        }

        public void LoadState()
        {
            // 文本区域设置
            textBox.Background = new SolidColorBrush(WindowHelper.ToColor(CommonFunc.Config.BackColor));
            // 字体
            ApplyFont();
            // 支持拖放打开文件
            textBox.AllowDrop = true;

            textBox.TextWrapping = 1 == CommonFunc.Config.WordWrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            textBox.IsReadOnly = CommonFunc.Config.ReadOnly;
        }

        public void SaveState()
        {
            CommonFunc.Config.WordWrap = textBox.TextWrapping == TextWrapping.NoWrap ? 0 : 1;
            CommonFunc.Config.ReadOnly = textBox.IsReadOnly;
        }

        /// <summary>
        /// 按配置文件设置字体
        /// </summary>
        public void ApplyFont()
        {
            textBox.FontFamily = new FontFamily(CommonFunc.Config.FontName);
            textBox.FontSize = WindowHelper.PointToPixel(CommonFunc.Config.FontSize);
        }

        private string GetWordCountText()
        {
            int length = textBox.Text.Length;
            int currentIndex = Math.Max(textBox.GetFirstVisibleCharIndex(), textBox.SelectionStart);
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
                        && File.Exists(filePath)
                        && MessageBox.Show(owner, "打开新文件前，是否在当位置作书签？", "确认",
                                MessageBoxButton.YesNo, MessageBoxImage.Asterisk) == MessageBoxResult.Yes)
                    {
                        CommonFunc.ActiveFile.BookMark = textBox.SelectionStart;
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

        /// <summary>
        /// 读取文件文本。
        /// 换行统一为 \n，使字符索引与旧版（RichTextBox）保存的书签位置一致。
        /// </summary>
        public static string ReadFileText(FileInformation file)
        {
            string text = File.ReadAllText(file.Path, Encoding.GetEncoding(file.Encode));
            return text.Replace("\r\n", "\n").Replace('\r', '\n');
        }

        public void ShowFileText()
        {
            if (null != CommonFunc.ActiveFile)
            {
                ApplyFont();
                textBox.Text = ReadFileText(CommonFunc.ActiveFile);
                int index = (0 == CommonFunc.ActiveFile.BookMark) ? 0 : CommonFunc.ActiveFile.BookMark - 2;
                MoveTo(index);
            }
        }

        /// <summary>
        /// 把光标移到指定位置，并把该行滚动到最上方
        /// </summary>
        public void MoveTo(int index)
        {
            index = Math.Max(0, Math.Min(index, textBox.Text.Length));
            textBox.Select(index, 0);
            textBox.ScrollCharToTop(index);
        }

        /// <summary>
        /// 保存文本
        /// </summary>
        public void SaveFile()
        {
            if (null != CommonFunc.ActiveFile)
            {
                using (StreamWriter sr = new StreamWriter(CommonFunc.ActiveFile.Path, false, Encoding.GetEncoding(CommonFunc.ActiveFile.Encode)))
                {
                    sr.Write(textBox.Text);
                }
            }
            else
            {
                SaveAsFile();
            }
        }

        /// <summary>
        /// 另存为文本
        /// </summary>
        public void SaveAsFile()
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.DefaultExt = "txt";
            saveFileDialog.Filter = "文本文件|*.txt|所有文件|*.*";
            if (saveFileDialog.ShowDialog(owner) == true)
            {
                if (null == CommonFunc.ActiveFile)
                {
                    CommonFunc.ActiveFile = new FileInformation();
                    CommonFunc.ActiveFile.Path = saveFileDialog.FileName;
                    SaveFile();
                    CommonFunc.ActiveFile = new FileInformation(saveFileDialog.FileName);
                }
                else
                {
                    CommonFunc.ActiveFile.Path = saveFileDialog.FileName;
                    SaveFile();
                }
                CommonFunc.Config.AddFile(CommonFunc.ActiveFile);
            }
        }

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
            string text = textBox.Text;
            if (status.Reverse)
            {
                status.StartIndex = 0;
                status.EndIndex = textBox.SelectionStart;
            }
            else
            {
                status.StartIndex = textBox.SelectionStart + textBox.SelectionLength;
                status.EndIndex = text.Length;
            }

            if (status.StartIndex != status.EndIndex)
            {
                int index = Find(text, status, status.StartIndex, status.EndIndex);
                if (index >= 0)
                {
                    textBox.Select(index, status.SelectedString.Length);
                    int line = textBox.GetLineIndexFromCharacterIndex(index);
                    if (line >= 0)
                    {
                        textBox.ScrollToLine(line);
                    }
                }
            }
            owner.Activate();
        }

        /// <summary>
        /// 统计所有匹配的字符串个数
        /// </summary>
        public int CountMatches()
        {
            return FindAll(textBox.Text, CommonFunc.FindStatus).Count;
        }

        /// <summary>
        /// 高亮显示所有匹配的字符串
        /// </summary>
        /// <returns>匹配到的字符串个数</returns>
        public int HighLightAll()
        {
            FindStatus status = CommonFunc.FindStatus;
            List<int> matches = FindAll(textBox.Text, status);
            HighlightAdorner adorner = GetHighlightAdorner();
            if (adorner != null)
            {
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
