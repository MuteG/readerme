using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;
using GPSoft.Tools.ReaderMe.Model;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 管理打开历史窗口
    /// </summary>
    public partial class OpenHistoryWindow : Window
    {
        private const string STATUS_EXIST = "存在";
        private const string STATUS_NOT_EXIST = "不存在";

        /// <summary>
        /// 列表中的一行
        /// </summary>
        public sealed class HistoryItem : INotifyPropertyChanged
        {
            private bool isChecked;

            public HistoryItem(FileInformation file)
            {
                File = file;
                FileName = Path.GetFileNameWithoutExtension(file.Path);
                Status = System.IO.File.Exists(file.Path) ? STATUS_EXIST : STATUS_NOT_EXIST;
                ToolTipText = string.Format("MD5 ：{0}\n编码：{1}\n日期：{2}\n路径：{3}",
                    file.MD5, CommonFunc.GetEncodingMenuName(file.Encode), file.UpdateTime, file.Path);
            }

            public FileInformation File { get; private set; }
            public string FileName { get; private set; }
            public string Status { get; private set; }
            public string ToolTipText { get; private set; }

            public bool IsChecked
            {
                get { return isChecked; }
                set
                {
                    if (isChecked != value)
                    {
                        isChecked = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("IsChecked"));
                    }
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
        }

        private readonly ObservableCollection<HistoryItem> items = new ObservableCollection<HistoryItem>();

        public OpenHistoryWindow()
        {
            InitializeComponent();
            lsvOpenHistory.ItemsSource = items;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            SetListView();
        }

        private void SetListView()
        {
            items.Clear();
            foreach (FileInformation fileInfo in CommonFunc.Config.FileInfoList)
            {
                items.Add(new HistoryItem(fileInfo));
            }
            cbxCheckAll.IsChecked = false;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void CbxCheckAll_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = cbxCheckAll.IsChecked == true;
            foreach (HistoryItem item in items)
            {
                item.IsChecked = isChecked;
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            List<FileInformation> list = new List<FileInformation>();
            foreach (HistoryItem item in items)
            {
                if (item.IsChecked)
                {
                    list.Add(item.File);
                }
            }
            if (list.Count == 0)
            {
                return;
            }
            if (MessageBox.Show(this, "此操作不可恢复，是否确认删除？", "警告", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.Cancel)
            {
                return;
            }
            foreach (FileInformation file in list)
            {
                CommonFunc.Config.RemoveFile(file);
            }
            SetListView();
        }

        private void MenuOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            HistoryItem item = lsvOpenHistory.SelectedItem as HistoryItem;
            if (item != null && Directory.Exists(Path.GetDirectoryName(item.File.Path)))
            {
                if (System.IO.File.Exists(item.File.Path))
                {
                    Process.Start("explorer.exe", "/select,\"" + item.File.Path + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(item.File.Path) + "\"");
                }
            }
        }

        private void MenuFileRename_Click(object sender, RoutedEventArgs e)
        {
            HistoryItem item = lsvOpenHistory.SelectedItem as HistoryItem;
            if (item == null)
            {
                return;
            }
            string newFileName = new InputDialog().MyShowDialog(this, "请输入文件名", item.FileName);
            if (!string.IsNullOrEmpty(newFileName))
            {
                int index = items.IndexOf(item);
                FileInformation file = new FileInformation(item.File);
                newFileName = Path.Combine(Path.GetDirectoryName(file.Path),
                                    Path.GetFileNameWithoutExtension(newFileName) + Path.GetExtension(file.Path));
                FileHelper.RenameFileSafely(file.Path, newFileName);
                file.Path = newFileName;
                CommonFunc.Config.RemoveFile(index);
                CommonFunc.Config.AddFile(file);
                SetListView();
            }
        }

        private void MenuSelectAllNotExistFile_Click(object sender, RoutedEventArgs e)
        {
            foreach (HistoryItem item in items)
            {
                if (item.Status == STATUS_NOT_EXIST)
                {
                    item.IsChecked = true;
                }
            }
        }
    }
}
