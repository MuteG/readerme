using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;
using GPSoft.Tools.ReaderMe.Logging;
using GPSoft.Tools.ReaderMe.Views;
using Microsoft.Win32;

namespace GPSoft.Tools.ReaderMe.Controller
{
    /// <summary>
    /// 当前书的章节信息：读取、自动抽取、手动编辑、导入导出。
    /// 章节按位置排序保存在平铺列表中，每次修改后立即写入 Chapters\{MD5}.json。
    /// </summary>
    public sealed class ChapterController
    {
        /// <summary>层级的上限</summary>
        public const int MaxLevel = 9;

        private readonly TextBoxController textController;
        private readonly Window owner;
        private List<Chapter> chapters = new List<Chapter>();
        // 章节信息所属的书
        private FileInformation book;
        // 没有保存过章节信息：文件加载完成后自动抽取
        private bool pendingExtract;
        private int extractId;
        private bool extracting;
        private string statusText = string.Empty;

        /// <summary>
        /// 章节列表改变时发生
        /// </summary>
        public event EventHandler ChaptersChanged;

        /// <summary>
        /// 状态文字改变时发生
        /// </summary>
        public event EventHandler StatusChanged;

        public ChapterController(TextBoxController textController, Window owner)
        {
            this.textController = textController;
            this.owner = owner;
            UpdateStatus();
        }

        #region 属性

        /// <summary>
        /// 获取按位置排序的章节列表
        /// </summary>
        public IReadOnlyList<Chapter> Chapters
        {
            get { return chapters; }
        }

        /// <summary>
        /// 获取是否有打开的书
        /// </summary>
        public bool HasBook
        {
            get { return book != null; }
        }

        /// <summary>
        /// 获取状态文字（章节数、正在抽取等）
        /// </summary>
        public string StatusText
        {
            get { return statusText; }
        }

        #endregion

        #region 切换书

        /// <summary>
        /// 文本加载状态改变时调用：切换到新打开的书，加载完成后自动抽取
        /// </summary>
        public void OnLoadStateChanged()
        {
            FileInformation active = CommonFunc.ActiveFile;
            if (!ReferenceEquals(active, book))
            {
                SetBook(active);
            }
            if (pendingExtract && book != null && !textController.IsLoading)
            {
                pendingExtract = false;
                StartExtract(false);
            }
            else if (!textController.IsLoading)
            {
                // 文件加载完成（或重新读入）后按章节显示
                ApplySections();
            }
        }

        private void SetBook(FileInformation file)
        {
            book = file;
            extractId++;
            extracting = false;
            pendingExtract = false;
            chapters = new List<Chapter>();
            if (file != null)
            {
                try
                {
                    List<Chapter> saved = ChapterStore.Load(file);
                    if (saved != null)
                    {
                        chapters = saved;
                    }
                    else
                    {
                        pendingExtract = true;
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "读取目录时发生了错误。");
                    // 文件损坏时不自动抽取，以免覆盖它
                    statusText = "读取目录失败：" + ex.Message;
                    ChaptersChanged?.Invoke(this, EventArgs.Empty);
                    StatusChanged?.Invoke(this, EventArgs.Empty);
                    return;
                }
            }
            NotifyChanged();
        }

        #endregion

        #region 自动抽取

