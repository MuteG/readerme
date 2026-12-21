using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using GPSoft.Tools.ReaderMe.Model;

namespace GPSoft.Tools.ReaderMe.Helper
{
    /// <summary>
    /// 根据文本中的关键字自动抽取章节目录。
    ///
    /// 一行文字被识别为标题的条件：去掉首尾空白后不超过 MaxTitleLength 个字，不含句号，
    /// 并且符合以下某种格式：
    ///   1. 关键字标题：第X部/卷/册/集/篇/章/回/话/折/幕/节，卷X、卷之X，Chapter/Part/Book/Volume/Section X；
    ///   2. 特殊标题：序章、序言、楔子、引子、前言、尾声、后记、终章、番外等；
    ///   3. 编号标题：壹、 一、 （一） Ⅰ. 1. 1.1 （1） 等只用数字表示的标题。
    ///
    /// 层级由标题的“种类”决定：关键字越大层级越高（部 > 卷 > 篇 > 章/回/话 > 节），
    /// 只有编号的标题排在关键字标题之下，按 大写中文数字 > 中文数字 > 带括号的中文数字 >
    /// 罗马数字 > 阿拉伯数字 > 多级阿拉伯数字（1.1、1.1.1）> 带括号的阿拉伯数字 排列。
    /// 文中实际出现的种类按上述顺序依次编为第 1、2、3… 级。
    /// </summary>
    public static class ChapterExtractor
    {
        /// <summary>标题行的最大长度</summary>
        public const int MaxTitleLength = 40;

        // 种类的排序值（越小层级越高）
        private const int RankPart = 10;        // 部
        private const int RankVolume = 20;      // 卷、册、集、Part、Book、Volume
        private const int RankArticle = 30;     // 篇
        private const int RankChapter = 40;     // 章、回、话、折、幕、Chapter
        private const int RankSection = 50;     // 节、Section
        private const int RankUpperCn = 60;     // 壹、
        private const int RankCn = 61;          // 一、
        private const int RankParenCn = 62;     // （一）
        private const int RankRoman = 63;       // Ⅰ. / I.
        private const int RankArabic = 64;      // 1. 1、（多级时 +级数-1，即 1.1 为 65，1.1.1 为 66）
        private const int RankParenArabic = 70; // （1）
        // 特殊标题（序章、尾声等）：与文中最高一级的标题同级
        private const int RankSpecial = -1;

        private const string CnNum = "零〇一二三四五六七八九十百千万两";
        private const string CnUpperNum = "零壹贰貳叁參肆伍陆陸柒捌玖拾佰仟萬";
        private const string AnyNum = "(?:[0-9０-９]+|[" + CnNum + CnUpperNum + "]+)";
        private const string Separators = " \t\u3000:：、.．·・-－—_";

