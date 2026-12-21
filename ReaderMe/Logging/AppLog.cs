using System;
using System.IO;
using Microsoft.Extensions.Logging;

namespace GPSoft.Tools.ReaderMe.Logging
{
    /// <summary>
    /// 程序日志，基于 .NET 内置的 Microsoft.Extensions.Logging，只记录 Error 及以上级别（即异常）。
    /// </summary>
    public static class AppLog
    {
        /// <summary>
        /// 默认日志目录：程序所在目录下的 log 文件夹
        /// </summary>
        public static readonly string DefaultDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log");

        private static volatile string directory = DefaultDirectory;

        private static readonly ILoggerFactory factory = LoggerFactory.Create(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Error);
            builder.AddProvider(new FileLoggerProvider(() => directory));
        });

        private static readonly ILogger defaultLogger = factory.CreateLogger("ReaderMe");

        /// <summary>
        /// 获取或者设置日志目录；相对路径以程序所在目录为基准，为空时使用默认目录
        /// </summary>
        public static string Directory
        {
            get { return directory; }
            set
            {
                directory = string.IsNullOrWhiteSpace(value)
                    ? DefaultDirectory
                    : Path.GetFullPath(value, AppDomain.CurrentDomain.BaseDirectory);
            }
        }

        /// <summary>
        /// 记录异常
        /// </summary>
        public static void Error(Exception exception, string message)
        {
            defaultLogger.LogError(exception, "{Message}", message);
        }

        /// <summary>
        /// 记录导致程序终止的异常
        /// </summary>
        public static void Critical(Exception exception, string message)
        {
            defaultLogger.LogCritical(exception, "{Message}", message);
        }

        /// <summary>
        /// 程序退出时调用，释放日志资源
        /// </summary>
        public static void Shutdown()
        {
            factory.Dispose();
        }
    }
}
