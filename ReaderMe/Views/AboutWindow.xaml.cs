using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;
using GPSoft.Tools.ReaderMe.Logging;

namespace GPSoft.Tools.ReaderMe.Views
{
    /// <summary>
    /// 关于窗口
    /// </summary>
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            this.Title = String.Format("关于 {0}", AssemblyTitle);
            this.labelProductName.Text = AssemblyProduct;
            this.labelVersion.Text = String.Format("版本 {0}", AssemblyVersion);
            this.labelCopyright.Text = AssemblyCopyright;
            this.textBoxDescription.Text = AssemblyDescription + "文本阅读器\r\n作者邮箱：gaoyunpeng1982@gmail.com";
        }

        #region 程序集属性访问器

        private static T GetAttribute<T>() where T : Attribute
        {
            return Assembly.GetExecutingAssembly().GetCustomAttribute<T>();
        }

        public string AssemblyTitle
        {
            get
            {
                AssemblyTitleAttribute attribute = GetAttribute<AssemblyTitleAttribute>();
                if (attribute != null && attribute.Title != "")
                {
                    return attribute.Title;
                }
                return Assembly.GetExecutingAssembly().GetName().Name;
            }
        }

        public string AssemblyVersion
        {
            get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
        }

        public string AssemblyDescription
        {
            get { return GetAttribute<AssemblyDescriptionAttribute>()?.Description ?? ""; }
        }

        public string AssemblyProduct
        {
            get { return GetAttribute<AssemblyProductAttribute>()?.Product ?? ""; }
        }

        public string AssemblyCopyright
        {
            get { return GetAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? ""; }
        }

        public string AssemblyCompany
        {
            get { return GetAttribute<AssemblyCompanyAttribute>()?.Company ?? ""; }
        }

        #endregion

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "打开链接时发生了错误：" + e.Uri.AbsoluteUri);
                MessageBox.Show(this, "Unable to open link that was clicked.");
            }
            e.Handled = true;
        }
    }
}
