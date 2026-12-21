using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace GPSoft.Tools.ReaderMe.Model
{
    /// <summary>
    /// 正在阅读的文本。
    /// 后台线程按块解码文件并追加到这里，界面线程随时可以读取已经加载的部分；
    /// 加载完成后合并为一个字符串，之后才允许编辑。
    /// 换行统一为 \n，使字符索引与旧版（RichTextBox）保存的书签位置一致。
    /// </summary>
    public sealed class DocumentText
    {
        private const int ReadBufferSize = 64 * 1024;

        private readonly object sync = new object();
        private readonly List<string> chunks = new List<string>();
        private readonly List<int> chunkStarts = new List<int>();
        private int length;
        private string full;
        private bool isComplete;

        /// <summary>
        /// 创建一个空的、已加载完成的文档
        /// </summary>
        public static DocumentText CreateEmpty()
        {
            DocumentText doc = new DocumentText();
            doc.full = string.Empty;
            doc.isComplete = true;
            return doc;
        }

        /// <summary>
        /// 获取是否已加载完成
        /// </summary>
        public bool IsComplete
        {
            get { lock (sync) { return isComplete; } }
        }

        /// <summary>
        /// 获取已加载部分的长度（加载完成后即为全文长度）
        /// </summary>
        public int Length
        {
            get { lock (sync) { return full != null ? full.Length : length; } }
        }

        #region 后台加载

        /// <summary>
        /// 从文件中按块读取文本（在后台线程执行）
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <param name="encoding">文件编码</param>
        /// <param name="token">取消标记</param>
        /// <param name="chunkLoaded">每读入一块后调用（在后台线程中）</param>
        public void Load(string path, Encoding encoding, CancellationToken token, Action chunkLoaded)
        {
            using (StreamReader reader = new StreamReader(path, encoding, true))
            {
                char[] buffer = new char[ReadBufferSize];
                StringBuilder builder = new StringBuilder(ReadBufferSize);
                bool lastWasCR = false;
                int count;
                while ((count = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    builder.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        char c = buffer[i];
                        if (c == '\r')
                        {
                            builder.Append('\n');
                            lastWasCR = true;
                        }
                        else
                        {
                            if (c != '\n' || !lastWasCR)
                            {
                                builder.Append(c);
                            }
                            lastWasCR = false;
                        }
                    }
                    Append(builder.ToString());
                    chunkLoaded?.Invoke();
                }
            }
            lock (sync)
            {
                isComplete = true;
            }
        }

        private void Append(string chunk)
        {
            if (chunk.Length == 0)
            {
                return;
            }
            lock (sync)
            {
                chunkStarts.Add(length);
                chunks.Add(chunk);
                length += chunk.Length;
            }
        }

        #endregion

        #region 读取

        /// <summary>
        /// 加载完成后把各块合并为一个字符串
        /// </summary>
        public void Consolidate()
        {
            lock (sync)
            {
                if (full == null && isComplete)
                {
                    full = string.Concat(chunks);
                    chunks.Clear();
                    chunkStarts.Clear();
                }
            }
        }

        /// <summary>
        /// 获得全部（已加载的）文本
        /// </summary>
        public string GetText()
        {
            lock (sync)
            {
                return full ?? string.Concat(chunks);
            }
        }

        /// <summary>
        /// 获得指定范围的文本
        /// </summary>
        public string Substring(int start, int count)
        {
            lock (sync)
            {
                if (full != null)
                {
                    return full.Substring(start, count);
                }
                if (count <= 0)
                {
                    return string.Empty;
                }
                StringBuilder builder = new StringBuilder(count);
                int index = FindChunk(start);
                int offset = start - chunkStarts[index];
                while (count > 0 && index < chunks.Count)
                {
                    int take = Math.Min(count, chunks[index].Length - offset);
                    builder.Append(chunks[index], offset, take);
                    count -= take;
                    index++;
                    offset = 0;
                }
                return builder.ToString();
            }
        }

        private char CharAt(int index)
        {
            if (full != null)
            {
                return full[index];
            }
            int chunk = FindChunk(index);
            return chunks[chunk][index - chunkStarts[chunk]];
        }

        private int FindChunk(int index)
        {
            int result = chunkStarts.BinarySearch(index);
            return result >= 0 ? result : ~result - 1;
        }

        /// <summary>
        /// 从 index 向后查找行首（index 本身或其后第一个换行之后的位置），
        /// 在 maxScan 个字符内找不到时返回 index
        /// </summary>
        public int LineStartAtOrAfter(int index, int maxScan)
        {
            lock (sync)
            {
                int len = full != null ? full.Length : length;
                index = Math.Max(0, Math.Min(index, len));
                if (index == 0 || index == len || CharAt(index - 1) == '\n')
                {
                    return index;
                }
                int limit = Math.Min(len, index + maxScan);
                for (int i = index; i < limit; i++)
                {
                    if (CharAt(i) == '\n')
                    {
                        return i + 1;
                    }
                }
                return index;
            }
        }

        /// <summary>
        /// 从 index 向前查找所在行的行首，在 maxScan 个字符内找不到时返回 index
        /// </summary>
        public int LineStartAtOrBefore(int index, int maxScan)
        {
            lock (sync)
            {
                int len = full != null ? full.Length : length;
                index = Math.Max(0, Math.Min(index, len));
                int limit = Math.Max(0, index - maxScan);
                for (int i = index - 1; i >= limit; i--)
                {
                    if (CharAt(i) == '\n')
                    {
                        return i + 1;
                    }
                }
                return limit == 0 ? 0 : index;
            }
        }

        #endregion

        #region 编辑

        /// <summary>
        /// 替换指定范围的文本（仅在加载完成后可用）
        /// </summary>
        public void Replace(int start, int count, string text)
        {
            Consolidate();
            lock (sync)
            {
                if (full == null)
                {
                    throw new InvalidOperationException("文件尚未加载完成。");
                }
                full = string.Concat(full.AsSpan(0, start), text, full.AsSpan(start + count));
            }
        }

        #endregion
    }
}
