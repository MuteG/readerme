using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace GPSoft.Tools.ReaderMe.Helper
{
    /// <summary>
    /// 在 TextBox 上方绘制“查找全部”的高亮背景。
    /// WPF 的 TextBox 只支持纯文本，无法给部分文字设置背景色，因此用装饰层绘制。
    /// 只绘制可见区域内的匹配项，大文件也不会卡顿。
    /// </summary>
    public sealed class HighlightAdorner : Adorner
    {
        private static readonly Brush HighlightBrush = CreateBrush();

        private readonly TextBox textBox;
        private List<int> matches = new List<int>();
        private int matchLength;
        private int offset;

        private static Brush CreateBrush()
        {
            SolidColorBrush brush = new SolidColorBrush(Color.FromArgb(0x90, 0x32, 0xCD, 0x32)); // LimeGreen
            brush.Freeze();
            return brush;
        }

        public HighlightAdorner(TextBox textBox) : base(textBox)
        {
            this.textBox = textBox;
            IsHitTestVisible = false;
            textBox.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((s, e) => InvalidateVisual()));
            textBox.SizeChanged += (s, e) => InvalidateVisual();
        }

        /// <summary>
        /// 获取或设置文本框内容在全文中的起始位置（匹配项使用全文索引）
        /// </summary>
        public int Offset
        {
            get { return offset; }
            set
            {
                offset = value;
                InvalidateVisual();
            }
        }

        /// <summary>
        /// 获取是否存在高亮的匹配项
        /// </summary>
        public bool HasMatches
        {
            get { return matches.Count > 0; }
        }

        /// <summary>
        /// 设置要高亮的匹配项
        /// </summary>
        /// <param name="starts">各匹配项在全文中的起始索引（升序）</param>
        /// <param name="length">匹配文字的长度</param>
        public void SetMatches(List<int> starts, int length)
        {
            matches = starts ?? new List<int>();
            matchLength = length;
            InvalidateVisual();
        }

        /// <summary>
        /// 清除全部高亮
        /// </summary>
        public void Clear()
        {
            if (matches.Count > 0)
            {
                matches = new List<int>();
                InvalidateVisual();
            }
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            if (matches.Count == 0 || matchLength <= 0 || textBox.Text.Length == 0)
            {
                return;
            }
            int firstLine = textBox.ClampLineIndex(textBox.GetFirstVisibleLineIndex());
            int lastLine = textBox.ClampLineIndex(textBox.GetLastVisibleLineIndex());
            if (firstLine < 0 || lastLine < 0)
            {
                return;
            }
            int visibleStart = textBox.GetCharacterIndexFromLineIndex(firstLine) + offset;
            int visibleEnd = textBox.GetCharacterIndexFromLineIndex(lastLine) + textBox.GetLineLength(lastLine) + offset;

            ScrollViewer viewer = textBox.GetScrollViewer();
            if (viewer != null)
            {
                Point origin = viewer.TranslatePoint(new Point(0, 0), textBox);
                drawingContext.PushClip(new RectangleGeometry(new Rect(origin, new Size(viewer.ViewportWidth, viewer.ViewportHeight))));
            }

            // 二分查找第一个可能可见的匹配项
            int index = matches.BinarySearch(Math.Max(0, visibleStart - matchLength));
            if (index < 0)
            {
                index = ~index;
            }
            for (; index < matches.Count && matches[index] <= visibleEnd; index++)
            {
                DrawMatch(drawingContext, matches[index] - offset);
            }

            if (viewer != null)
            {
                drawingContext.Pop();
            }
        }

        private void DrawMatch(DrawingContext dc, int start)
        {
            int end = Math.Min(start + matchLength, textBox.Text.Length);
            Rect current = Rect.Empty;
            for (int i = Math.Max(0, start); i < end; i++)
            {
                Rect leading = textBox.GetRectFromCharacterIndex(i);
                Rect trailing = textBox.GetRectFromCharacterIndex(i, true);
                if (leading.IsEmpty || trailing.IsEmpty)
                {
                    continue;
                }
                Rect charRect = new Rect(new Point(leading.Left, leading.Top), new Point(Math.Max(leading.Left, trailing.Left), leading.Bottom));
                if (!current.IsEmpty && Math.Abs(current.Top - charRect.Top) < 0.5)
                {
                    current.Union(charRect);
                }
                else
                {
                    if (!current.IsEmpty)
                    {
                        dc.DrawRectangle(HighlightBrush, null, current);
                    }
                    current = charRect;
                }
            }
            if (!current.IsEmpty)
            {
                dc.DrawRectangle(HighlightBrush, null, current);
            }
        }
    }
}
