using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using GPSoft.Tools.ReaderMe.Common;
using GPSoft.Tools.ReaderMe.Helper;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 设置窗口
    /// </summary>
    public partial class SettingWindow : Window
    {
        private static readonly int[] FontSizes = { 8, 9, 10, 11, 12, 14, 16, 18, 20, 22, 24, 26, 28, 36, 48, 72 };

        /// <summary>
        /// 字体下拉框中的一项
        /// </summary>
        public sealed class FontItem
        {
            public FontItem(FontFamily family)
            {
                Family = family;
                Source = family.Source;
                DisplayName = GetLocalizedName(family);
            }

            public FontFamily Family { get; private set; }
            public string Source { get; private set; }
            public string DisplayName { get; private set; }

            /// <summary>
            /// 是否与指定的字体名相符（字体名可能是英文名，也可能是本地化名称）
            /// </summary>
            public bool Matches(string name)
            {
                if (string.Equals(Source, name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
                return Family.FamilyNames.Values.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            }

            private static string GetLocalizedName(FontFamily family)
            {
                string name;
                XmlLanguage language = XmlLanguage.GetLanguage(System.Globalization.CultureInfo.CurrentUICulture.IetfLanguageTag);
                if (family.FamilyNames.TryGetValue(language, out name))
                {
                    return name;
                }
                if (family.FamilyNames.TryGetValue(XmlLanguage.GetLanguage("zh-cn"), out name))
                {
                    return name;
                }
                return family.Source;
            }
        }

        private int backColor;
        private List<FontItem> fontItems;

        public SettingWindow()
        {
            InitializeComponent();
        }

        private void LoadFontSetting()
        {
            fontItems = Fonts.SystemFontFamilies
                .Select(f => new FontItem(f))
                .OrderBy(f => f.DisplayName, StringComparer.CurrentCulture)
                .ToList();
            cbxFontName.ItemsSource = fontItems;
            string fontName = CommonFunc.Config.FontName;
            FontItem current = fontItems.FirstOrDefault(f => f.Matches(fontName));
            if (current == null)
            {
                // 配置中的字体在本机不存在时仍保留该名称
                current = new FontItem(new FontFamily(fontName));
                fontItems.Insert(0, current);
                cbxFontName.Items.Refresh();
            }
            cbxFontName.SelectedItem = current;

            cbxFontSize.ItemsSource = FontSizes;
            cbxFontSize.Text = CommonFunc.Config.FontSize.ToString();
            UpdateFontPreview();
        }

        private int GetSelectedFontSize()
        {
            int size;
            if (!int.TryParse(cbxFontSize.Text.Trim(), out size))
            {
                size = CommonFunc.Config.FontSize;
            }
            return Math.Max(1, Math.Min(200, size));
        }

        private void FontSetting_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                // 下拉选择时 Text 稍后才更新，延迟刷新预览
                Dispatcher.BeginInvoke(new Action(UpdateFontPreview), System.Windows.Threading.DispatcherPriority.Input);
            }
        }

        private void UpdateFontPreview()
        {
            FontItem item = cbxFontName.SelectedItem as FontItem;
            if (item != null)
            {
                lblFontPreview.FontFamily = item.Family;
            }
            lblFontPreview.FontSize = WindowHelper.PointToPixel(GetSelectedFontSize());
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            WindowHelper.SetOpacity(this, CommonFunc.Config.Opacity);
            numOpacity.Text = CommonFunc.Config.Opacity.ToString();
            tbxNormalScrollInterval.Text = CommonFunc.Config.NormalAutoScrollInterval.ToString();
            tbxNormalScrollRows.Text = CommonFunc.Config.NormalAutoScrollRows.ToString();
            tbxMiniScrollInterval.Text = CommonFunc.Config.MiniAutoScrollInterval.ToString();
            tbxMiniScrollRows.Text = CommonFunc.Config.MiniAutoScrollRows.ToString();
            backColor = CommonFunc.Config.BackColor;
            pbxBackColor.Background = new SolidColorBrush(WindowHelper.ToColor(backColor));
            LoadFontSetting();
            numOpacity.Focus();
            numOpacity.SelectAll();
        }

        private static int ParseNumber(TextBox textBox, int defaultValue, int min, int max)
        {
            int value;
            if (!int.TryParse(textBox.Text.Trim(), out value))
            {
                value = defaultValue;
            }
            return Math.Max(min, Math.Min(max, value));
        }

        private void BtnEnter_Click(object sender, RoutedEventArgs e)
        {
            CommonFunc.Config.Opacity = ParseNumber(numOpacity, CommonFunc.Config.Opacity, 1, 100);
            CommonFunc.Config.NormalAutoScrollInterval = ParseNumber(tbxNormalScrollInterval, Constants.DEFAULT_AUTOSCROLL_INTERVAL, 1, 999);
            CommonFunc.Config.NormalAutoScrollRows = ParseNumber(tbxNormalScrollRows, Constants.DEFAULT_AUTOSCROLL_ROWS, 1, 999);
            CommonFunc.Config.MiniAutoScrollInterval = ParseNumber(tbxMiniScrollInterval, Constants.DEFAULT_AUTOSCROLL_INTERVAL, 1, 999);
            CommonFunc.Config.MiniAutoScrollRows = ParseNumber(tbxMiniScrollRows, Constants.DEFAULT_AUTOSCROLL_ROWS, 1, 999);
            CommonFunc.Config.BackColor = backColor;
            FontItem fontItem = cbxFontName.SelectedItem as FontItem;
            if (fontItem != null)
            {
                CommonFunc.Config.FontName = fontItem.Source;
            }
            CommonFunc.Config.FontSize = GetSelectedFontSize();
            this.DialogResult = true;
        }

        // 透明度输入框中按回车直接确定
        private void NumOpacity_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnEnter_Click(sender, e);
                e.Handled = true;
            }
        }

        // 只允许输入数字
        private void NumberBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            foreach (char c in e.Text)
            {
                if (!char.IsDigit(c))
                {
                    e.Handled = true;
                    return;
                }
            }
        }

        private void NumberBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            string text = e.DataObject.GetData(typeof(string)) as string;
            int value;
            if (text == null || !int.TryParse(text.Trim(), out value) || value < 0)
            {
                e.CancelCommand();
            }
        }

        private void PbxBackColor_Click(object sender, RoutedEventArgs e)
        {
            int color = backColor;
            if (CommonDialogs.ShowColorDialog(this, ref color))
            {
                backColor = color;
                pbxBackColor.Background = new SolidColorBrush(WindowHelper.ToColor(backColor));
            }
        }
    }
}
