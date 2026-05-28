using System.Windows;
using System.Windows.Controls;
using AutoFileSystem.Shared;

namespace AutoFileSystem.Admin.Views
{
    public partial class HomeView : UserControl
    {
        public HomeView()
        {
            InitializeComponent();
        }

        public void AppendLog(string message)
        {
            LogOutput.AppendText(message);
            LogOutput.ScrollToEnd();
        }

        private void CreateBackup_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mw)
            {
                mw.NavigateTo("CreateBackup");
            }
        }

        private void RunBackup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BackupJob job)
            {
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.TriggerBackup(job);
                }
            }
        }

        private void StopBackup_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BackupJob job)
            {
                if (Application.Current.MainWindow is MainWindow mw)
                {
                    mw.StopBackup(job);
                }
            }
        }
    }
}
