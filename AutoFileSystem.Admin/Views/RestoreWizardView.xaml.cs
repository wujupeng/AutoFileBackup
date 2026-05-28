using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AutoFileSystem.Admin.Views
{
    public partial class RestoreWizardView : UserControl
    {
        private int _currentStep = 1;

        public RestoreWizardView()
        {
            InitializeComponent();
            ShowStep(1);
        }

        private void ShowStep(int step)
        {
            _currentStep = step;
            
            // Update UI Content
            switch (step)
            {
                case 1:
                    WizardContent.Content = new RestoreStep1SelectFilesView();
                    UpdateStepIndicator(Step1Circle, true);
                    UpdateStepIndicator(Step2Circle, false);
                    BtnNext.Content = "继续 →";
                    break;
                case 2:
                    WizardContent.Content = new RestoreStep2OptionsView();
                    UpdateStepIndicator(Step1Circle, false); 
                    UpdateStepIndicator(Step2Circle, true);
                    BtnNext.Content = "提交";
                    break;
                case 3:
                    // Progress View - No steps indicator active or keep last one?
                    // Let's just show content and hide footer if needed, or keep it for "Finish"
                    WizardContent.Content = new RestoreProgressView();
                    // Hide footer buttons as progress view handles its own flow/status
                    // Or change "Cancel" to "Close"
                    BtnNext.Visibility = Visibility.Collapsed;
                    break;
            }
        }

        private void UpdateStepIndicator(Ellipse circle, bool active)
        {
            if (active)
            {
                circle.Fill = (SolidColorBrush)new BrushConverter().ConvertFrom("#3B82F6");
                circle.Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom("#3B82F6");
            }
            else
            {
                circle.Fill = Brushes.White;
                circle.Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom("#E5E7EB");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
             if (Application.Current.MainWindow is MainWindow mw)
            {
                mw.NavigateTo("Restore"); // Back to restore list
            }
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            ShowStep(_currentStep + 1);
        }
    }
}
