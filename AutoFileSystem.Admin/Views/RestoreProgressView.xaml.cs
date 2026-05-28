using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace AutoFileSystem.Admin.Views
{
    public class LogEntry
    {
        public string Time { get; set; } = "";
        public string Message { get; set; } = "";
    }

    public partial class RestoreProgressView : UserControl
    {
        public ObservableCollection<LogEntry> Logs { get; set; } = new();

        public RestoreProgressView()
        {
            InitializeComponent();
            DataContext = this;
            LoadMockData();
        }

        private async void LoadMockData()
        {
            Logs.Add(new LogEntry { Time = "2026年1月21日 08:19:02", Message = "Backend event: List - Started: ()..." });
            Logs.Add(new LogEntry { Time = "2026年1月21日 08:19:02", Message = "Setting custom SQLite option 'cache_size=-164864'..." });
            Logs.Add(new LogEntry { Time = "2026年1月21日 08:19:02", Message = "操作 Restore 已开始..." });

            // Simulate progress
            await Task.Delay(2000);
            Logs.Insert(0, new LogEntry { Time = "2026年1月21日 08:20:15", Message = "操作 ListFolder 已完成..." });
            
            await Task.Delay(2000);
            SuccessPanel.Visibility = System.Windows.Visibility.Visible;
            StatusText.Text = "";
            LoadingSpinner.Visibility = System.Windows.Visibility.Collapsed;
        }
    }
}
