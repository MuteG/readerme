using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Controller;
using GPSoft.Tools.ReaderMe.Model;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 目录面板：按层级缩进显示章节，可折叠，点击跳转
    /// </summary>
    public partial class ChapterPanel : UserControl
    {
        public const double MinPanelWidth = 120;
        public const double MaxPanelWidth = 800;
        private const int IndentWidth = 12;

        private ChapterController controller;
        private readonly ObservableCollection<ChapterItem> items = new ObservableCollection<ChapterItem>();
        private readonly Dictionary<Chapter, ChapterItem> visibleItems = new Dictionary<Chapter, ChapterItem>();
        // 折叠起来的章节
        private readonly HashSet<Chapter> collapsed = new HashSet<Chapter>();
        private bool updatingPin;
        // 点击了折叠按钮：这次松开鼠标不跳转
        private bool suppressJump;

        /// <summary>
        /// 请求跳转到指定位置（全文索引）
        /// </summary>
        public event EventHandler<int> JumpRequested;

        /// <summary>
        /// 请求在当前位置添加章节
        /// </summary>
        public event EventHandler AddRequested;

        /// <summary>
        /// 用户切换“固定”时发生
        /// </summary>
        public event EventHandler PinnedChanged;

        /// <summary>
        /// 用户拖动改变宽度结束时发生
        /// </summary>
        public event EventHandler WidthCommitted;

        public ChapterPanel()
        {
            InitializeComponent();
            lstChapters.ItemsSource = items;
        }

        /// <summary>
        /// 获取或设置面板使用的章节控制器
        /// </summary>
        public ChapterController Controller
        {
            get { return controller; }
            set
            {
                if (controller != null)
                {
                    controller.ChaptersChanged -= Controller_ChaptersChanged;
                    controller.StatusChanged -= Controller_StatusChanged;
                }
                controller = value;
                if (controller != null)
                {
                    controller.ChaptersChanged += Controller_ChaptersChanged;
                    controller.StatusChanged += Controller_StatusChanged;
                }
                Rebuild();
                lblStatus.Text = controller?.StatusText;
            }
        }

        /// <summary>
        /// 获取或设置是否固定（不自动隐藏）
        /// </summary>
        public bool IsPinned
        {
            get { return btnPin.IsChecked == true; }
            set
            {
                updatingPin = true;
                btnPin.IsChecked = value;
                updatingPin = false;
            }
        }

        /// <summary>
        /// 获取是否有菜单处于打开状态（此时不应自动隐藏）
        /// </summary>
        public bool IsMenuOpen
        {
            get { return menuChapter.IsOpen || mnuOperations.IsSubmenuOpen; }
        }

        /// <summary>
        /// 让列表获得焦点
        /// </summary>
        public void FocusList()
        {
            ListBoxItem container = lstChapters.SelectedItem == null ? null :
                lstChapters.ItemContainerGenerator.ContainerFromItem(lstChapters.SelectedItem) as ListBoxItem;
            if (container != null)
            {
                container.Focus();
            }
            else
            {
                lstChapters.Focus();
            }
        }

        /// <summary>
        /// 选中指定位置所在的章节（折叠时选中可见的上级章节）
        /// </summary>
        public void SelectChapterAt(int index)
        {
            if (controller == null)
            {
                return;
            }
            IReadOnlyList<Chapter> chapters = controller.Chapters;
            int i = controller.FindChapterIndex(index);
            if (i < 0)
            {
                lstChapters.SelectedItem = null;
                return;
            }
            // 被折叠的章节：向前找到可见的上级
            int level = chapters[i].Level;
            ChapterItem item;
            while (!visibleItems.TryGetValue(chapters[i], out item))
            {
                do
                {
                    i--;
                }
                while (i >= 0 && chapters[i].Level >= level);
                if (i < 0)
                {
                    return;
                }
                level = chapters[i].Level;
            }
            if (!ReferenceEquals(lstChapters.SelectedItem, item))
            {
                lstChapters.SelectedItem = item;
            }
            lstChapters.ScrollIntoView(item);
        }

        #region 列表

        private void Controller_ChaptersChanged(object sender, EventArgs e)
        {
            Rebuild();
        }

        private void Controller_StatusChanged(object sender, EventArgs e)
        {
            lblStatus.Text = controller.StatusText;
        }

        /// <summary>
        /// 按章节列表与折叠状态重新生成显示的项
        /// </summary>
        private void Rebuild()
        {
            Chapter selected = (lstChapters.SelectedItem as ChapterItem)?.Chapter;
            items.Clear();
            visibleItems.Clear();
            if (controller == null)
            {
                return;
            }
            IReadOnlyList<Chapter> chapters = controller.Chapters;
            // 删除已不存在的章节的折叠状态
            collapsed.IntersectWith(chapters);

            List<ChapterItem> list = new List<ChapterItem>(chapters.Count);
            int hideAbove = int.MaxValue;
            for (int i = 0; i < chapters.Count; i++)
            {
                Chapter chapter = chapters[i];
                if (chapter.Level > hideAbove)
                {
                    continue;
                }
                hideAbove = int.MaxValue;
                bool hasChildren = i + 1 < chapters.Count && chapters[i + 1].Level > chapter.Level;
                bool isCollapsed = hasChildren && collapsed.Contains(chapter);
                if (isCollapsed)
                {
                    hideAbove = chapter.Level;
                }
                ChapterItem item = new ChapterItem(chapter, hasChildren, !isCollapsed, IndentWidth);
                list.Add(item);
                visibleItems[chapter] = item;
            }
            foreach (ChapterItem item in list)
            {
                items.Add(item);
            }
            if (selected != null && visibleItems.TryGetValue(selected, out ChapterItem selectedItem))
            {
                lstChapters.SelectedItem = selectedItem;
            }
        }

        private void Toggle(ChapterItem item)
        {
            if (item == null || !item.HasChildren)
            {
                return;
            }
            if (!collapsed.Remove(item.Chapter))
            {
                collapsed.Add(item.Chapter);
            }
            Rebuild();
            if (visibleItems.TryGetValue(item.Chapter, out ChapterItem current))
            {
                lstChapters.SelectedItem = current;
                lstChapters.ScrollIntoView(current);
            }
        }

        private void Glyph_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            ChapterItem item = (sender as FrameworkElement)?.DataContext as ChapterItem;
            if (item != null && item.HasChildren)
            {
                e.Handled = true;
                suppressJump = true;
                Toggle(item);
            }
        }

        private void Item_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (suppressJump)
            {
                suppressJump = false;
                return;
            }
            // 按住 Ctrl 或 Shift 是在多选，不跳转
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0)
            {
                return;
            }
            ChapterItem item = (sender as ListBoxItem)?.DataContext as ChapterItem;
            if (item != null)
            {
                JumpRequested?.Invoke(this, item.Chapter.Position);
            }
        }

        private void LstChapters_KeyDown(object sender, KeyEventArgs e)
        {
            ChapterItem item = lstChapters.SelectedItem as ChapterItem;
            if (item == null)
            {
                return;
            }
            switch (e.Key)
            {
                case Key.Enter:
                    JumpRequested?.Invoke(this, item.Chapter.Position);
                    e.Handled = true;
                    break;
                case Key.Left:
                    if (item.HasChildren && item.IsExpanded)
                    {
                        Toggle(item);
                    }
                    e.Handled = true;
                    break;
                case Key.Right:
                    if (item.HasChildren && !item.IsExpanded)
                    {
                        Toggle(item);
                    }
                    e.Handled = true;
                    break;
                case Key.Delete:
                    DeleteSelected();
                    e.Handled = true;
                    break;
                case Key.F2:
                    controller?.Rename(item.Chapter);
                    e.Handled = true;
                    break;
            }
        }

        private void LstChapters_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            // 在列表空白处或没有选中项时不显示章节菜单
            if (lstChapters.SelectedItem == null)
            {
                e.Handled = true;
            }
        }

        private Chapter SelectedChapter
        {
            get { return (lstChapters.SelectedItem as ChapterItem)?.Chapter; }
        }

        #endregion

        #region 菜单

        private void MenuJump_Click(object sender, RoutedEventArgs e)
        {
            Chapter chapter = SelectedChapter;
            if (chapter != null)
            {
                JumpRequested?.Invoke(this, chapter.Position);
            }
        }

        private void MenuRename_Click(object sender, RoutedEventArgs e)
        {
            controller?.Rename(SelectedChapter);
        }

        private void MenuLevelUp_Click(object sender, RoutedEventArgs e)
        {
            controller?.ChangeLevel(SelectedChapter, -1);
        }

        private void MenuLevelDown_Click(object sender, RoutedEventArgs e)
        {
            controller?.ChangeLevel(SelectedChapter, 1);
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelected();
        }

        /// <summary>
        /// 删除选中的章节（可多选）。删除后选中下一个章节，便于连续删除
        /// </summary>
        private void DeleteSelected()
        {
            if (controller == null || lstChapters.SelectedItems.Count == 0)
            {
                return;
            }
            List<Chapter> selected = new List<Chapter>();
            int lastIndex = -1;
            foreach (object obj in lstChapters.SelectedItems)
            {
                if (obj is ChapterItem item)
                {
                    selected.Add(item.Chapter);
                    lastIndex = Math.Max(lastIndex, items.IndexOf(item));
                }
            }
            Chapter following = lastIndex >= 0 && lastIndex + 1 < items.Count ? items[lastIndex + 1].Chapter : null;
            controller.Remove(selected);
            if (following != null && visibleItems.TryGetValue(following, out ChapterItem next))
            {
                lstChapters.SelectedItem = next;
                lstChapters.ScrollIntoView(next);
                FocusList();
            }
        }

        private void MnuOperations_SubmenuOpened(object sender, RoutedEventArgs e)
        {
            mnuItemInline.IsChecked = CommonFunc.Config.ChapterInlineTitles;
        }

        private void MenuInline_Click(object sender, RoutedEventArgs e)
        {
            CommonFunc.Config.ChapterInlineTitles = mnuItemInline.IsChecked;
        }

        private void MenuExtract_Click(object sender, RoutedEventArgs e)
        {
            controller?.Extract();
        }

        private void MenuAdd_Click(object sender, RoutedEventArgs e)
        {
            AddRequested?.Invoke(this, EventArgs.Empty);
        }

        private void MenuExpandAll_Click(object sender, RoutedEventArgs e)
        {
            collapsed.Clear();
            Rebuild();
        }

        private void MenuCollapseAll_Click(object sender, RoutedEventArgs e)
        {
            if (controller == null)
            {
                return;
            }
            IReadOnlyList<Chapter> chapters = controller.Chapters;
            for (int i = 0; i + 1 < chapters.Count; i++)
            {
                if (chapters[i + 1].Level > chapters[i].Level)
                {
                    collapsed.Add(chapters[i]);
                }
            }
            Rebuild();
        }

        private void MenuImport_Click(object sender, RoutedEventArgs e)
        {
            controller?.Import();
        }

        private void MenuExport_Click(object sender, RoutedEventArgs e)
        {
            controller?.Export();
        }

        private void MenuClear_Click(object sender, RoutedEventArgs e)
        {
            controller?.Clear();
        }

        private void BtnPin_Changed(object sender, RoutedEventArgs e)
        {
            if (!updatingPin)
            {
                PinnedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        #endregion

        #region 改变宽度

        private void ThumbResize_DragDelta(object sender, DragDeltaEventArgs e)
        {
            double width = double.IsNaN(Width) ? ActualWidth : Width;
            Width = Math.Max(MinPanelWidth, Math.Min(MaxPanelWidth, width + e.HorizontalChange));
        }

        private void ThumbResize_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            WidthCommitted?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        /// <summary>
        /// 列表中显示的一项（内容不变，折叠或修改时整体重新生成；
        /// 实现 INotifyPropertyChanged 只是为了让绑定不使用 PropertyDescriptor）
        /// </summary>
        private sealed class ChapterItem : INotifyPropertyChanged
        {
            public ChapterItem(Chapter chapter, bool hasChildren, bool isExpanded, int indentWidth)
            {
                Chapter = chapter;
                HasChildren = hasChildren;
                IsExpanded = isExpanded;
                Indent = new Thickness((Math.Max(1, chapter.Level) - 1) * indentWidth, 0, 0, 0);
            }

            public event PropertyChangedEventHandler PropertyChanged
            {
                add { }
                remove { }
            }

            public Chapter Chapter { get; }

            public bool HasChildren { get; }

            public bool IsExpanded { get; }

            public Thickness Indent { get; }

            public string Title
            {
                get { return Chapter.Title; }
            }

            public string Glyph
            {
                get { return HasChildren ? (IsExpanded ? "▾" : "▸") : string.Empty; }
            }

            public FontWeight Weight
            {
                get { return Chapter.Level == 1 && HasChildren ? FontWeights.Bold : FontWeights.Normal; }
            }
        }
    }
}
