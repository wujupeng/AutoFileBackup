using System.Windows;
using System.Windows.Controls;

namespace AutoFileSystem.Admin.Views
{
    public partial class AddBackupStep4View : UserControl
    {
        public AddBackupStep4View()
        {
            InitializeComponent();
        }

        private void ScheduleTypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CustomSchedulePanel == null) return;

            if (ScheduleTypeCombo.SelectedIndex == 4) // Custom
            {
                CustomSchedulePanel.Visibility = Visibility.Visible;
            }
            else
            {
                CustomSchedulePanel.Visibility = Visibility.Collapsed;
            }
        }
    }
}
