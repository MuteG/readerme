using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Logging;

namespace GPSoft.Tools.ReaderMe.Model
{
    /// <summary>
    /// 章节信息的读写。
    /// 每本书的章节信息保存在程序目录下 Chapters 文件夹中，以文本的 MD5 命名（{MD5}.json）；
    /// 导出、导入使用同样的 JSON 格式。
    /// JSON 中的章节按层级嵌套（children），程序内部使用按位置排序的平铺列表。
    /// </summary>
    public static class ChapterStore
    {
        public const string FOLDER_NAME = "Chapters";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            // 中文保持原样，便于阅读和手工编辑
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private static string FolderPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FOLDER_NAME); }
        }

        private static string GetFilePath(string md5)
        {
            return Path.Combine(FolderPath, md5 + ".json");
        }

        /// <summary>
        /// 读取一本书保存的章节信息，没有保存过时返回 null（文件损坏时抛出异常）
        /// </summary>
        public static List<Chapter> Load(FileInformation file)
        {
            if (file == null || string.IsNullOrEmpty(file.MD5))
            {
                return null;
            }
            string path = GetFilePath(file.MD5);
            if (!File.Exists(path))
            {
                return null;
            }
            return Read(path);
        }

        /// <summary>
        /// 保存一本书的章节信息
        /// </summary>
        public static void Save(FileInformation file, List<Chapter> chapters, int length)
        {
            if (file == null || string.IsNullOrEmpty(file.MD5))
            {
                return;
            }
            Directory.CreateDirectory(FolderPath);
            Write(GetFilePath(file.MD5), file, chapters, length);
        }

        /// <summary>
        /// 文本内容改变（MD5 改变）后，让原来的章节信息跟随新的 MD5
        /// </summary>
        public static void Rename(string oldMD5, string newMD5)
        {
            if (string.IsNullOrEmpty(oldMD5) || string.IsNullOrEmpty(newMD5) || oldMD5 == newMD5)
            {
                return;
            }
            try
            {
                string oldPath = GetFilePath(oldMD5);
                string newPath = GetFilePath(newMD5);
                if (File.Exists(oldPath) && !File.Exists(newPath))
                {
                    File.Move(oldPath, newPath);
                }
            }
            catch (IOException ex)
            {
                // 改名失败时保留原文件，章节信息会在打开时重新抽取
                AppLog.Error(ex, "重命名目录文件时发生了错误。");
            }
            catch (UnauthorizedAccessException ex)
            {
                AppLog.Error(ex, "重命名目录文件时发生了错误。");
            }
        }

        /// <summary>
        /// 从 JSON 文件读取章节（导入）
        /// </summary>
        public static List<Chapter> Read(string path)
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            ChapterBook book = JsonSerializer.Deserialize<ChapterBook>(json, JsonOptions);
            if (book == null || book.Chapters == null)
            {
                throw new InvalidDataException("文件中没有章节信息。");
            }
            return Flatten(book.Chapters);
        }

        /// <summary>
        /// 把章节写入 JSON 文件（导出）
        /// </summary>
        public static void Write(string path, FileInformation file, List<Chapter> chapters, int length)
        {
            ChapterBook book = new ChapterBook
            {
                Book = file == null ? string.Empty : Path.GetFileNameWithoutExtension(file.Path),
                MD5 = file == null ? string.Empty : file.MD5,
                Length = length,
                UpdateTime = DateTime.Now.ToString(Constants.FORMAT_FILEINFO_UPDATETIME),
                Chapters = BuildTree(chapters),
            };
            string json = JsonSerializer.Serialize(book, JsonOptions);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        /// <summary>
        /// 按层级把平铺列表组织为树
        /// </summary>
        public static List<Chapter> BuildTree(List<Chapter> chapters)
        {
            List<Chapter> roots = new List<Chapter>();
            List<Chapter> stack = new List<Chapter>();
            foreach (Chapter chapter in chapters)
            {
                Chapter node = new Chapter(chapter.Title, chapter.Level, chapter.Position);
                while (stack.Count > 0 && stack[stack.Count - 1].Level >= node.Level)
                {
                    stack.RemoveAt(stack.Count - 1);
                }
                if (stack.Count == 0)
                {
                    roots.Add(node);
                }
                else
                {
                    Chapter parent = stack[stack.Count - 1];
                    if (parent.Children == null)
                    {
                        parent.Children = new List<Chapter>();
                    }
                    parent.Children.Add(node);
                }
                stack.Add(node);
            }
            return roots;
        }

        /// <summary>
        /// 把树展开为按位置排序的平铺列表。
        /// 下级章节的层级至少比上级大 1；平铺写法（只有 level、没有 children）的文件也可以读取。
        /// </summary>
        public static List<Chapter> Flatten(List<Chapter> tree)
        {
            List<Chapter> result = new List<Chapter>();
            AddNodes(result, tree, 0);
            // 稳定排序：位置相同时保持原顺序
            List<KeyValuePair<int, Chapter>> indexed = new List<KeyValuePair<int, Chapter>>(result.Count);
            for (int i = 0; i < result.Count; i++)
            {
                indexed.Add(new KeyValuePair<int, Chapter>(i, result[i]));
            }
            indexed.Sort((a, b) =>
            {
                int compare = a.Value.Position.CompareTo(b.Value.Position);
                return compare != 0 ? compare : a.Key.CompareTo(b.Key);
            });
            result.Clear();
            foreach (KeyValuePair<int, Chapter> pair in indexed)
            {
                result.Add(pair.Value);
            }
            return result;
        }

        private static void AddNodes(List<Chapter> result, List<Chapter> nodes, int parentLevel)
        {
            if (nodes == null)
            {
                return;
            }
            foreach (Chapter node in nodes)
            {
                if (node == null)
                {
                    continue;
                }
                int level = Math.Max(node.Level, parentLevel + 1);
                result.Add(new Chapter(node.Title ?? string.Empty, level, Math.Max(0, node.Position)));
                AddNodes(result, node.Children, level);
            }
        }
    }
}