        /// <summary>
        /// 重新自动抽取目录（会覆盖现有的章节信息）
        /// </summary>
        public void Extract()
        {
            if (!CheckBook() || extracting)
            {
                return;
            }
            if (textController.IsLoading)
            {
                MessageBox.Show(owner, "文件仍在加载中，加载完成后再抽取目录。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (chapters.Count > 0 &&
                MessageBox.Show(owner, string.Format("重新抽取将覆盖现有的 {0} 条章节信息（包括手动添加的），是否继续？", chapters.Count),
                    "自动抽取目录", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            StartExtract(true);
        }

        /// <param name="saveEmpty">没有抽取到章节时是否也保存（手动重新抽取时要覆盖原来的文件）</param>
        private void StartExtract(bool saveEmpty)
        {
            int id = ++extractId;
            FileInformation file = book;
            string text = textController.GetText();
            int length = text.Length;
            extracting = true;
            UpdateStatus();
            bool includeInline = CommonFunc.Config.ChapterInlineTitles;
            Task.Run(() => ChapterExtractor.Extract(text, includeInline)).ContinueWith(task =>
            {
                if (id != extractId || !ReferenceEquals(file, book))
                {
                    return;
                }
                extracting = false;
                if (task.IsFaulted)
                {
                    statusText = "抽取目录失败：" + task.Exception.GetBaseException().Message;
                    StatusChanged?.Invoke(this, EventArgs.Empty);
                    return;
                }
                chapters = task.Result;
                if (chapters.Count > 0 || saveEmpty)
                {
                    Save(length);
                }
                NotifyChanged();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        #endregion

        #region 手动编辑

        /// <summary>
        /// 在指定位置所在的行添加章节（弹出对话框输入标题）
        /// </summary>
        /// <param name="index">全文中的位置</param>
        /// <param name="selectedText">选中的文字，作为默认标题</param>
        public void AddAt(int index, string selectedText)
        {
            if (!CheckBook())
            {
                return;
            }
            string line = textController.GetLineAt(index, out int lineStart);
            if (line == null)
            {
                return;
            }
            string title = selectedText;
            if (string.IsNullOrWhiteSpace(title) || title.IndexOf('\n') >= 0)
            {
                title = line;
            }
            title = title.Trim(' ', '\t', '\u3000', '\r', '\n');
            if (title.Length > ChapterExtractor.MaxTitleLength)
            {
                title = title.Substring(0, ChapterExtractor.MaxTitleLength);
            }

            int existing = chapters.FindIndex(c => c.Position == lineStart);
            title = new InputDialog().MyShowDialog(owner,
                existing >= 0 ? "此处已有章节，请输入新的章节标题：" : "请输入章节标题：", title);
            if (string.IsNullOrEmpty(title))
            {
                return;
            }
            if (existing >= 0)
            {
                chapters[existing].Title = title;
            }
            else
            {
                int insertAt = FindInsertIndex(lineStart);
                chapters.Insert(insertAt, new Chapter(title, GuessLevel(title, insertAt), lineStart));
            }
            SaveAndNotify();
        }

        /// <summary>
        /// 推测手动添加的章节的层级：与已有的同类标题同级，否则与前一个章节同级
        /// </summary>
        private int GuessLevel(string title, int insertAt)
        {
            int? rank = ChapterExtractor.Classify(title);
            if (rank.HasValue)
            {
                foreach (Chapter chapter in chapters)
                {
                    if (ChapterExtractor.Classify(chapter.Title) == rank)
                    {
                        return chapter.Level;
                    }
                }
            }
            return insertAt > 0 ? chapters[insertAt - 1].Level : 1;
        }

        private int FindInsertIndex(int position)
        {
            int index = chapters.Count;
            while (index > 0 && chapters[index - 1].Position > position)
            {
                index--;
            }
            return index;
        }

        /// <summary>
        /// 重命名章节
        /// </summary>
        public void Rename(Chapter chapter)
        {
            if (chapter == null)
            {
                return;
            }
            string title = new InputDialog().MyShowDialog(owner, "请输入章节标题：", chapter.Title);
            if (!string.IsNullOrEmpty(title) && title != chapter.Title)
            {
                chapter.Title = title;
                SaveAndNotify();
            }
        }

        /// <summary>
        /// 改变章节层级
        /// </summary>
        /// <param name="chapter">章节</param>
        /// <param name="delta">-1 为升一级，1 为降一级</param>
        public void ChangeLevel(Chapter chapter, int delta)
        {
            if (chapter == null)
            {
                return;
            }
            int level = Math.Max(1, Math.Min(MaxLevel, chapter.Level + delta));
            if (level != chapter.Level)
            {
                chapter.Level = level;
                SaveAndNotify();
            }
        }

        /// <summary>
        /// 删除章节（下级章节保留），用来删掉识别错的章节
        /// </summary>
        public void Remove(IEnumerable<Chapter> toRemove)
        {
            if (toRemove == null)
            {
                return;
            }
            HashSet<Chapter> set = new HashSet<Chapter>(toRemove);
            if (set.Count > 0 && chapters.RemoveAll(set.Contains) > 0)
            {
                SaveAndNotify();
            }
        }

        /// <summary>
        /// 清空目录
        /// </summary>
        public void Clear()
        {
            if (!CheckBook() || chapters.Count == 0)
            {
                return;
            }
            if (MessageBox.Show(owner, "确定要清空当前书的全部章节信息吗？", "清空目录", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                chapters.Clear();
                SaveAndNotify();
            }
        }

        #endregion

        #region 导入导出

        /// <summary>
        /// 导入章节信息（覆盖当前的章节信息）
        /// </summary>
        public void Import()
        {
            if (!CheckBook())
            {
                return;
            }
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "目录文件|*.json|所有文件|*.*";
            if (dialog.ShowDialog(owner) != true)
            {
                return;
            }
            List<Chapter> imported;
            try
            {
                imported = ChapterStore.Read(dialog.FileName);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "导入目录时发生了错误。");
                MessageBox.Show(owner, "导入目录时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (chapters.Count > 0 &&
                MessageBox.Show(owner, string.Format("导入的 {0} 条章节信息将覆盖当前的 {1} 条章节信息，是否继续？", imported.Count, chapters.Count),
                    "导入目录", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            // 导入的同时取消正在进行的自动抽取
            extractId++;
            extracting = false;
            pendingExtract = false;
            chapters = imported;
            SaveAndNotify();
        }

        /// <summary>
        /// 导出章节信息
        /// </summary>
        public void Export()
        {
            if (!CheckBook())
            {
                return;
            }
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "目录文件|*.json";
            dialog.DefaultExt = "json";
            dialog.FileName = Path.GetFileNameWithoutExtension(book.Path) + ".目录.json";
            if (dialog.ShowDialog(owner) != true)
            {
                return;
            }
            try
            {
                ChapterStore.Write(dialog.FileName, book, chapters, textController.TextLength);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "导出目录时发生了错误。");
                MessageBox.Show(owner, "导出目录时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region 查询

        /// <summary>
        /// 查找指定位置所在的章节（最后一个位置不大于 index 的章节），没有时返回 -1
        /// </summary>
        public int FindChapterIndex(int index)
        {
            int low = 0;
            int high = chapters.Count - 1;
            int result = -1;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (chapters[mid].Position <= index)
                {
                    result = mid;
                    low = mid + 1;
                }
                else
                {
                    high = mid - 1;
                }
            }
            return result;
        }

        #endregion

        private bool CheckBook()
        {
            if (book == null)
            {
                MessageBox.Show(owner, "请先打开一本书。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
            return true;
        }

        private void SaveAndNotify()
        {
            Save(textController.TextLength);
            NotifyChanged();
        }

        private void Save(int length)
        {
            try
            {
                ChapterStore.Save(book, chapters, length);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "保存目录时发生了错误。");
                MessageBox.Show(owner, "保存目录时发生了错误：" + ex.Message, "异常", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NotifyChanged()
        {
            UpdateStatus();
            ApplySections();
            ChaptersChanged?.Invoke(this, EventArgs.Empty);
        }

        #region 按章节显示

        /// <summary>
        /// 按当前的章节信息与“按章节显示”设置，设置阅读区域显示的范围。
        /// 没有章节信息（或关闭了按章节显示、文件仍在加载）时全部显示
        /// </summary>
        public void ApplySections()
        {
            if (book == null || chapters.Count == 0 || textController.IsLoading || !CommonFunc.Config.ChapterReadingMode)
            {
                textController.SetSections(null);
                return;
            }
            textController.SetSections(BuildSections(textController.GetText(), chapters));
        }

        /// <summary>
        /// 计算各章节的正文范围：从标题之后到下一个章节标题之前；
        /// 第一个章节之前有文字时作为“卷首”
        /// </summary>
        public static List<TextSection> BuildSections(string text, IReadOnlyList<Chapter> chapters)
        {
            List<TextSection> result = new List<TextSection>(chapters.Count + 1);
            int length = text.Length;
            if (chapters.Count > 0 && Math.Min(chapters[0].Position, length) > 0
                && HasVisibleText(text, 0, Math.Min(chapters[0].Position, length)))
            {
                result.Add(new TextSection { TitleStart = 0, Start = 0, End = Math.Min(chapters[0].Position, length), Title = "卷首" });
            }
            // 上级章节的标题，用于显示“第一卷 › 第一章”
            List<Chapter> path = new List<Chapter>();
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter chapter = chapters[i];
                while (path.Count > 0 && path[path.Count - 1].Level >= chapter.Level)
                {
                    path.RemoveAt(path.Count - 1);
                }
                path.Add(chapter);

                int titleStart = Math.Min(Math.Max(0, chapter.Position), length);
                int end = i + 1 < chapters.Count ? Math.Min(Math.Max(chapters[i + 1].Position, titleStart), length) : length;
                int start = Math.Min(FindTitleEnd(text, chapter), end);
                List<string> titles = new List<string>(path.Count);
                foreach (Chapter c in path)
                {
                    titles.Add(c.Title);
                }
                result.Add(new TextSection
                {
                    TitleStart = titleStart,
                    Start = start,
                    End = end,
                    Title = string.Join(" › ", titles),
                    IsEmpty = !HasVisibleText(text, start, end),
                });
            }
            return result;
        }

        /// <summary>
        /// 找到章节标题在正文中的结束位置（标题独占一行时为下一行的行首）。
        /// 文中的文字与标题对不上（如手动改过标题）时，标题行不长就隐藏整行，否则不隐藏
        /// </summary>
        private static int FindTitleEnd(string text, Chapter chapter)
        {
            int length = text.Length;
            int i = Math.Min(Math.Max(0, chapter.Position), length);
            int position = i;
            string title = chapter.Title ?? string.Empty;
            while (i < length && IsBlank(text[i]))
            {
                i++;
            }
            int j = 0;
            bool matched = true;
            while (j < title.Length)
            {
                if (IsBlank(title[j]))
                {
                    j++;
                    continue;
                }
                while (i < length && IsBlank(text[i]))
                {
                    i++;
                }
                if (i >= length || text[i] != title[j])
                {
                    matched = false;
                    break;
                }
                i++;
                j++;
            }
            if (!matched)
            {
                int lineEnd = text.IndexOf('\n', position);
                if (lineEnd < 0)
                {
                    lineEnd = length;
                }
                return lineEnd - position <= ChapterExtractor.MaxTitleLength ? Math.Min(length, lineEnd + 1) : position;
            }
            // 标题后面的分隔符、空白，以及行尾的换行
            while (i < length && (IsBlank(text[i]) || ":：、.．·-—".IndexOf(text[i]) >= 0))
            {
                i++;
            }
            if (i < length && text[i] == '\n')
            {
                i++;
            }
            return i;
        }

        private static bool HasVisibleText(string text, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                char c = text[i];
                if (c != '\n' && !IsBlank(c))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsBlank(char c)
        {
            return c == ' ' || c == '\t' || c == '\u3000' || c == '\r' || c == '\u00A0';
        }

        #endregion

        private void UpdateStatus()
        {
            if (book == null)
            {
                statusText = "未打开文件";
            }
            else if (extracting)
            {
                statusText = "正在抽取目录…";
            }
            else if (pendingExtract)
            {
                statusText = "文件加载完成后自动抽取目录";
            }
            else if (chapters.Count == 0)
            {
                statusText = "没有章节，可手动添加";
            }
            else
            {
                statusText = string.Format("共 {0} 个章节", chapters.Count);
            }
            StatusChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
