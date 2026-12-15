using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using Tricycle.UI.Localization;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Tricycle.UI.Windows
{
    /// <summary>
    /// Interaction logic for AboutWindow.xaml
    /// </summary>
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();

            Title = Strings.Get("AboutTitle");
            lblCopyright.Content = Strings.Get("Copyright");
            lblLicense.Content = Strings.Get("License");
            txtFfmpegNotice.Text = Strings.Get("FfmpegNotice");
        }

        public string Version
        {
            get
            {
                var version = Assembly.GetExecutingAssembly().GetName().Version;

                return Strings.Format("Version", $"{version.Major}.{version.Minor}.{version.Build}");
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IconHelper.RemoveIcon(this);
        }
    }
}
