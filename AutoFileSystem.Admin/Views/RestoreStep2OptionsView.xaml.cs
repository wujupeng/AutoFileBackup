using System.Windows;
using System.Windows.Controls;

namespace AutoFileSystem.Admin.Views
{
    public partial class RestoreStep2OptionsView : UserControl
    {
        public RestoreStep2OptionsView()
        {
            InitializeComponent();
        }

        private void RadioPickLocation_Checked(object sender, RoutedEventArgs e)
        {
            if (PickLocationPanel != null) PickLocationPanel.Visibility = Visibility.Visible;
        }

        private void RadioPickLocation_Unchecked(object sender, RoutedEventArgs e)
        {
            if (PickLocationPanel != null) PickLocationPanel.Visibility = Visibility.Collapsed;
        }
    }
}