        private static readonly Regex KeywordPattern = new Regex(
            @"^第\s*(?<num>" + AnyNum + @")\s*(?<unit>[部卷册冊集篇章回话話折幕节節])(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex VolumePattern = new Regex(
            @"^(?<unit>[卷])\s*之?\s*(?<num>" + AnyNum + @")(?<rest>(?:[\s:：、.．·]|$).*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex EnglishPattern = new Regex(
            @"^(?<unit>chapter|part|book|volume|vol\.|section)\s*(?<num>\d+|[ivxlcdm]+)\b(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private static readonly Regex SpecialPattern = new Regex(
            @"^(?:序章|序言|序幕|序|楔子|引子|引言|前言|开篇|開篇|尾声|尾聲|后记|後記|终章|終章|完本感言|番外(?:篇)?(?:\s*" + AnyNum + @")?)(?<rest>(?:[\s:：、.．·]|$).*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex UpperCnPattern = new Regex(
            @"^(?<num>[" + CnUpperNum + @"]+)\s*[、.．]\s*(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex CnPattern = new Regex(
            @"^(?<num>[" + CnNum + @"]+)\s*[、.．]\s*(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex ParenCnPattern = new Regex(
            @"^[（(]\s*(?<num>[" + CnNum + CnUpperNum + @"]+)\s*[）)]\s*(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex RomanPattern = new Regex(
            @"^(?:(?<num>[ⅠⅡⅢⅣⅤⅥⅦⅧⅨⅩⅪⅫ])\s*[、.．]?|(?<num>[IVXLC]+)\s*[、.．])\s*(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex ArabicPattern = new Regex(
            @"^(?<num>[0-9０-９]{1,3}(?:[.．][0-9０-９]{1,3})*)(?:\s*[、.．]\s*|\s+)(?<rest>\S.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex ParenArabicPattern = new Regex(
            @"^[（(]\s*(?<num>[0-9０-９]{1,3})\s*[）)]\s*(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex Spaces = new Regex(@"[\s\u3000]+", RegexOptions.Compiled);

        private sealed class Candidate
        {
            public string Title;
            public int Position;
            public int End;
            public int Rank;
            public int Number;
            // 在一行文字内部找到的标题
            public bool Inline;
        }

        // 行内标题：“第X卷/章/节…”出现在一行中间（标题与正文挤在一行、整本书没有换行等）
        private static readonly Regex InlinePattern = new Regex(
            @"第[ \t\u3000]*(?<num>" + AnyNum + @")[ \t\u3000]*(?<unit>[部卷册冊集篇章回话話节節])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        // 行内标题中，紧跟在关键字后面时说明这不是标题的字（第三章节、第二回合、第一集团…）
        private static readonly Dictionary<char, string> InlineExcludedNext = new Dictionary<char, string>
        {
            { '部', "分门队位长" },
            { '卷', "子入" },
            { '册', "子" },
            { '冊', "子" },
            { '集', "团體体合中市" },
            { '篇', "幅文章" },
            { '章', "节節程" },
            { '回', "合家来去到答应头复" },
            { '话', "题语筒" },
            { '話', "題語" },
            { '节', "课目日" },
            { '節', "課目日" },
        };

        // 行内标题的标题文字最多取多少字（从关键字之后算起）
        private const int InlineTitleMaxRest = 20;

        /// <summary>
        /// 从全文中抽取章节（按位置排序的平铺列表）
        /// </summary>
        public static List<Chapter> Extract(string text)
        {
            return Extract(text, true);
        }

        /// <summary>
        /// 从全文中抽取章节（按位置排序的平铺列表）
        /// </summary>
        /// <param name="text">全文</param>
        /// <param name="includeInline">是否识别夹在一行文字内部的“第X章”等标题</param>
        public static List<Chapter> Extract(string text, bool includeInline)
        {
            List<Candidate> candidates = new List<Candidate>();
            if (string.IsNullOrEmpty(text))
            {
                return new List<Chapter>();
            }

            int lineStart = 0;
            while (lineStart < text.Length)
            {
                int lineEnd = text.IndexOf('\n', lineStart);
                if (lineEnd < 0)
                {
                    lineEnd = text.Length;
                }
                Candidate candidate = TryParseLine(text, lineStart, lineEnd);
                if (candidate != null)
                {
                    candidates.Add(candidate);
                }
                else if (includeInline)
                {
                    FindInline(text, lineStart, lineEnd, candidates);
                }
                lineStart = lineEnd + 1;
            }

            if (includeInline)
            {
                candidates = FilterInline(candidates);
            }
            candidates = FilterKinds(candidates);
            candidates = RemoveDuplicates(text, candidates);
            return AssignLevels(candidates);
        }

        /// <summary>
        /// 在一行文字内部查找“第X卷/章/节…”。不要求关键字前面是标点或空格；
        /// 标题文字到空白、标点或 InlineTitleMaxRest 个字为止
        /// </summary>
        private static void FindInline(string text, int lineStart, int lineEnd, List<Candidate> candidates)
        {
            // 先用 IndexOf 快速跳过不含“第”的行
            int first = text.IndexOf('第', lineStart, lineEnd - lineStart);
            if (first < 0)
            {
                return;
            }
            Match match = InlinePattern.Match(text, first, lineEnd - first);
            while (match.Success)
            {
                int unitEnd = match.Index + match.Length;
                char unit = match.Groups["unit"].Value[0];
                char next = unitEnd < lineEnd ? text[unitEnd] : '\n';
                if (!(InlineExcludedNext.TryGetValue(unit, out string excluded) && excluded.IndexOf(next) >= 0))
                {
                    int titleEnd = FindInlineTitleEnd(text, unitEnd, lineEnd);
                    string title = Spaces.Replace(text.Substring(match.Index, titleEnd - match.Index), " ")
                        .TrimEnd(Separators.ToCharArray());
                    candidates.Add(new Candidate
                    {
                        Title = title,
                        Position = match.Index,
                        End = titleEnd,
                        Rank = UnitRank(match.Groups["unit"].Value),
                        Number = ParseNumber(match.Groups["num"].Value),
                        Inline = true,
                    });
                }
                match = match.NextMatch();
            }
        }

        /// <summary>
        /// 行内标题的结束位置：关键字后先跳过分隔符，然后到空白、标点、下一个“第”或最大长度为止
        /// </summary>
        private static int FindInlineTitleEnd(string text, int unitEnd, int lineEnd)
        {
            int i = unitEnd;
            // 关键字后面的分隔（“第一章 风起”“第一章：风起”）
            while (i < lineEnd && (text[i] == ' ' || text[i] == '\t' || text[i] == ':' || text[i] == '：'))
            {
                i++;
            }
            int limit = Math.Min(lineEnd, unitEnd + InlineTitleMaxRest);
            for (; i < limit; i++)
            {
                char c = text[i];
                if (c == '\u3000' || c == '\t' || c == '第' || "。！？!?，,；;…“”「」『』\"".IndexOf(c) >= 0)
                {
                    break;
                }
                if (c == ' ')
                {
                    // 标题文字之后的空格：标题到此为止
                    break;
                }
            }
            return i;
        }

        /// <summary>
        /// 行内标题必须与前后的同类标题编号衔接（前一个同类标题比它小 1，或后一个比它大 1），
        /// 以去掉“这是第一部电影”“我看完了第一章”之类的正文
        /// </summary>
        private static List<Candidate> FilterInline(List<Candidate> candidates)
        {
            List<Candidate> result = new List<Candidate>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                Candidate c = candidates[i];
                if (c.Inline)
                {
                    if (c.Number <= 0 || !(NeighborNumber(candidates, i, -1) == c.Number - 1
                        || NeighborNumber(candidates, i, 1) == c.Number + 1))
                    {
                        continue;
                    }
                    // 紧挨着的同类同号标题（标题后正文又提到“第一章”）只留一个：
                    // 优先带标题文字的，其次是前面的
                    Candidate previous = result.Count > 0 ? result[result.Count - 1] : null;
                    if (previous != null && previous.Rank == c.Rank && previous.Number == c.Number)
                    {
                        if (previous.Inline && !HasTitleText(previous) && HasTitleText(c))
                        {
                            result[result.Count - 1] = c;
                        }
                        continue;
                    }
                }
                result.Add(c);
            }
            return result;
        }

        /// <summary>
        /// 向前（direction 为 -1）或向后（1）找编号不同的同类候选，返回其编号，没有时返回 -1
        /// </summary>
        private static int NeighborNumber(List<Candidate> candidates, int index, int direction)
        {
            Candidate c = candidates[index];
            for (int i = index + direction; i >= 0 && i < candidates.Count; i += direction)
            {
                Candidate other = candidates[i];
                if (other.Rank == c.Rank && other.Number != c.Number)
                {
                    return other.Number;
                }
            }
            return -1;
        }

        /// <summary>
        /// 标题在关键字之后还有文字（“第一章 风起”而不是只有“第一章”）
        /// </summary>
        private static bool HasTitleText(Candidate c)
        {
            int unit = c.Title.IndexOfAny("部卷册冊集篇章回话話节節".ToCharArray());
            return unit >= 0 && unit + 1 < c.Title.Length;
        }

        /// <summary>
        /// 判断一段文字是否像章节标题，返回其种类的排序值（不是标题时返回 null）
        /// </summary>
        public static int? Classify(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }
            string line = title.Trim(' ', '\t', '\u3000', '\r', '\n');
            Candidate candidate = TryParse(line);
            return candidate == null ? (int?)null : candidate.Rank;
        }

