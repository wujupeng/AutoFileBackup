using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AutoFileSystem.Admin.Views
{
    public partial class AddBackupWizardView : UserControl
    {
        private int _currentStep = 1;

        public AddBackupWizardView()
        {
            InitializeComponent();
            ShowStep(1);
        }

        public void ShowStep(int step)
        {
            _currentStep = step;

            // Change Next Button text on last step
            if (_currentStep == 5)
            {
                BtnNext.Content = "提交";
            }
            else
            {
                BtnNext.Content = "继续 →";
            }
            
            // Update UI Content
            switch (step)
            {
                case 1:
                    WizardContent.Content = new AddBackupStep1View();
                    UpdateStepIndicator(Step1Circle, true);
                    UpdateStepIndicator(Step2Circle, false);
                    break;
                case 2:
                    WizardContent.Content = new AddBackupStep2View();
                    UpdateStepIndicator(Step1Circle, false); 
                    UpdateStepIndicator(Step2Circle, true);
                    UpdateStepIndicator(Step3Circle, false);
                    break;
                case 3:
                    WizardContent.Content = new AddBackupStep3View();
                    UpdateStepIndicator(Step1Circle, false); 
                    UpdateStepIndicator(Step2Circle, false);
                    UpdateStepIndicator(Step3Circle, true);
                    UpdateStepIndicator(Step4Circle, false);
                    UpdateStepIndicator(Step5Circle, false);
                    break;
                case 4:
                    WizardContent.Content = new AddBackupStep4View();
                    UpdateStepIndicator(Step1Circle, false); 
                    UpdateStepIndicator(Step2Circle, false);
                    UpdateStepIndicator(Step3Circle, false);
                    UpdateStepIndicator(Step4Circle, true);
                    UpdateStepIndicator(Step5Circle, false);
                    break;
                case 5:
                    WizardContent.Content = new AddBackupStep5View();
                    UpdateStepIndicator(Step1Circle, false); 
                    UpdateStepIndicator(Step2Circle, false);
                    UpdateStepIndicator(Step3Circle, false);
                    UpdateStepIndicator(Step4Circle, false);
                    UpdateStepIndicator(Step5Circle, true);
                    break;
                default:
                    // Finish wizard
                    if (Application.Current.MainWindow is MainWindow mw)
                    {
                        // Add dummy job for now
                        mw.AddJob(new AutoFileSystem.Shared.BackupJob 
                        { 
                            Name = "1号备份任务", 
                            SourcePath = "1文件夹的备份",
                            Schedule = "Daily 13:00",
                            LastResult = "Pending"
                        });
                        mw.NavigateTo("Home");
                    }
                    break;
            }
        }

        public void GoToStep2Detail()
        {
             WizardContent.Content = new AddBackupStep2DetailView();
             UpdateStepIndicator(Step2Circle, true);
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
                mw.NavigateTo("CreateBackup"); // Go back to selection screen
            }
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            ShowStep(_currentStep + 1);
        }
    }
}
