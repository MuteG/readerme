# readerme
Automatically exported from code.google.com/p/readerme

ReaderMe 是一款轻量的 Windows 纯文本小说阅读器，始于 2008 年，2.x 版基于 .NET 10 与 WPF 重写。它能自动识别 GBK、UTF-8 等编码，打开大文件时先显示书签所在位置，再按需加载其余内容。它会根据「第X章」「卷」「回」等关键字和各种编号自动生成目录，目录在左侧自动隐藏的面板里显示，也可以手动编辑、导入和导出。程序还支持书签、迷你模式、透明窗口、全局热键，以及自定义字体和字号。

## 构建

项目基于 .NET 10（WPF），需要安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)。

```
dotnet build ReaderMe.sln -c Release
```

在 Windows 上也可以直接双击根目录的 `run.cmd`，一键编译（Release）并启动程序。

发布：双击根目录的 `publish.cmd`，会在根目录的 `publish` 文件夹生成单个 `ReaderMe.exe`（不自带运行时，运行的电脑需要安装 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)）。WPF 不支持 Native AOT，所以用的是单文件 + ReadyToRun 预编译。

自动发布：修改 `ReaderMe/Properties/AssemblyInfo.cs` 中的版本号并在 `ReaderMe/Resources/ReleaseHistory.txt` 写好发布履历，合并到 main 后打上同名 Tag 并推送（如 `git tag v2.1.0 && git push origin v2.1.0`），GitHub Actions 会自动编译单文件 exe，创建 Release 并附上 `ReaderMe.exe` 和 zip 包，说明取自发布履历中该版本的记录。Tag 与程序版本号不一致时发布会失败。

也可以用 Visual Studio 2026 打开 `ReaderMe.sln`。程序仅能在 Windows 上运行。

## 配置文件

设置和阅读记录保存在程序目录下的 `ReaderMe.json`。首次运行时如果同目录下有旧版的 `ReaderMe.xml`，会自动导入其中的设置和书签（xml 文件保留不动）。

## 目录

打开一本书时，如果还没有它的目录，文件加载完成后会根据文中的关键字自动抽取目录，保存在程序目录下的 `Chapters\{文件MD5}.json`。

- 关键字标题：`第X部/卷/册/集/篇/章/回/话/折/幕/节`、`卷X`、`Chapter/Part/Book/Volume/Section X`，X 可以是阿拉伯数字、中文数字（含大写）或罗马数字。
- 特殊标题：序章、序言、楔子、引子、前言、尾声、后记、终章、番外等，与最高一级同级。
- 编号标题：`壹、` `一、` `（一）` `Ⅰ.` `1.` `1.1` `（1）` 等，需要至少出现 3 次且编号基本连续。
- 层级：部 > 卷/册/集 > 篇 > 章/回/话 > 节 > 大写中文数字 > 中文数字 > 带括号的中文数字 > 罗马数字 > 阿拉伯数字 > 多级阿拉伯数字 > 带括号的阿拉伯数字，文中实际出现的种类依次编为第 1、2、3… 级。
- 标题行不超过 40 个字、不含句号；文件开头的目录和重复写了两遍的标题会被去掉。
- 行内标题：标题夹在一行文字中间（标题与正文挤在一行、整本书没有换行）时，也会在行内查找“第X部/卷/篇/章/回/话/节”，标题文字到空白或标点为止（最多 20 字）。行内标题的编号必须与前后同类标题衔接，排除“第三章节”“第二回合”之类的正文。可在“目录”菜单中关闭“识别行内标题”。

目录面板在阅读区域左侧，鼠标移到左边缘或按 `Ctrl+L` 时显示，离开后自动隐藏；点击面板上的“固定”可以让它一直显示。点击章节跳转，右键可以重命名、升降级；识别错的章节可以选中后按 `Del` 或点面板上的“删除”删掉（按住 Ctrl / Shift 可多选）。阅读时按 `Ctrl+K` 或右键“在此处添加章节”可以把当前行加为章节（选中文字时以选中的文字为标题）。

“目录”菜单可以重新抽取、导入、导出目录，导入会覆盖当前书的目录。JSON 格式：

```json
{
  "version": 1,
  "book": "书名",
  "md5": "文本文件的 MD5",
  "length": 123456,
  "updateTime": "2026-12-21 14:00:00",
  "chapters": [
    { "title": "楔子", "level": 1, "position": 0 },
    {
      "title": "第一卷 风起", "level": 1, "position": 52,
      "children": [
        { "title": "第一章 少年", "level": 2, "position": 59 }
      ]
    }
  ]
}
```

`position` 是章节所在行的行首在全文中的字符位置（换行算一个字符，与书签相同）。导入时也接受没有 `children`、只用 `level` 表示层级的平铺写法。
