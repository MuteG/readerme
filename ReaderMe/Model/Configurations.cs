using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Logging;

namespace GPSoft.Tools.ReaderMe.Model
{
    /// <summary>
    /// 配置文件（ReaderMe.json）中保存的数据
    /// </summary>
    public sealed class ConfigData
    {
        public string LogPath { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Top { get; set; }
        public int Left { get; set; }
        public int Opacity { get; set; }
        public int MiniWidth { get; set; }
        public int MiniTop { get; set; }
        public int MiniLeft { get; set; }
        public int IsDebug { get; set; }
        public int WordWrap { get; set; }
        public int NormalAutoScrollInterval { get; set; } = Constants.DEFAULT_AUTOSCROLL_INTERVAL;
        public int NormalAutoScrollRows { get; set; } = Constants.DEFAULT_AUTOSCROLL_ROWS;
        public int MiniAutoScrollInterval { get; set; } = Constants.DEFAULT_AUTOSCROLL_INTERVAL;
        public int MiniAutoScrollRows { get; set; } = Constants.DEFAULT_AUTOSCROLL_ROWS;
        public string FontName { get; set; } = "NSimSun";
        public int FontSize { get; set; } = 12;
        public bool ReadOnly { get; set; } = true;
        /// <summary>阅读窗口背景色（ARGB），默认白色</summary>
        public int BackColor { get; set; } = unchecked((int)0xFFFFFFFF);
        /// <summary>目录面板是否固定显示</summary>
        public bool ChapterPanelPinned { get; set; }
        /// <summary>目录面板宽度</summary>
        public int ChapterPanelWidth { get; set; } = 200;
        /// <summary>自动抽取目录时是否识别夹在一行文字内部的标题</summary>
        public bool ChapterInlineTitles { get; set; } = true;
        /// <summary>有章节信息时是否按章节显示（只显示当前章节的正文）</summary>
        public bool ChapterReadingMode { get; set; } = true;
        public List<FileInformation> Files { get; set; } = new List<FileInformation>();
    }

    /// <summary>
    /// 程序配置。保存在程序目录下的 ReaderMe.json 中，每次修改后立即写入文件。
    /// 首次运行时如果存在旧版的 ReaderMe.xml，会自动导入其中的设置与阅读记录。
    /// </summary>
    public class Configurations
    {
        public const string CONFIG_FILE_NAME = "ReaderMe.json";
        public const string LEGACY_CONFIG_FILE_NAME = "ReaderMe.xml";
        /// <summary>
        /// 默认日志目录：程序所在目录下的 log 文件夹
        /// </summary>
        public const string DEFAULT_LOG_PATH = "log";

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            // 中文路径等保持原样，便于阅读
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private static Configurations m_ConfigInstance = null;

        private readonly string m_FilePath;
        private ConfigData m_Data;

        private Configurations(string filePath)
        {
            m_FilePath = filePath;
            Load();
        }

        public static Configurations GetInstance()
        {
            if (null == m_ConfigInstance)
            {
                string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, CONFIG_FILE_NAME);
                m_ConfigInstance = new Configurations(filePath);
            }
            return m_ConfigInstance;
        }

        #region 变量声明

        private List<FileInformation> m_FileInfoList
        {
            get { return m_Data.Files; }
        }

        #endregion

        #region 属性

        /// <summary>
        /// 获取或者设置文本文件信息记录列表
        /// </summary>
        public List<FileInformation> FileInfoList
        {
            get { return m_Data.Files; }
            set
            {
                m_Data.Files = value ?? new List<FileInformation>();
                Save();
            }
        }

        /// <summary>
        /// 获取或者设置文件是否只读
        /// </summary>
        public bool ReadOnly
        {
            get { return m_Data.ReadOnly; }
            set { m_Data.ReadOnly = value; Save(); }
        }

        /// <summary>
        /// 获取日志路径（相对路径以程序所在目录为基准）
        /// </summary>
        public string LogPath
        {
            get { return m_Data.LogPath; }
        }

