using System;
using System.Windows;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 软件简介与发布履历窗口
    /// </summary>
    public partial class ReleaseHistoryWindow : Window
    {
        public ReleaseHistoryWindow()
        {
            InitializeComponent();
        }

        private void Window_ContentRendered(object sender, EventArgs e)
        {
            tbxIntroduction.Text = Properties.Resources.Introduction;
            tbxReleaseHistory.Text = Properties.Resources.ReleaseHistory;
        }
    }
}
