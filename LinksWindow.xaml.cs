using System.Windows;

using FPCGovInfo.Models;

namespace FPCGovInfo
{
    /// <summary>
    /// Lógica interna para LinksWindow.xaml
    /// </summary>
    public partial class LinksWindow : Window
    {
        public LinksWindow(List<Link> links)
        {
            InitializeComponent();
            LinksList.ItemsSource = links;
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
    }
}
