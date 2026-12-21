using System.Collections.Generic;
using System.Windows;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 快捷键帮助窗口
    /// </summary>
    public partial class HelpWindow : Window
    {
        private static readonly KeyValuePair<string, string>[] ShortcutKeys =
        {
            new KeyValuePair<string, string>("Ctrl + ↑", "使窗体逐渐不透明"),
            new KeyValuePair<string, string>("Ctrl + ↓", "使窗体逐渐透明"),
            new KeyValuePair<string, string>("Ctrl + B", "开始/停止自动滚动"),
            new KeyValuePair<string, string>("Ctrl + F", "查找"),
            new KeyValuePair<string, string>("Ctrl + S", "保存"),
            new KeyValuePair<string, string>("Ctrl + M", "在当前光标位置做书签"),
            new KeyValuePair<string, string>("Ctrl + L", "显示/隐藏目录"),
            new KeyValuePair<string, string>("Ctrl + K", "在光标所在行添加章节"),
            new KeyValuePair<string, string>("Ctrl + PageDown", "下一章"),
            new KeyValuePair<string, string>("Ctrl + PageUp", "上一章"),
            new KeyValuePair<string, string>("Alt + 1", "隐藏窗体"),
            new KeyValuePair<string, string>("Alt + 2", "显示窗体"),
            new KeyValuePair<string, string>("Alt + ↑", "文本定位到上一行"),
            new KeyValuePair<string, string>("Alt + ↓", "文本定位到下一行"),
            new KeyValuePair<string, string>("Alt + ←", "文本向左移动一行"),
            new KeyValuePair<string, string>("Alt + →", "文本向右移动一行"),
            new KeyValuePair<string, string>("F1", "帮助"),
            new KeyValuePair<string, string>("F3", "继续查找"),
            new KeyValuePair<string, string>("F5", "重新读入当前文件"),
        };

        public HelpWindow()
        {
            InitializeComponent();
            listView1.ItemsSource = ShortcutKeys;
        }
    }
}
