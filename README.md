# readerme
Automatically exported from code.google.com/p/readerme

## 构建

项目基于 .NET 10（WPF），需要安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```
dotnet build ReaderMe.sln -c Release
```

在 Windows 上也可以直接双击根目录的 `run.cmd`，一键编译（Release）并启动程序。

发布：双击根目录的 `publish.cmd`，会在根目录的 `publish` 文件夹生成单个 `ReaderMe.exe`（自带 .NET 运行时，目标机器无需安装 .NET）。WPF 不支持 Native AOT，所以用的是单文件 + ReadyToRun 预编译。

也可以用 Visual Studio 2026 打开 `ReaderMe.sln`。程序仅能在 Windows 上运行。
