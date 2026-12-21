using System;
using System.Windows;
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
        private int backColor;

        public SettingWindow()
        {
            InitializeComponent();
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
