using System;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using GPSoft.Tools.ReaderMe.Forms;

namespace GPSoft.Tools.ReaderMe
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            bool canCreateNew;
            //限制单例运行
            Mutex m = new Mutex(true, "ReaderMeByGYP", out canCreateNew);
            if (canCreateNew)
            {
                // .NET Core 起需显式注册 GB2312、Shift_JIS 等代码页编码
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                // 保持与 .NET Framework 版本一致的显示效果：
                // 不感知 DPI（由系统缩放），并使用系统默认 GUI 字体而非 .NET Core 默认的 Segoe UI
                Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
                Application.SetDefaultFont(SystemFonts.DefaultFont);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                //CommonFunc.config = Configurations.GetInstance();
                Application.Run(new FormMain());
                m.ReleaseMutex();    //必须
            }
            else
            {
                MessageBox.Show("程序正在运行中。",
                    "警告",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }
}