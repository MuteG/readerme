using System.Windows;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 输入对话框
    /// </summary>
    public partial class InputDialog : Window
    {
        public InputDialog()
        {
            InitializeComponent();
            Loaded += (s, e) => tbxInput.Focus();
        }

        private void BtnEnter_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
        }

        /// <summary>
        /// 显示对话框
        /// </summary>
        /// <param name="owner">所有者窗口</param>
        /// <param name="info">提示信息</param>
        /// <param name="defaultText">默认输入内容</param>
        /// <returns>输入的内容，取消时返回空字符串</returns>
        public string MyShowDialog(Window owner, string info, string defaultText = "")
        {
            if (string.IsNullOrEmpty(info))
            {
                info = "请输入";
            }
            this.Owner = owner;
            this.lblInfoMessage.Text = info;
            this.tbxInput.Text = defaultText;
            this.tbxInput.SelectAll();
            return this.ShowDialog() == true ? tbxInput.Text.Trim() : string.Empty;
        }
    }
}
