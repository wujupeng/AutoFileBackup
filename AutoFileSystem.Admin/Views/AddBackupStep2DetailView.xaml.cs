using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AutoFileSystem.Admin.Views
{
    public partial class AddBackupStep2DetailView : UserControl
    {
        public AddBackupStep2DetailView()
        {
            InitializeComponent();
        }

        private void Tab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                // Reset styles
                BtnBrowse.Style = (Style)FindResource("TabButtonStyle");
                BtnManual.Style = (Style)FindResource("TabButtonStyle");

                // Set Active
                btn.Style = (Style)FindResource("ActiveTabButtonStyle");

                if (btn == BtnBrowse)
                {
                    BrowseView.Visibility = Visibility.Visible;
                    ManualView.Visibility = Visibility.Collapsed;
                }
                else
                {
                    BrowseView.Visibility = Visibility.Collapsed;
                    ManualView.Visibility = Visibility.Visible;
                }
            }
        }

        private void ChangeDest_Click(object sender, RoutedEventArgs e)
        {
             // Find parent wizard and navigate back to step 2 selection
             // This requires some loose coupling or event, for prototype we can try to find the wizard view
             var parent = FindParent<AddBackupWizardView>(this);
             if (parent != null)
             {
                 parent.ShowStep(2); // Back to selection
             }
        }

        private void AddAdvanced_Click(object sender, RoutedEventArgs e)
        {
            AdvancedPopup.IsOpen = true;
        }

        private void SkipTest_Click(object sender, RoutedEventArgs e)
        {
            TestPopup.IsOpen = false;
            // Navigate to next step
             var parent = FindParent<AddBackupWizardView>(this);
             if (parent != null)
             {
                 parent.ShowStep(3);
             }
        }

        private void RunTest_Click(object sender, RoutedEventArgs e)
        {
             // Simulate test
             MessageBox.Show("Connection Successful!", "Test Result", MessageBoxButton.OK, MessageBoxImage.Information);
             TestPopup.IsOpen = false;
        }

        private void TestDest_Click(object sender, RoutedEventArgs e)
        {
            TestPopup.IsOpen = true;
        }

        public static T? FindParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindParent<T>(parentObject);
        }
    }
}
