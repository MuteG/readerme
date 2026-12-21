using System;
using System.Windows;
using System.Windows.Interop;
using WinForms = System.Windows.Forms;

namespace GPSoft.Tools.ReaderMe.Helper
{
    /// <summary>
    /// WPF 没有内置字体、颜色选择对话框，这里借用系统通用对话框（Windows Forms 封装）。
    /// </summary>
    public static class CommonDialogs
    {
        private sealed class OwnerWindow : WinForms.IWin32Window
        {
            public OwnerWindow(Window window)
            {
                Handle = window == null ? IntPtr.Zero : new WindowInteropHelper(window).Handle;
            }

            public IntPtr Handle { get; private set; }
        }

        /// <summary>
        /// 显示字体对话框
        /// </summary>
        /// <param name="owner">所有者窗口</param>
        /// <param name="fontName">字体名（输入/输出）</param>
        /// <param name="fontSize">字号，单位：磅（输入/输出）</param>
        /// <returns>用户点击“确定”时返回 true</returns>
        public static bool ShowFontDialog(Window owner, ref string fontName, ref float fontSize)
        {
            using (WinForms.FontDialog dialog = new WinForms.FontDialog())
            {
                try
                {
                    dialog.Font = new System.Drawing.Font(fontName, fontSize);
                }
                catch (ArgumentException)
                {
                    // 字体不存在时使用对话框默认字体
                }
                dialog.ShowEffects = false;
                if (dialog.ShowDialog(new OwnerWindow(owner)) == WinForms.DialogResult.OK)
                {
                    fontName = dialog.Font.Name;
                    fontSize = dialog.Font.SizeInPoints;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 显示颜色对话框
        /// </summary>
        /// <param name="owner">所有者窗口</param>
        /// <param name="argb">颜色 ARGB 值（输入/输出）</param>
        /// <returns>用户点击“确定”时返回 true</returns>
        public static bool ShowColorDialog(Window owner, ref int argb)
        {
            using (WinForms.ColorDialog dialog = new WinForms.ColorDialog())
            {
                dialog.Color = System.Drawing.Color.FromArgb(argb);
                dialog.FullOpen = true;
                if (dialog.ShowDialog(new OwnerWindow(owner)) == WinForms.DialogResult.OK)
                {
                    argb = dialog.Color.ToArgb();
                    return true;
                }
            }
            return false;
        }
    }
}
