using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AutoFileSystem.Admin.Views
{
    public partial class AddBackupStep2View : UserControl
    {
        public AddBackupStep2View()
        {
            InitializeComponent();
        }

        private void SelectFileSystem_Click(object sender, RoutedEventArgs e)
        {
             var parent = FindParent<AddBackupWizardView>(this);
             if (parent != null)
             {
                 parent.GoToStep2Detail();
             }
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
