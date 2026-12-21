using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GPSoft.Tools.ReaderMe.Model
{
    /// <summary>
    /// 一条章节信息
    /// </summary>
    public sealed class Chapter
    {
        /// <summary>章节标题</summary>
        public string Title { get; set; }

        /// <summary>层级，从 1 开始（1 为最高层，如“卷”；2 为其下一层，如“章”）</summary>
        public int Level { get; set; } = 1;

        /// <summary>章节所在行的行首在全文中的位置（字符索引，换行算一个字符，与书签相同）</summary>
        public int Position { get; set; }

        /// <summary>下级章节（只在 JSON 文件中使用，程序内部使用按位置排序的平铺列表）</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<Chapter> Children { get; set; }

        public Chapter()
        {
        }

        public Chapter(string title, int level, int position)
        {
            Title = title;
            Level = level;
            Position = position;
        }
    }

    /// <summary>
    /// 一本书的章节信息（即保存的 JSON 文件的内容）
    /// </summary>
    public sealed class ChapterBook
    {
        /// <summary>文件格式版本</summary>
        public int Version { get; set; } = 1;

        /// <summary>书名（文件名，不含扩展名）</summary>
        public string Book { get; set; }

        /// <summary>文本文件的 MD5，用于把章节信息与文本对应起来</summary>
        [JsonPropertyName("md5")]
        public string MD5 { get; set; }

        /// <summary>文本总字数</summary>
        public int Length { get; set; }

        /// <summary>最后更新时间</summary>
        public string UpdateTime { get; set; }

        /// <summary>章节树</summary>
        public List<Chapter> Chapters { get; set; } = new List<Chapter>();
    }
}
