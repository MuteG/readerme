using System;
using System.Windows;
using GPSoft.Tools.ReaderMe.Common;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 查找窗口（非模态、单例）
    /// </summary>
    public partial class FindWindow : Window
    {
        private static FindWindow _FindWindow = null;

        private FindWindow()
        {
            InitializeComponent();
        }

        public static FindWindow GetInstance(Window owner)
        {
            if (null == _FindWindow)
            {
                _FindWindow = new FindWindow();
                _FindWindow.Owner = owner;
            }
            return _FindWindow;
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _FindWindow = null;
        }

        /// <summary>
        /// 显示当前的查找条件
        /// </summary>
        public void LoadStatus()
        {
            tbxFindWord.Text = CommonFunc.FindStatus.SelectedString;
            cbxCase.IsChecked = CommonFunc.FindStatus.MatchCase;
            cbxWholeWord.IsChecked = CommonFunc.FindStatus.WholeWord;
            rbtnUp.IsChecked = CommonFunc.FindStatus.Reverse;
            rbtnDown.IsChecked = !CommonFunc.FindStatus.Reverse;
            tbxFindWord.Focus();
            tbxFindWord.SelectAll();
        }

        private void SaveStatus()
        {
            CommonFunc.FindStatus.MatchCase = cbxCase.IsChecked == true;
            CommonFunc.FindStatus.SelectedString = tbxFindWord.Text.Trim();
            CommonFunc.FindStatus.WholeWord = cbxWholeWord.IsChecked == true;
            CommonFunc.FindStatus.Reverse = rbtnUp.IsChecked == true;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void BtnFindNext_Click(object sender, RoutedEventArgs e)
        {
            SaveStatus();
            CommonFunc.TextController.FindNext();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            CommonFunc.TextController.ClearAllHighLight();
        }

        private void BtnFindCount_Click(object sender, RoutedEventArgs e)
        {
            SaveStatus();
            MessageBox.Show(this, "统计总数：" + CommonFunc.TextController.CountMatches().ToString(), "查找");
        }

        private void BtnFindAll_Click(object sender, RoutedEventArgs e)
        {
            SaveStatus();
            CommonFunc.TextController.HighLightAll();
        }
    }
}