        private static Candidate TryParseLine(string text, int lineStart, int lineEnd)
        {
            // 跳过首尾空白
            int start = lineStart;
            while (start < lineEnd && IsBlank(text[start]))
            {
                start++;
            }
            int end = lineEnd;
            while (end > start && IsBlank(text[end - 1]))
            {
                end--;
            }
            if (end == start || end - start > MaxTitleLength)
            {
                return null;
            }
            Candidate candidate = TryParse(text.Substring(start, end - start));
            if (candidate != null)
            {
                candidate.Position = lineStart;
                candidate.End = lineEnd;
            }
            return candidate;
        }

        private static Candidate TryParse(string line)
        {
            if (line.Length == 0 || line.Length > MaxTitleLength || line.IndexOf('。') >= 0)
            {
                return null;
            }

            Match match = KeywordPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, UnitRank(match.Groups["unit"].Value));
            }
            match = VolumePattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankVolume);
            }
            match = EnglishPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, UnitRank(match.Groups["unit"].Value.ToLowerInvariant()));
            }
            match = SpecialPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankSpecial);
            }
            match = UpperCnPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankUpperCn);
            }
            match = CnPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankCn);
            }
            match = ParenCnPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankParenCn);
            }
            match = RomanPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankRoman);
            }
            match = ArabicPattern.Match(line);
            if (match.Success)
            {
                string num = match.Groups["num"].Value;
                int depth = 1;
                foreach (char c in num)
                {
                    if (c == '.' || c == '．')
                    {
                        depth++;
                    }
                }
                return Create(line, match, RankArabic + depth - 1);
            }
            match = ParenArabicPattern.Match(line);
            if (match.Success)
            {
                return Create(line, match, RankParenArabic);
            }
            return null;
        }

        private static Candidate Create(string line, Match match, int rank)
        {
            string rest = match.Groups["rest"].Value.Trim(Separators.ToCharArray());
            // 标题部分像一句话（以逗号等结尾）时不当作标题
            if (rest.Length > 0 && "，,、；;：:".IndexOf(rest[rest.Length - 1]) >= 0)
            {
                return null;
            }
            // 只有编号的标题必须带有标题文字，且不能太像正文
            if (rank >= RankUpperCn && (rest.Length == 0 || rest.IndexOf('，') >= 0))
            {
                return null;
            }
            int number = -1;
            Group num = match.Groups["num"];
            if (num.Success)
            {
                string value = num.Value;
                int dot = value.LastIndexOfAny(new[] { '.', '．' });
                if (dot >= 0)
                {
                    value = value.Substring(dot + 1);
                }
                number = ParseNumber(value);
            }
            return new Candidate
            {
                Title = Spaces.Replace(line, " ").TrimEnd(' ', ':', '：'),
                Rank = rank,
                Number = number,
            };
        }

        private static int UnitRank(string unit)
        {
            switch (unit)
            {
                case "部":
                    return RankPart;
                case "卷":
                case "册":
                case "冊":
                case "集":
                case "part":
                case "book":
                case "volume":
                case "vol.":
                    return RankVolume;
                case "篇":
                    return RankArticle;
                case "节":
                case "節":
                case "section":
                    return RankSection;
                default:
                    // 章、回、话、話、折、幕、chapter
                    return RankChapter;
            }
        }

        /// <summary>
        /// 去掉不可信的种类：只出现一次的关键字种类，以及数量太少或编号不连续的编号种类
        /// </summary>
        private static List<Candidate> FilterKinds(List<Candidate> candidates)
        {
            Dictionary<int, List<Candidate>> kinds = new Dictionary<int, List<Candidate>>();
            foreach (Candidate c in candidates)
            {
                if (!kinds.TryGetValue(c.Rank, out List<Candidate> list))
                {
                    list = new List<Candidate>();
                    kinds.Add(c.Rank, list);
                }
                list.Add(c);
            }

            HashSet<int> accepted = new HashSet<int>();
            bool hasKeyword = false;
            foreach (KeyValuePair<int, List<Candidate>> pair in kinds)
            {
                int rank = pair.Key;
                List<Candidate> list = pair.Value;
                if (rank == RankSpecial)
                {
                    continue;
                }
                if (rank < RankUpperCn)
                {
                    // 关键字标题：“第一卷”这样的只出现一次也可能是真的（只有一卷的书），
                    // 但只出现一次的“第X章”多半是正文里的话
                    if (list.Count >= 2 || rank <= RankArticle)
                    {
                        accepted.Add(rank);
                        hasKeyword = true;
                    }
                }
                else if (list.Count >= 3 && IsMostlySequential(list))
                {
                    accepted.Add(rank);
                }
            }

            List<Candidate> result = new List<Candidate>();
            foreach (Candidate c in candidates)
            {
                if (accepted.Contains(c.Rank) || (c.Rank == RankSpecial && (hasKeyword || accepted.Count > 0)))
                {
                    result.Add(c);
                }
            }
            return result;
        }

        /// <summary>
        /// 编号大多是连续的（下一个比上一个大 1，或者从 1 重新开始）
        /// </summary>
        private static bool IsMostlySequential(List<Candidate> list)
        {
            int good = 0;
            for (int i = 1; i < list.Count; i++)
            {
                int prev = list[i - 1].Number;
                int cur = list[i].Number;
                if (cur > 0 && (cur == prev + 1 || cur == 1))
                {
                    good++;
                }
            }
            return good * 10 >= (list.Count - 1) * 6;
        }

        /// <summary>
        /// 去掉重复的标题：
        /// 文件开头的目录（大量标题紧挨在一起、后文又出现一次）以及连续出现两次的同一标题
        /// </summary>
        private static List<Candidate> RemoveDuplicates(string text, List<Candidate> candidates)
        {
            Dictionary<string, int> lastIndex = new Dictionary<string, int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                lastIndex[Normalize(candidates[i].Title)] = i;
            }
            List<Candidate> result = new List<Candidate>();
            for (int i = 0; i < candidates.Count; i++)
            {
                Candidate c = candidates[i];
                bool appearsLater = lastIndex[Normalize(c.Title)] > i;
                if (appearsLater)
                {
                    int nextStart = i + 1 < candidates.Count ? candidates[i + 1].Position : text.Length;
                    if (CountVisible(text, c.End, nextStart, 20) < 20)
                    {
                        // 与下一个标题之间几乎没有正文：是目录或重复的标题，保留后面的那个
                        continue;
                    }
                }
                // 正文开头又写了一遍标题：与上一个同级标题相同，保留前面的那个
                Candidate previous = null;
                for (int j = result.Count - 1; j >= 0; j--)
                {
                    if (result[j].Rank == c.Rank)
                    {
                        previous = result[j];
                        break;
                    }
                }
                if (previous != null && Normalize(previous.Title) == Normalize(c.Title))
                {
                    continue;
                }
                result.Add(c);
            }
            return result;
        }

        private static string Normalize(string title)
        {
            StringBuilder builder = new StringBuilder(title.Length);
            foreach (char c in title)
            {
                if (!IsBlank(c))
                {
                    builder.Append(c);
                }
            }
            return builder.ToString();
        }

        private static int CountVisible(string text, int start, int end, int limit)
        {
            int count = 0;
            for (int i = start; i < end && count < limit; i++)
            {
                if (!IsBlank(text[i]) && text[i] != '\n')
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 把出现的种类按排序值依次编为第 1、2、3… 级
        /// </summary>
        private static List<Chapter> AssignLevels(List<Candidate> candidates)
        {
            SortedSet<int> ranks = new SortedSet<int>();
            foreach (Candidate c in candidates)
            {
                if (c.Rank != RankSpecial)
                {
                    ranks.Add(c.Rank);
                }
            }
            Dictionary<int, int> levels = new Dictionary<int, int>();
            int level = 1;
            foreach (int rank in ranks)
            {
                levels[rank] = level++;
            }

            List<Chapter> result = new List<Chapter>(candidates.Count);
            foreach (Candidate c in candidates)
            {
                int chapterLevel = c.Rank == RankSpecial ? 1 : levels[c.Rank];
                result.Add(new Chapter(c.Title, chapterLevel, c.Position));
            }
            return result;
        }

        private static bool IsBlank(char c)
        {
            return c == ' ' || c == '\t' || c == '\u3000' || c == '\r' || c == '\u00A0';
        }

        #region 数字解析

        /// <summary>
        /// 解析阿拉伯数字（含全角）、中文数字（含大写）或罗马数字，无法解析时返回 -1
        /// </summary>
        public static int ParseNumber(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return -1;
            }
            char first = value[0];
            if ((first >= '0' && first <= '9') || (first >= '０' && first <= '９'))
            {
                int n = 0;
                foreach (char c in value)
                {
                    int d = c >= '０' && c <= '９' ? c - '０' : c - '0';
                    if (d < 0 || d > 9 || n > 100000000)
                    {
                        return -1;
                    }
                    n = n * 10 + d;
                }
                return n;
            }
            if (first >= 'Ⅰ' && first <= 'Ⅻ')
            {
                return first - 'Ⅰ' + 1;
            }
            if ("IVXLCDMivxlcdm".IndexOf(first) >= 0)
            {
                return ParseRoman(value.ToUpperInvariant());
            }
            return ParseChinese(value);
        }

        private static int ParseRoman(string value)
        {
            int total = 0;
            int prev = 0;
            for (int i = value.Length - 1; i >= 0; i--)
            {
                int v;
                switch (value[i])
                {
                    case 'I': v = 1; break;
                    case 'V': v = 5; break;
                    case 'X': v = 10; break;
                    case 'L': v = 50; break;
                    case 'C': v = 100; break;
                    case 'D': v = 500; break;
                    case 'M': v = 1000; break;
                    default: return -1;
                }
                total += v < prev ? -v : v;
                prev = Math.Max(prev, v);
            }
            return total;
        }

        private static int ParseChinese(string value)
        {
            int total = 0;   // 万以上的部分
            int section = 0; // 万以内的部分
            int digit = -1;
            bool onlyDigits = true;
            foreach (char c in value)
            {
                int d = ChineseDigit(c);
                if (d >= 0)
                {
                    if (digit >= 0 && onlyDigits)
                    {
                        // “一二三”“二〇一二”这样逐位书写的数字
                        section = section * 10 + digit;
                    }
                    digit = d;
                    continue;
                }
                int unit = ChineseUnit(c);
                if (unit < 0)
                {
                    return -1;
                }
                onlyDigits = false;
                if (unit == 10000)
                {
                    section += Math.Max(digit, 0);
                    total += Math.Max(section, 1) * 10000;
                    section = 0;
                }
                else
                {
                    // “十”前面没有数字时表示“一十”
                    section += (digit < 0 ? 1 : digit) * unit;
                }
                digit = -1;
            }
            if (digit >= 0)
            {
                section = onlyDigits ? section * 10 + digit : section + digit;
            }
            return total + section;
        }

        private static int ChineseDigit(char c)
        {
            switch (c)
            {
                case '零': case '〇': return 0;
                case '一': case '壹': return 1;
                case '二': case '两': case '贰': case '貳': return 2;
                case '三': case '叁': case '參': return 3;
                case '四': case '肆': return 4;
                case '五': case '伍': return 5;
                case '六': case '陆': case '陸': return 6;
                case '七': case '柒': return 7;
                case '八': case '捌': return 8;
                case '九': case '玖': return 9;
                default: return -1;
            }
        }

        private static int ChineseUnit(char c)
        {
            switch (c)
            {
                case '十': case '拾': return 10;
                case '百': case '佰': return 100;
                case '千': case '仟': return 1000;
                case '万': case '萬': return 10000;
                default: return -1;
            }
        }

        #endregion
    }
}