        /// <summary>
        /// 获取或者设置阅读窗口背景色
        /// </summary>
        public int BackColor
        {
            get { return m_Data.BackColor; }
            set { m_Data.BackColor = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置目录面板是否固定显示
        /// </summary>
        public bool ChapterPanelPinned
        {
            get { return m_Data.ChapterPanelPinned; }
            set { m_Data.ChapterPanelPinned = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置自动抽取目录时是否识别行内标题
        /// </summary>
        public bool ChapterInlineTitles
        {
            get { return m_Data.ChapterInlineTitles; }
            set { m_Data.ChapterInlineTitles = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置是否按章节显示
        /// </summary>
        public bool ChapterReadingMode
        {
            get { return m_Data.ChapterReadingMode; }
            set { m_Data.ChapterReadingMode = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置目录面板宽度
        /// </summary>
        public int ChapterPanelWidth
        {
            get { return m_Data.ChapterPanelWidth; }
            set { m_Data.ChapterPanelWidth = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置主窗体宽度
        /// </summary>
        public int Width
        {
            get { return m_Data.Width; }
            set { m_Data.Width = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置主窗体高度
        /// </summary>
        public int Height
        {
            get { return m_Data.Height; }
            set { m_Data.Height = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置主窗体左上角Y坐标
        /// </summary>
        public int Top
        {
            get { return m_Data.Top; }
            set { m_Data.Top = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置主窗体左上角X坐标
        /// </summary>
        public int Left
        {
            get { return m_Data.Left; }
            set { m_Data.Left = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置迷你窗体宽度
        /// </summary>
        public int MiniWidth
        {
            get { return m_Data.MiniWidth; }
            set { m_Data.MiniWidth = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置迷你窗体左上角Y坐标
        /// </summary>
        public int MiniTop
        {
            get { return m_Data.MiniTop; }
            set { m_Data.MiniTop = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置迷你窗体左上角X坐标
        /// </summary>
        public int MiniLeft
        {
            get { return m_Data.MiniLeft; }
            set { m_Data.MiniLeft = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置透明度
        /// </summary>
        public int Opacity
        {
            get { return m_Data.Opacity; }
            set { m_Data.Opacity = Math.Max(0, Math.Min(100, value)); Save(); }
        }

        /// <summary>
        /// 获取是否是调试状态
        /// </summary>
        public int IsDebug
        {
            get { return m_Data.IsDebug; }
        }

        /// <summary>
        /// 获取或者设置通常模式下自动滚动的时间间隔（秒）
        /// </summary>
        public int NormalAutoScrollInterval
        {
            get { return m_Data.NormalAutoScrollInterval; }
            set { m_Data.NormalAutoScrollInterval = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置通常模式下自动滚动的距离（行数）
        /// </summary>
        public int NormalAutoScrollRows
        {
            get { return m_Data.NormalAutoScrollRows; }
            set { m_Data.NormalAutoScrollRows = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置迷你模式下自动滚动的时间间隔（秒）
        /// </summary>
        public int MiniAutoScrollInterval
        {
            get { return m_Data.MiniAutoScrollInterval; }
            set { m_Data.MiniAutoScrollInterval = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置迷你模式下自动滚动的距离（行数）
        /// </summary>
        public int MiniAutoScrollRows
        {
            get { return m_Data.MiniAutoScrollRows; }
            set { m_Data.MiniAutoScrollRows = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置是否自动换行
        /// </summary>
        public int WordWrap
        {
            get { return m_Data.WordWrap; }
            set { m_Data.WordWrap = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置文字大小
        /// </summary>
        public int FontSize
        {
            get { return m_Data.FontSize; }
            set { m_Data.FontSize = value; Save(); }
        }

        /// <summary>
        /// 获取或者设置文字字体
        /// </summary>
        public string FontName
        {
            get { return m_Data.FontName; }
            set { m_Data.FontName = value; Save(); }
        }

        #endregion

        #region 功能函数

        /// <summary>
        /// 读取配置文件。JSON 不存在时尝试导入旧版 XML 配置，并补全默认值。
        /// </summary>
        private void Load()
        {
            ConfigData data = null;
            if (File.Exists(m_FilePath))
            {
                try
                {
                    data = JsonSerializer.Deserialize<ConfigData>(File.ReadAllText(m_FilePath), JsonOptions);
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "读取配置文件时发生了错误，已备份并重新生成：" + m_FilePath);
                    // 文件损坏时备份后重新生成，避免程序无法启动
                    try
                    {
                        File.Copy(m_FilePath, m_FilePath + ".bak", true);
                    }
                    catch (Exception backupEx)
                    {
                        AppLog.Error(backupEx, "备份配置文件时发生了错误。");
                    }
                    data = null;
                }
            }
            else
            {
                data = ImportLegacyXml(Path.Combine(Path.GetDirectoryName(m_FilePath), LEGACY_CONFIG_FILE_NAME));
            }
            m_Data = data ?? new ConfigData();
            ApplyDefaults();
            Save();
        }

        /// <summary>
        /// 导入旧版 ReaderMe.xml 中的设置与阅读记录
        /// </summary>
        private static ConfigData ImportLegacyXml(string xmlPath)
        {
            if (!File.Exists(xmlPath))
            {
                return null;
            }
            try
            {
                XMLHelper xml = new XMLHelper(xmlPath);
                ConfigData data = new ConfigData();
                data.LogPath = xml.ReadString("LogPath", "");
                data.Width = xml.ReadInteger("Width", 0);
                data.Height = xml.ReadInteger("Height", 0);
                data.Top = xml.ReadInteger("Top", 0);
                data.Left = xml.ReadInteger("Left", 0);
                data.MiniWidth = xml.ReadInteger("MiniWidth", 0);
                data.MiniTop = xml.ReadInteger("MiniTop", 0);
                data.MiniLeft = xml.ReadInteger("MiniLeft", 0);
                data.Opacity = xml.ReadInteger("Opacity", 0);
                data.IsDebug = xml.ReadInteger("IsDebug", 0);
                data.WordWrap = xml.ReadInteger("WordWrap", 0);
                data.NormalAutoScrollInterval = xml.ReadInteger("NormalAutoScrollInterval", Constants.DEFAULT_AUTOSCROLL_INTERVAL);
                data.NormalAutoScrollRows = xml.ReadInteger("NormalAutoScrollRows", Constants.DEFAULT_AUTOSCROLL_ROWS);
                data.MiniAutoScrollInterval = xml.ReadInteger("MiniAutoScrollInterval", Constants.DEFAULT_AUTOSCROLL_INTERVAL);
                data.MiniAutoScrollRows = xml.ReadInteger("MiniAutoScrollRows", Constants.DEFAULT_AUTOSCROLL_ROWS);
                data.FontName = xml.ReadString("FontName", "NSimSun");
                data.FontSize = xml.ReadInteger("FontSize", 12);
                data.ReadOnly = xml.ReadInteger("ReadOnly", 1) == 1;
                data.BackColor = xml.ReadInteger("BackColor", unchecked((int)0xFFFFFFFF));
                data.Files = xml.GetAllNodeValues<FileInformation>(Constants.XPATH);
                return data;
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "导入旧版配置文件时发生了错误：" + xmlPath);
                return null;
            }
        }

        /// <summary>
        /// 补全缺失或无效的设置值
        /// </summary>
        private void ApplyDefaults()
        {
            // 旧版本默认写入的“当前目录\LOG”从未使用过，统一改为默认的 log（程序所在目录下）
            if (string.IsNullOrEmpty(m_Data.LogPath) || Path.GetFileName(m_Data.LogPath) == "LOG")
            {
                m_Data.LogPath = DEFAULT_LOG_PATH;
            }
            Rect screenArea = SystemParameters.WorkArea;
            if (m_Data.Width <= 0) m_Data.Width = 166;
            if (m_Data.Height <= 0) m_Data.Height = 166;
            if (m_Data.Top == 0) m_Data.Top = (int)(screenArea.Height - m_Data.Height) / 2;
            if (m_Data.Left == 0) m_Data.Left = (int)(screenArea.Width - m_Data.Width) / 2;
            if (m_Data.MiniWidth <= 0) m_Data.MiniWidth = 150;
            if (m_Data.Opacity <= 0) m_Data.Opacity = 20;
            if (m_Data.Opacity > 100) m_Data.Opacity = 100;
            if (m_Data.IsDebug != 0 && m_Data.IsDebug != 1) m_Data.IsDebug = 1;
            if (m_Data.WordWrap != 0 && m_Data.WordWrap != 1) m_Data.WordWrap = 0;
            if (m_Data.NormalAutoScrollInterval <= 0) m_Data.NormalAutoScrollInterval = Constants.DEFAULT_AUTOSCROLL_INTERVAL;
            if (m_Data.NormalAutoScrollRows <= 0) m_Data.NormalAutoScrollRows = Constants.DEFAULT_AUTOSCROLL_ROWS;
            if (m_Data.MiniAutoScrollInterval <= 0) m_Data.MiniAutoScrollInterval = Constants.DEFAULT_AUTOSCROLL_INTERVAL;
            if (m_Data.MiniAutoScrollRows <= 0) m_Data.MiniAutoScrollRows = Constants.DEFAULT_AUTOSCROLL_ROWS;
            if (string.IsNullOrEmpty(m_Data.FontName)) m_Data.FontName = "NSimSun";
            if (m_Data.FontSize <= 0) m_Data.FontSize = 12;
            if (m_Data.Files == null) m_Data.Files = new List<FileInformation>();
            m_Data.Files.RemoveAll(f => f == null || string.IsNullOrEmpty(f.Path));
        }

        /// <summary>
        /// 写入配置文件
        /// </summary>
        public void Save()
        {
            try
            {
                string tempPath = m_FilePath + ".tmp";
                File.WriteAllText(tempPath, JsonSerializer.Serialize(m_Data, JsonOptions));
                File.Move(tempPath, m_FilePath, true);
            }
            catch (IOException ex)
            {
                // 配置写入失败不影响阅读
                AppLog.Error(ex, "保存配置文件时发生了错误。");
            }
            catch (UnauthorizedAccessException ex)
            {
                AppLog.Error(ex, "保存配置文件时发生了错误。");
            }
        }

        /// <summary>
        /// 从文件中重新读取设置的值
        /// </summary>
        public void Refresh()
        {
            Load();
        }

        /// <summary>
        /// 配置文件中是否存在当前文本文件的信息
        /// </summary>
        /// <param name="filePath">文件路径</param>
        /// <returns>如果存在返回true，否则返回false</returns>
        public bool ExistFile(string filePath)
        {
            bool result = false;
            FileInformation file = new FileInformation(filePath);
            result = ExistFile(file);
            return result;
        }

        /// <summary>
        /// 配置文件中是否存在当前文本文件的信息
        /// </summary>
        /// <param name="file">文件信息对象</param>
        /// <returns>如果存在返回true，否则返回false</returns>
        public bool ExistFile(FileInformation file)
        {
            bool result = false;
            result = (null != GetFile(file));
            return result;
        }

        /// <summary>
        /// 获得与当前文件信息相符的信息对象
        /// </summary>
        /// <param name="file">作为标准的当前文件信息对象</param>
        /// <returns>返回相符的信息对象，如果不存在则返回null</returns>
        public FileInformation GetFile(FileInformation file)
        {
            FileInformation result = null;
            for (int i = 0; i < m_FileInfoList.Count; i++)
            {
                if (file.Path.Equals(m_FileInfoList[i].Path) && file.MD5.Equals(m_FileInfoList[i].MD5))
                {
                    result = m_FileInfoList[i];
                    break;
                }
            }
            return result;
        }

        /// <summary>
        /// 获得路径相同的文件信息对象
        /// </summary>
        /// <param name="file">作为标准的当前文件信息对象</param>
        /// <returns>回相符的信息对象，如果不存在则返回null</returns>
        public List<FileInformation> GetFileOnlyWithPath(FileInformation file)
        {
            List<FileInformation> result = new List<FileInformation>();
            for (int i = 0; i < m_FileInfoList.Count; i++)
            {
                if (file.Path.Equals(m_FileInfoList[i].Path))
                {
                    result.Add(FileInfoList[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// 向配置文件中加入一个新的文件信息记录
        /// </summary>
        /// <param name="file">要添加的文件信息记录</param>
        public void AddFile(FileInformation file)
        {
            FileInformation existFile = GetFile(file);
            if (null != existFile)
            {
                existFile.BookMark = file.BookMark;
            }
            else
            {
                this.m_FileInfoList.Add(file);
            }
            Save();
        }

        /// <summary>
        /// 从现有文件信息记录中删除一条记录
        /// </summary>
        /// <param name="file">要删除的文件信息记录</param>
        public void RemoveFile(FileInformation file)
        {
            this.m_FileInfoList.Remove(file);
            Save();
        }
        
        /// <summary>
        /// 删除指定索引的文件信息对象（索引从0开始）
        /// </summary>
        /// <param name="index">索引值（索引从0开始）</param>
        public void RemoveFile(int index)
        {
            this.m_FileInfoList.RemoveAt(index);
            Save();
        }

 
	#endregion
    }
}