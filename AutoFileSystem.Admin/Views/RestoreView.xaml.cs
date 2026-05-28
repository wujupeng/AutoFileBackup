using System.Windows;
using System.Windows.Controls;
using AutoFileSystem.Shared;

namespace AutoFileSystem.Admin.Views
{
    public partial class RestoreView : UserControl
    {
        public RestoreView()
        {
            InitializeComponent();
        }

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BackupJob job)
            {
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.NavigateTo("RestoreWizard");
                }
            }
        }
    }
}
