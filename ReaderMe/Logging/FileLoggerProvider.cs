using System;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace GPSoft.Tools.ReaderMe.Logging
{
    /// <summary>
    /// 把日志追加写入文本文件的 ILoggerProvider，每天一个文件（ReaderMe_yyyyMMdd.log）。
    /// .NET 内置的 Microsoft.Extensions.Logging 没有文件输出，这里只补上最简单的文件写入部分。
    /// </summary>
    [ProviderAlias("File")]
    public sealed class FileLoggerProvider : ILoggerProvider
    {
        private readonly Func<string> directoryProvider;
        private readonly object writeLock = new object();

        /// <param name="directoryProvider">每次写入时取日志目录，便于在读取配置后再切换目录</param>
        public FileLoggerProvider(Func<string> directoryProvider)
        {
            this.directoryProvider = directoryProvider;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new FileLogger(this, categoryName);
        }

        public void Dispose()
        {
        }

        internal void Write(string text)
        {
            try
            {
                string directory = directoryProvider();
                lock (writeLock)
                {
                    Directory.CreateDirectory(directory);
                    string path = Path.Combine(directory, "ReaderMe_" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                    File.AppendAllText(path, text, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // 写日志失败时不能再抛出异常，否则会影响程序本身
            }
        }

        private sealed class FileLogger : ILogger
        {
            private readonly FileLoggerProvider provider;
            private readonly string categoryName;

            public FileLogger(FileLoggerProvider provider, string categoryName)
            {
                this.provider = provider;
                this.categoryName = categoryName;
            }

            public IDisposable BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return logLevel != LogLevel.None;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }
                StringBuilder builder = new StringBuilder();
                builder.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                builder.Append(" [").Append(logLevel).Append("] ");
                builder.Append(categoryName);
                builder.AppendLine();
                string message = formatter(state, exception);
                if (!string.IsNullOrEmpty(message))
                {
                    builder.AppendLine(message);
                }
                if (exception != null)
                {
                    builder.AppendLine(exception.ToString());
                }
                builder.AppendLine();
                provider.Write(builder.ToString());
            }
        }
    }
}
