using System.Windows;
using System.Windows.Controls;
using CiiSysBkTool.Shared;

namespace CiiSysBkTool.Admin.Views
{
    public partial class CreateBackupView : UserControl
    {
        public CreateBackupView()
        {
            InitializeComponent();
        }

        private void AddBackup_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mw)
            {
                mw.NavigateTo("AddBackupWizard");
            }
        }
    }
}
