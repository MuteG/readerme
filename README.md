# readerme
Automatically exported from code.google.com/p/readerme

## 构建

项目基于 .NET 10（WPF），需要安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```
dotnet build ReaderMe.sln -c Release
```

在 Windows 上也可以直接双击根目录的 `run.cmd`，一键编译（Release）并启动程序。

发布：双击根目录的 `publish.cmd`，会在根目录的 `publish` 文件夹生成单个 `ReaderMe.exe`（不自带运行时，运行的电脑需要安装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)）。WPF 不支持 Native AOT，所以用的是单文件 + ReadyToRun 预编译。

也可以用 Visual Studio 2026 打开 `ReaderMe.sln`。程序仅能在 Windows 上运行。

## 配置文件

设置和阅读记录保存在程序目录下的 `ReaderMe.json`。首次运行时如果同目录下有旧版的 `ReaderMe.xml`，会自动导入其中的设置和书签（xml 文件保留不动）。
