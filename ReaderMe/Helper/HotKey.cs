using System;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Interop;
using GPSoft.Tools.ReaderMe.Common;

namespace GPSoft.Tools.ReaderMe.Helper
{
    public delegate void HotkeyEventHandler(int HotKeyID);

    /// <summary>
    /// 系统（全局）热键。通过窗口句柄的消息钩子接收 WM_HOTKEY 消息。
    /// </summary>
    public class Hotkey
    {
        //存储定义的热键的ID
        private readonly List<ushort> keyIDs = new List<ushort>();
        //接收热键消息的窗口
        private HwndSource source;

        //热键的事件
        public event HotkeyEventHandler OnHotkey;

        //组合键枚举
        [Flags]
        public enum KeyFlags
        {
            MOD_ALT = 0x1,
            MOD_CONTROL = 0x2,
            MOD_SHIFT = 0x4,
            MOD_WIN = 0x8
        }

        /// <summary>
        /// 获取或设置接收热键消息的窗口句柄
        /// </summary>
        public IntPtr HWnd
        {
            get { return source == null ? IntPtr.Zero : source.Handle; }
            set
            {
                if (source != null)
                {
                    source.RemoveHook(WndProc);
                }
                source = HwndSource.FromHwnd(value);
                if (source != null)
                {
                    source.AddHook(WndProc);
                }
            }
        }

        /// <summary>
        /// 注册热键
        /// </summary>
        /// <param name="key">常规键</param>
        /// <param name="keyflags">功能键</param>
        /// <returns>热键ID</returns>
        public int RegisterHotKey(Key key, KeyFlags keyflags)
        {
            ushort hotkeyid = NativeMethods.GlobalAddAtom(Guid.NewGuid().ToString());
            NativeMethods.RegisterHotKey(HWnd, hotkeyid, (uint)keyflags, (uint)KeyInterop.VirtualKeyFromKey(key));
            keyIDs.Add(hotkeyid);
            return hotkeyid;
        }

        /// <summary>
        /// 释放全部热键
        /// </summary>
        public void UnregisterHotKeys()
        {
            foreach (ushort key in keyIDs)
            {
                NativeMethods.UnregisterHotKey(HWnd, key);
                NativeMethods.GlobalDeleteAtom(key);
            }
            keyIDs.Clear();
        }

        /// <summary>
        /// 监视热键
        /// </summary>
        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY && OnHotkey != null)
            {
                int id = wParam.ToInt32();
                if (keyIDs.Contains((ushort)id))
                {
                    OnHotkey(id);
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }
    }
}
