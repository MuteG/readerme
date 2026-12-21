using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Input;
using System.Windows.Threading;
using GPSoft.Tools.ReaderMe.Controller;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;

namespace GPSoft.Tools.ReaderMe.Common
{
    public class CommonFunc
    {
        #region 公有变量

        /// <summary>
        /// 系统当前的 ANSI 编码（如简体中文系统下为 GBK）。
        /// .NET Framework 中的 Encoding.Default 即为此编码，
        /// 而在 .NET Core 及以后版本中 Encoding.Default 固定为 UTF-8，因此改用此属性。
        /// </summary>
        public static readonly Encoding AnsiEncoding = CreateAnsiEncoding();

        private static Encoding CreateAnsiEncoding()
        {
            // 注册代码页编码（GB2312、Shift_JIS 等），.NET Core 默认不包含这些编码
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.ANSICodePage);
        }

        // 必须在 AnsiEncoding 之后初始化：读取配置时会用到 AnsiEncoding
        public static Configurations Config = Configurations.GetInstance();

        #endregion

        #region 私有变量

        private static FileInformation _ActiveFile;
        private static FindStatus _FindStatus;
        private static DispatcherTimer timer = new DispatcherTimer();
        private static Hotkey hotKey = new Hotkey();

        private static bool _AutoScroll;
        private static bool _IsMiniStatus;

        private static Dictionary<string, int> _DictHotKey = new Dictionary<string, int>();
        private static Dictionary<string, string> _DictMenuToEncoding = new Dictionary<string, string>();
        private static Dictionary<string, string> _DictEncodingToMenu = new Dictionary<string, string>();

        #endregion

        #region 属性

        /// <summary>
        /// 设置或者获取当前正在阅读中的文件
        /// </summary>
        public static FileInformation ActiveFile
        {
            get { return CommonFunc._ActiveFile; }
            set { CommonFunc._ActiveFile = value; }
        }

        /// <summary>
        /// 设置或者获取主窗口文本框的控制器
        /// </summary>
        public static TextBoxController TextController { get; set; }

        /// <summary>
        /// 设置或者获取查询状态类的实例
        /// </summary>
        public static FindStatus FindStatus
        {
            get
            {
                if (null == _FindStatus)
                {
                    _FindStatus = new FindStatus();
                }
                return _FindStatus;
            }
            set { _FindStatus = value; }
        }

        /// <summary>
        /// 设置或者获取是否为自动滚动状态
        /// </summary>
        public static bool AutoScroll
        {
            get { return CommonFunc._AutoScroll; }
            set { CommonFunc._AutoScroll = value; }
        }

        /// <summary>
        /// 设置或者获取是否是迷你模式
        /// </summary>
        public static bool IsMiniStatus
        {
            get { return CommonFunc._IsMiniStatus; }
            set { CommonFunc._IsMiniStatus = value; }
        }

        /// <summary>
        /// 获取热键控制类实例
        /// </summary>
        public static Hotkey HotKey
        {
            get { return CommonFunc.hotKey; }
        }

        /// <summary>
        /// 获取自动滚动用的计时器
        /// </summary>
        public static DispatcherTimer Timer
        {
            get { return CommonFunc.timer; }
        }

        /// <summary>
        /// 获取热键字典
        /// </summary>
        public static Dictionary<string, int> DictHotKey
        {
            get { return CommonFunc._DictHotKey; }
        }

        /// <summary>
        /// 获取菜单对应编码字典
        /// </summary>
        public static Dictionary<string, string> DictMenuToEncoding
        {
            get { return CommonFunc._DictMenuToEncoding; }
        }

        /// <summary>
        /// 获取编码对应菜单字典
        /// </summary>
        public static Dictionary<string, string> DictEncodingToMenu
        {
            get { return CommonFunc._DictEncodingToMenu; }
        }

        #endregion

        private CommonFunc() { }

