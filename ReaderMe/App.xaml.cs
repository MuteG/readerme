using System.Text;
using System.Threading;
using System.Windows;

namespace GPSoft.Tools.ReaderMe
{
    /// <summary>
    /// 应用程序入口
    /// </summary>
    public partial class App : Application
    {
        //限制单例运行
        private static Mutex mutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            bool canCreateNew;
            mutex = new Mutex(true, "ReaderMeByGYP", out canCreateNew);
            if (!canCreateNew)
            {
                MessageBox.Show("程序正在运行中。", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                Shutdown();
                return;
            }

            // .NET Core 起需显式注册 GB2312、Shift_JIS 等代码页编码
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            Views.MainWindow window = new Views.MainWindow();
            this.MainWindow = window;
            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (mutex != null)
            {
                mutex.ReleaseMutex();    //必须
                mutex.Dispose();
                mutex = null;
            }
            base.OnExit(e);
        }
    }
}
