namespace GPSoft.Tools.ReaderMe.Model
{
    /// <summary>
    /// 按章节显示时的一段：一个章节的正文范围（全文索引）
    /// </summary>
    public sealed class TextSection
    {
        /// <summary>章节标题在全文中的位置（标题之前没有其他章节时为 0）</summary>
        public int TitleStart { get; set; }

        /// <summary>正文开始位置（标题行之后）</summary>
        public int Start { get; set; }

        /// <summary>正文结束位置（不含，即下一个章节标题的位置）</summary>
        public int End { get; set; }

        /// <summary>显示在状态栏中的章节名（含上级章节）</summary>
        public string Title { get; set; }

        /// <summary>正文中没有文字（如紧跟着“第一章”的“第一卷”）：翻页时跳过</summary>
        public bool IsEmpty { get; set; }
    }
}
