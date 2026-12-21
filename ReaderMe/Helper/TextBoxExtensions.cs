using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GPSoft.Tools.ReaderMe.Helper
{
    /// <summary>
    /// WPF TextBox 的滚动、定位辅助方法
    /// </summary>
    public static class TextBoxExtensions
    {
        /// <summary>
        /// 获得 TextBox 内部的 ScrollViewer
        /// </summary>
        public static ScrollViewer GetScrollViewer(this TextBox textBox)
        {
            textBox.ApplyTemplate();
            ScrollViewer viewer = textBox.Template?.FindName("PART_ContentHost", textBox) as ScrollViewer;
            return viewer ?? FindDescendant<ScrollViewer>(textBox);
        }

        private static T FindDescendant<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                T result = child as T ?? FindDescendant<T>(child);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }

        /// <summary>
        /// 获得单行文字的高度
        /// </summary>
        public static double GetLineHeight(this TextBox textBox)
        {
            return Math.Ceiling(textBox.FontFamily.LineSpacing * textBox.FontSize);
        }

        /// <summary>
        /// 把行号限制在文本框现有的行数内（行数为 0 或行号无效时返回 -1）。
        /// 刚替换完文本、还没重新排版时，GetFirstVisibleLineIndex 等可能返回旧文本的行号，
        /// 直接传给 GetCharacterIndexFromLineIndex 会抛出 ArgumentOutOfRangeException
        /// </summary>
        public static int ClampLineIndex(this TextBox textBox, int line)
        {
            int lineCount = textBox.LineCount;
            if (line < 0 || lineCount <= 0)
            {
                return -1;
            }
            return Math.Min(line, lineCount - 1);
        }

        /// <summary>
        /// 获得第一个可见行的首字符索引
        /// </summary>
        public static int GetFirstVisibleCharIndex(this TextBox textBox)
        {
            int line = textBox.ClampLineIndex(textBox.GetFirstVisibleLineIndex());
            if (line < 0)
            {
                return 0;
            }
            return Math.Max(0, textBox.GetCharacterIndexFromLineIndex(line));
        }

        /// <summary>
        /// 获得第一个可见行（自动换行时为显示出来的一行）的末字符索引
        /// </summary>
        public static int GetFirstVisibleLineEndIndex(this TextBox textBox)
        {
            int line = textBox.ClampLineIndex(textBox.GetFirstVisibleLineIndex());
            if (line < 0)
            {
                return 0;
            }
            int start = Math.Max(0, textBox.GetCharacterIndexFromLineIndex(line));
            int length = textBox.GetLineLength(line);
            return Math.Max(start, start + length - 1);
        }

        /// <summary>
        /// 滚动文本，使指定字符所在的行显示在最上方
        /// </summary>
        /// <param name="textBox">文本框</param>
        /// <param name="charIndex">字符索引</param>
        public static void ScrollCharToTop(this TextBox textBox, int charIndex)
        {
            if (textBox.Text.Length == 0)
            {
                return;
            }
            charIndex = Math.Max(0, Math.Min(charIndex, textBox.Text.Length));
            textBox.UpdateLayout();
            int line = textBox.GetLineIndexFromCharacterIndex(charIndex);
            if (line < 0)
            {
                return;
            }
            ScrollLineToTop(textBox, line);
        }

        /// <summary>
        /// 滚动文本，使指定行显示在最上方
        /// </summary>
        public static void ScrollLineToTop(this TextBox textBox, int line)
        {
            textBox.UpdateLayout();
            int lineCount = textBox.LineCount;
            if (lineCount <= 0)
            {
                return;
            }
            line = Math.Max(0, Math.Min(line, lineCount - 1));
            textBox.ScrollToLine(line);
            textBox.UpdateLayout();
            ScrollViewer viewer = textBox.GetScrollViewer();
            if (viewer == null)
            {
                return;
            }
            Rect lineRect = textBox.GetRectFromCharacterIndex(textBox.GetCharacterIndexFromLineIndex(line));
            if (lineRect.IsEmpty)
            {
                return;
            }
            Point viewTop = viewer.TranslatePoint(new Point(0, 0), textBox);
            viewer.ScrollToVerticalOffset(Math.Max(0, viewer.VerticalOffset + lineRect.Top - viewTop.Y));
            textBox.UpdateLayout();
        }

        /// <summary>
        /// 按行滚动文本（正数向下，负数向上），并把光标移到第一个可见行
        /// </summary>
        public static void ScrollLines(this TextBox textBox, int rows)
        {
            int first = textBox.ClampLineIndex(textBox.GetFirstVisibleLineIndex());
            if (first < 0)
            {
                return;
            }
            ScrollLineToTop(textBox, first + rows);
            textBox.Select(textBox.GetFirstVisibleCharIndex(), 0);
        }
    }
}