        /// <summary>
        /// 初始化
        /// </summary>
        /// <param name="hotKeyWindowHandle">接收系统热键消息的窗口句柄</param>
        public static void Init(IntPtr hotKeyWindowHandle)
        {
            _DictEncodingToMenu.Clear();
            _DictEncodingToMenu.Add(Constants.ENCODE_BIG_UNICODE, Constants.ENCODE_MENU_BIG_UNICODE);
            _DictEncodingToMenu.Add(Constants.ENCODE_UNICODE, Constants.ENCODE_MENU_UNICODE);
            _DictEncodingToMenu.Add(Constants.ENCODE_UTF8, Constants.ENCODE_MENU_UTF8);
            _DictEncodingToMenu.Add(Constants.ENCODE_GB2312, Constants.ENCODE_MENU_GB2312);
            _DictEncodingToMenu.Add(Constants.ENCODE_SHIFT_JIS, Constants.ENCODE_MENU_SHIFT_JIS);

            _DictMenuToEncoding.Clear();
            _DictMenuToEncoding.Add(Constants.ENCODE_MENU_BIG_UNICODE, Constants.ENCODE_BIG_UNICODE);
            _DictMenuToEncoding.Add(Constants.ENCODE_MENU_UNICODE, Constants.ENCODE_UNICODE);
            _DictMenuToEncoding.Add(Constants.ENCODE_MENU_UTF8, Constants.ENCODE_UTF8);
            _DictMenuToEncoding.Add(Constants.ENCODE_MENU_GB2312, Constants.ENCODE_GB2312);
            _DictMenuToEncoding.Add(Constants.ENCODE_MENU_SHIFT_JIS, Constants.ENCODE_SHIFT_JIS);

            // 系统热键（WPF 窗口切换边框样式时句柄不变，因此只需注册一次）
            _DictHotKey.Clear();
            hotKey.HWnd = hotKeyWindowHandle;
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_HIDE, hotKey.RegisterHotKey(Key.D1, Hotkey.KeyFlags.MOD_ALT));
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_SHOW, hotKey.RegisterHotKey(Key.D2, Hotkey.KeyFlags.MOD_ALT));
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_UP, hotKey.RegisterHotKey(Key.Up, Hotkey.KeyFlags.MOD_ALT));
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_DOWN, hotKey.RegisterHotKey(Key.Down, Hotkey.KeyFlags.MOD_ALT));
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_LEFT, hotKey.RegisterHotKey(Key.Left, Hotkey.KeyFlags.MOD_ALT));
            _DictHotKey.Add(Constants.HASH_KEY_HOT_KEY_RIGHT, hotKey.RegisterHotKey(Key.Right, Hotkey.KeyFlags.MOD_ALT));

            // 自动滚动
            timer.Interval = TimeSpan.FromSeconds(Math.Max(1, Config.NormalAutoScrollInterval));

            _IsMiniStatus = false;
        }

        /// <summary>
        /// 判断热键 ID 是否对应指定的热键
        /// </summary>
        public static bool IsHotKey(int hotKeyID, string hotKeyName)
        {
            int id;
            return _DictHotKey.TryGetValue(hotKeyName, out id) && id == hotKeyID;
        }

        /// <summary>
        /// 获得编码对应的菜单名，未知编码返回编码名本身
        /// </summary>
        public static string GetEncodingMenuName(string encodingName)
        {
            string menuName;
            if (!string.IsNullOrEmpty(encodingName) && _DictEncodingToMenu.TryGetValue(encodingName, out menuName))
            {
                return menuName;
            }
            return encodingName;
        }

        public static FileInformation CheckFileMD5(FileInformation newFile, List<FileInformation> existFiles)
        {
            FileInformation result = null;
            for (int i = 0; i < existFiles.Count; i++)
            {
                if (newFile.MD5.Equals(existFiles[i].MD5))
                {
                    result = existFiles[i];
                    break;
                }
            }
            return result;
        }

        #region 获得文件编码格式

        /// <summary>
        /// 获得指定文件的编码
        /// </summary>
        /// <param name="fileName">文件完整路径</param>
        /// <returns>文件的编码</returns>
        public static Encoding GetEncoding(string fileName)
        {
            FileStream fs = new FileStream(fileName, FileMode.Open, FileAccess.Read);
            System.Text.Encoding r = GetEncoding(fs);
            fs.Close();
            return r;
        }

        /// <summary>
        /// 获得指定文件流的编码
        /// </summary>
        /// <param name="fs">文件流</param>
        /// <returns>文件流的编码</returns>
        public static Encoding GetEncoding(FileStream fs)
        {
            /*byte[] Unicode=new byte[]{0xFF,0xFE};
            byte[] UnicodeBIG=new byte[]{0xFE,0xFF};
            byte[] UTF8=new byte[]{0xEF,0xBB,0xBF};*/

            BinaryReader r = new BinaryReader(fs, AnsiEncoding);
            byte[] ss;
            if (fs.Length >= 3)
            {
                ss = r.ReadBytes(3);
            }
            else if (fs.Length == 2)
            {
                ss = r.ReadBytes(2);
            }
            else
            {
                return AnsiEncoding;
            }
            r.Close();
            //编码类型 Coding=编码类型.ASCII;
            if (ss[0] >= 0xEF)
            {
                if (ss[0] == 0xEF && ss[1] == 0xBB && ss[2] == 0xBF)
                {
                    return Encoding.UTF8;
                }
                else if (ss[0] == 0xFE && ss[1] == 0xFF)
                {
                    return Encoding.BigEndianUnicode;
                }
                else if (ss[0] == 0xFF && ss[1] == 0xFE)
                {
                    return Encoding.Unicode;
                }
                else
                {
                    return AnsiEncoding;
                }
            }
            else
            {
                return AnsiEncoding;
            }
        }

        #endregion
    }
}
