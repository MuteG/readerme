using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Logging;

namespace GPSoft.Tools.ReaderMe
{
    /// <summary>
    /// 应用程序入口
    /// </summary>
    public partial class App : Application
    {
        //限制单例运行
        private static Mutex mutex;
        // 只有成功取得互斥锁的实例才能释放它
        private static bool ownsMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // 未处理的异常写入日志（UI 线程上未处理的异常也会到达 AppDomain.UnhandledException）
            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                AppLog.Critical(args.ExceptionObject as Exception, "未处理的异常，程序终止。");
                AppLog.Shutdown();
            };
            TaskScheduler.UnobservedTaskException += (sender, args) =>
            {
                AppLog.Error(args.Exception, "后台任务中未处理的异常。");
            };

            bool canCreateNew;
            mutex = new Mutex(true, "ReaderMeByGYP", out canCreateNew);
            ownsMutex = canCreateNew;
            if (!canCreateNew)
            {
                MessageBox.Show("程序正在运行中。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                Shutdown();
                return;
            }

            // .NET Core 起需显式注册 GB2312、Shift_JIS 等代码页编码
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // 读取配置后按配置切换日志目录（默认为程序所在目录下的 log 文件夹）
            AppLog.Directory = CommonFunc.Config.LogPath;

            Views.MainWindow window = new Views.MainWindow();
            this.MainWindow = window;
            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (mutex != null)
            {
                if (ownsMutex)
                {
                    mutex.ReleaseMutex();    //必须
                    ownsMutex = false;
                }
                mutex.Dispose();
                mutex = null;
            }
            AppLog.Shutdown();
            base.OnExit(e);
        }
    }
}
