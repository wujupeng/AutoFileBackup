using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms; // For NotifyIcon
using Microsoft.Win32; // For OpenFileDialog
using System.IO;
using System.Collections.Generic;
using System.Text.Json; // For Config
using System.Threading.Tasks;
using System.Diagnostics;
using System.Security.Principal;
using AutoFileSystem.Shared;

namespace AutoFileBackup
{
    public class BackupTaskConfig
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "Task";
        public string SourcePath { get; set; } = "";
        public string DestinationPath { get; set; } = "";
        public int SourceType { get; set; } = 1; // 0=File, 1=Folder
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string SrcUsername { get; set; } = "";
        public string SrcPassword { get; set; } = "";
        public bool EcoMode { get; set; } = false;
        public int FrequencyMinutes { get; set; } = 10;
        public bool Incremental { get; set; } = false;
        public bool IsRunning { get; set; } = false;
    }

    public class AppConfig
    {
        public List<BackupTaskConfig> Tasks { get; set; } = new List<BackupTaskConfig>();
        public bool AutoStart { get; set; } = false;
        public string Language { get; set; } = "en";
        public string ServerUrl { get; set; } = "http://192.168.2.80:35000/backuphub";
        public bool AllowRemoteControl { get; set; } = true;
        public int RemoteStreamFps { get; set; } = 10;
        public int RemoteStreamJpegQuality { get; set; } = 60;
        public int RemoteStreamMonitorIndex { get; set; } = 0;

        // Legacy Support
        public string SourcePath { get; set; } = "";
        public string DestinationPath { get; set; } = "";
        public int SourceType { get; set; } = 1;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public int FrequencyMinutes { get; set; } = 10;
        public bool Incremental { get; set; } = false;
    }

    public class BackupTask
    {
        public BackupTaskConfig Config { get; set; }
        public BackupService Service { get; set; }
        public System.Windows.Controls.Button? Button { get; set; }

        public BackupTask(BackupTaskConfig config)
        {
            Config = config;
            Service = new BackupService();
        }
    }

    public partial class MainWindow : Window
    {
        private const string DefaultServerUrl = "http://192.168.2.80:35000/backuphub";
        private List<BackupTask> _tasks = new List<BackupTask>();
        private BackupTask? _currentTask;
        private NotifyIcon _notifyIcon = null!; // Initialized in SetupTrayIcon
        private bool _isExplicitExit = false;
        private BkSystemReporter _reporter;
        private AppConfig _globalConfig = new AppConfig();
        private readonly RemoteControlCommandHandler _remoteControlHandler = new RemoteControlCommandHandler(new InputControlService());
        private readonly RemoteStreamClient _remoteStreamClient = new RemoteStreamClient();
        private readonly string _clientVersion;

        // Translations
        private Dictionary<string, Dictionary<string, string>> _translations = new Dictionary<string, Dictionary<string, string>>();

        public MainWindow()
        {
            InitializeComponent();
            _clientVersion = GetClientVersion();
            InitializeTranslations();
            SetupTrayIcon(); // Initialize Tray Icon

            _reporter = new BkSystemReporter();
            _reporter.OnLog += Log;
            _reporter.OnError += Error;
            _reporter.OnStopRequested += (job) => Dispatcher.Invoke(() => HandleRemoteStop(job));
            _reporter.OnStartRequested += (job) => Dispatcher.Invoke(() => HandleRemoteStart(job));
            _reporter.OnDeleteRequested += (job) => Dispatcher.Invoke(() => HandleDeleteTask(job));
            _reporter.OnRemoteControlCommand += (cmd) => Task.Run(async () => await HandleRemoteControlCommandAsync(cmd));

            // Register Remote Handlers
            _reporter.OnGetDrives = HandleGetDrives;
            _reporter.OnGetDirectory = HandleGetDirectory;
            _reporter.OnExecuteCommand = HandleExecuteCommand;
            _reporter.OnUpdateTask = (job) => Dispatcher.Invoke(() => HandleUpdateTask(job));
            _reporter.OnCreateTask = (job) => Dispatcher.Invoke(() => HandleCreateTask(job));

            LoadSettings();
            _remoteControlHandler.TargetMonitorIndex = _globalConfig.RemoteStreamMonitorIndex;
            if (_globalConfig.AllowRemoteControl && !IsRunningAsAdministrator())
            {
                if (TryRestartAsAdministrator())
                {
                    return;
                }
            }

            // Connect to Server
            Task.Run(async () =>
            {
                await _reporter.ConnectAsync();
                await CheckUpdate();
            });
        }

        private async Task CheckUpdate()
        {
            // Get current version
            var version = _clientVersion;
            if (await _reporter.CheckForUpdates(version))
            {
                Dispatcher.Invoke(() =>
                {
                    var title = "Update";
                    var note = string.IsNullOrWhiteSpace(_reporter.LatestReleaseNotes) ? "" : $"\n{_reporter.LatestReleaseNotes}";
                    var prompt = $"New version available ({_reporter.LatestVersion}).{note}\nUpdate now?";
                    if (System.Windows.MessageBox.Show(prompt, title, MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    {
                        var downloadUrl = _reporter.LatestUpdateUrl ?? BuildDefaultDownloadUrl(_reporter.ServerUrl);
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = downloadUrl,
                            UseShellExecute = true
                        });
                        this.Close();
                    }
                });
            }
        }

        private static bool IsRunningAsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }

        private bool TryRestartAsAdministrator()
        {
            try
            {
                var currentExe = Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(currentExe))
                {
                    return false;
                }
                var startInfo = new ProcessStartInfo
                {
                    FileName = currentExe,
                    UseShellExecute = true,
                    Verb = "runas",
                    WorkingDirectory = AppContext.BaseDirectory
                };
                Process.Start(startInfo);
                _isExplicitExit = true;
                Dispatcher.Invoke(() => Close());
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void InitializeTask(BackupTask task)
        {
            task.Service.OnLog += (msg) => Log($"[{task.Config.Name}] {msg}");
            task.Service.OnError += (msg) => Error($"[{task.Config.Name}] {msg}");
            task.Service.SetReporter(_reporter); // Share reporter

            // Create Button
            var btn = new System.Windows.Controls.Button
            {
                Content = task.Config.Name,
                Width = 80,
                Height = 30,
                Margin = new Thickness(0, 0, 5, 0),
                Tag = task,
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 68, 68))
            };
            btn.Click += BtnTask_Click;
            task.Button = btn;
            PnlTaskButtons.Children.Add(btn);
        }

        private async Task HandleRemoteControlCommandAsync(RemoteControlCommand command)
        {
            if (!_globalConfig.AllowRemoteControl) return;
            if (string.Equals(command.Type, "RemoteStream.Start", StringComparison.OrdinalIgnoreCase))
            {
                var normalizedServerUrl = NormalizeServerUrl(_reporter.ServerUrl);
                var baseUrl = new Uri(normalizedServerUrl).GetLeftPart(UriPartial.Authority);
                var agentId = string.IsNullOrWhiteSpace(command.AgentId)
                    ? (_reporter.ConnectionId ?? Environment.MachineName)
                    : command.AgentId;
                var options = new RemoteStreamOptions
                {
                    Fps = _globalConfig.RemoteStreamFps,
                    JpegQuality = _globalConfig.RemoteStreamJpegQuality,
                    MonitorIndex = _globalConfig.RemoteStreamMonitorIndex
                };
                _remoteControlHandler.TargetMonitorIndex = options.MonitorIndex;
                await _remoteStreamClient.StartAsync(baseUrl, agentId, options);
                return;
            }
            if (string.Equals(command.Type, "RemoteStream.Stop", StringComparison.OrdinalIgnoreCase))
            {
                await _remoteStreamClient.StopAsync();
                return;
            }
            _remoteControlHandler.Handle(command);
        }

        private void BtnTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is BackupTask task)
            {
                SwitchTask(task);
            }
        }

        private void BtnAddTask_Click(object sender, RoutedEventArgs e)
        {
            if (_tasks.Count >= 5)
            {
                System.Windows.MessageBox.Show("Maximum 5 tasks allowed.");
                return;
            }

            var newConfig = new BackupTaskConfig { Name = $"Task {_tasks.Count + 1}" };
            var newTask = new BackupTask(newConfig);
            _tasks.Add(newTask);
            InitializeTask(newTask);
            SwitchTask(newTask);
        }

        private void SwitchTask(BackupTask task)
        {
            if (_currentTask != null)
            {
                SaveCurrentTaskToConfig();
                // Reset old button style
                _currentTask.Button.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 68, 68));
            }

            _currentTask = task;

            // Highlight new button
            _currentTask.Button.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 122, 204));

            LoadTaskToUI(_currentTask);
        }

        private void SaveCurrentTaskToConfig()
        {
            if (_currentTask == null) return;
            var config = _currentTask.Config;

            config.SourcePath = TxtSource.Text;
            config.DestinationPath = TxtDest.Text;
            config.Username = TxtUser.Text;
            config.Password = TxtPass.Password;
            config.SrcUsername = TxtSrcUser?.Text ?? "";
            config.SrcPassword = TxtSrcPass?.Password ?? "";
            config.EcoMode = ChkEcoMode?.IsChecked == true;
            config.Incremental = ChkIncremental.IsChecked == true;

            // Frequency
            int minutes = 10;
            if (CmbFreq.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                minutes = int.Parse(item.Tag.ToString() ?? "10");
            }
            else if (int.TryParse(CmbFreq.Text, out int custom))
            {
                minutes = custom;
            }
            config.FrequencyMinutes = minutes;
        }

        private void LoadTaskToUI(BackupTask task)
        {
            var config = task.Config;
            TxtSource.Text = config.SourcePath;
            TxtDest.Text = config.DestinationPath;
            TxtUser.Text = config.Username;
            TxtPass.Password = config.Password;
            if (TxtSrcUser != null) TxtSrcUser.Text = config.SrcUsername ?? "";
            if (TxtSrcPass != null) TxtSrcPass.Password = config.SrcPassword ?? "";
            if (ChkEcoMode != null) ChkEcoMode.IsChecked = config.EcoMode;
            ChkIncremental.IsChecked = config.Incremental;

            // Frequency
            bool found = false;
            foreach (ComboBoxItem item in CmbFreq.Items)
            {
                if (item.Tag != null && item.Tag.ToString() == config.FrequencyMinutes.ToString())
                {
                    item.IsSelected = true;
                    found = true;
                    break;
                }
            }
            if (!found) CmbFreq.Text = config.FrequencyMinutes.ToString();

            UpdateUIState();
        }

        private void UpdateUIState()
        {
            if (_currentTask == null) return;
            bool isRunning = _currentTask.Service.IsRunning;

            BtnStart.IsEnabled = !isRunning;
            BtnStop.IsEnabled = isRunning;

            TxtSource.IsEnabled = !isRunning;
            TxtDest.IsEnabled = !isRunning;
            TxtUser.IsEnabled = !isRunning;
            TxtPass.IsEnabled = !isRunning;
            CmbFreq.IsEnabled = !isRunning;
        }

        private void ClearTaskUI()
        {
            TxtSource.Text = "";
            TxtDest.Text = "";
            TxtUser.Text = "";
            TxtPass.Password = "";
            ChkIncremental.IsChecked = false;
            CmbFreq.Text = "";
            BtnStart.IsEnabled = false;
            BtnStop.IsEnabled = false;
            TxtSource.IsEnabled = false;
            TxtDest.IsEnabled = false;
            TxtUser.IsEnabled = false;
            TxtPass.IsEnabled = false;
            CmbFreq.IsEnabled = false;
        }

        private void LoadSettings()
        {
            try
            {
                string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    var config = JsonSerializer.Deserialize<AppConfig>(json);
                    if (config != null)
                    {
                        _globalConfig = config;

                        // Handle Tasks
                        if (config.Tasks != null && config.Tasks.Count > 0)
                        {
                            foreach (var taskConfig in config.Tasks)
                            {
                                if (string.IsNullOrWhiteSpace(taskConfig.Id))
                                {
                                    taskConfig.Id = Guid.NewGuid().ToString();
                                }
                                var task = new BackupTask(taskConfig);
                                _tasks.Add(task);
                                InitializeTask(task);
                            }
                        }
                        else
                        {
                            // Migration from legacy
                            var task1 = new BackupTaskConfig
                            {
                                Name = "Task 1",
                                SourcePath = config.SourcePath,
                                DestinationPath = config.DestinationPath,
                                SourceType = config.SourceType,
                                Username = config.Username,
                                Password = config.Password,
                                FrequencyMinutes = config.FrequencyMinutes,
                                Incremental = config.Incremental
                            };
                            var task = new BackupTask(task1);
                            _tasks.Add(task);
                            InitializeTask(task);
                        }

                        // Global Settings
                        ChkAutoStart.IsChecked = config.AutoStart;

                        // Set Language
                        foreach (ComboBoxItem item in CmbLang.Items)
                        {
                            if (item.Tag is string tag && tag == config.Language)
                            {
                                item.IsSelected = true;
                                break;
                            }
                        }

                        if (!string.IsNullOrEmpty(config.ServerUrl))
                            _reporter.ServerUrl = NormalizeServerUrl(config.ServerUrl);
                        else
                            _reporter.ServerUrl = DefaultServerUrl;
                    }
                }
                else
                {
                    // Default
                    BtnAddTask_Click(null, null); // Create Task 1
                }

                if (_tasks.Count > 0) SwitchTask(_tasks[0]);

                UpdateReporterConfig();
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Error loading config: " + ex.Message);
            }
        }

        private void SaveSettings()
        {
            if (_currentTask != null) SaveCurrentTaskToConfig();
            UpdateReporterConfig();
            try
            {
                // Sync tasks to global config
                _globalConfig.Tasks = _tasks.ConvertAll(t => t.Config);
                _globalConfig.AutoStart = ChkAutoStart.IsChecked == true;
                _globalConfig.ServerUrl = NormalizeServerUrl(_reporter.ServerUrl);

                // Get Language
                if (CmbLang.SelectedItem is ComboBoxItem langItem && langItem.Tag is string langCode)
                {
                    _globalConfig.Language = langCode;
                }

                string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
                string json = JsonSerializer.Serialize(_globalConfig, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(configPath, json);
            }
            catch (Exception ex)
            {
                // Ignore save errors or log them
                Log("Error saving config: " + ex.Message);
            }
        }

        private static string NormalizeServerUrl(string? rawUrl)
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
                return DefaultServerUrl;

            var text = rawUrl.Trim();
            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri))
                return DefaultServerUrl;

            var host = uri.Host;
            var port = uri.Port;
            var path = uri.AbsolutePath.TrimEnd('/');
            var isLegacyPath = string.Equals(path, "/backuphub", StringComparison.OrdinalIgnoreCase);
            var isLegacyHost = string.Equals(host, "192.168.2.128", StringComparison.OrdinalIgnoreCase) || string.Equals(host, "192.168.2.56", StringComparison.OrdinalIgnoreCase);
            var isLegacyPort = port == 35001;

            if ((isLegacyHost && (port == 35000 || port == 35001)) || (string.Equals(host, "192.168.2.80", StringComparison.OrdinalIgnoreCase) && isLegacyPort))
                return DefaultServerUrl;

            if (!isLegacyPath)
                return text;

            var builder = new UriBuilder(uri) { Path = "/backuphub" };
            return builder.Uri.ToString().TrimEnd('/');
        }

        private static string BuildDefaultDownloadUrl(string? serverUrl)
        {
            var normalized = NormalizeServerUrl(serverUrl);
            var uri = new Uri(normalized);
            var builder = new UriBuilder(uri) { Path = "/download/client.zip", Query = "" };
            return builder.Uri.ToString();
        }

        private void ChkAutoStart_Checked(object sender, RoutedEventArgs e)
        {
            SetAutoStart(true);
        }

        private void ChkAutoStart_Unchecked(object sender, RoutedEventArgs e)
        {
            SetAutoStart(false);
        }

        private void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            // Point to current executable
                            string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "";
                            if (!string.IsNullOrEmpty(exePath))
                            {
                                key.SetValue("AutoFileBackup", exePath);
                            }
                        }
                        else
                        {
                            key.DeleteValue("AutoFileBackup", false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Failed to change startup settings: " + ex.Message);
            }
        }
        private void UpdateReporterConfig()
        {
            if (_reporter == null) return;

            var allJobs = new List<AutoFileSystem.Shared.BackupJob>();

            foreach (var task in _tasks)
            {
                // Note: We need to use current UI values for the currently selected task, 
                // but for others we use their config.
                // However, SaveSettings calls SaveCurrentTaskToConfig before this, 
                // so task.Config should be up to date for the current task too IF called from SaveSettings.
                // If called from UI change, we might need to be careful.
                // Let's rely on task.Config being mostly up to date, 
                // but for the current task, we might want to ensure we capture unsaved UI changes if this is called real-time.
                // For simplicity and safety, we assume SaveCurrentTaskToConfig is called when needed.

                var job = new AutoFileSystem.Shared.BackupJob
                {
                    Id = task.Config.Id, // Important for matching
                    Name = task.Config.Name,
                    SourcePath = task.Config.SourcePath,
                    DestinationPath = task.Config.DestinationPath,
                    Username = task.Config.Username,
                    Password = task.Config.Password,
                    FrequencyMinutes = task.Config.FrequencyMinutes,
                    Incremental = task.Config.Incremental,
                    SourceType = task.Config.SourceType,
                    AutoStart = ChkAutoStart.IsChecked == true,
                    Schedule = $"Every {task.Config.FrequencyMinutes} minutes",
                    IsRunning = task.Service.IsRunning,
                    LastRun = DateTime.Now,
                    LastResult = "Ready"
                };
                allJobs.Add(job);
            }

            _reporter.UpdateConfigs(allJobs);
        }

        private void InitializeTranslations()
        {
            // English (Default)
            _translations["en"] = new Dictionary<string, string> {
                { "Title", "Auto File Backup System" },
                { "Header", "File Backup Configuration" },
                { "SourcePath", "Source Path:" },
                { "DestPath", "Destination:" },
                { "Username", "Username:" },
                { "Password", "Password:" },
                { "SrcUsername", "Src User:" },
                { "SrcPassword", "Src Pass:" },
                { "EcoMode", "🔋 Eco Mode" },
                { "Frequency", "Frequency:" },
                { "ActivityLog", "Activity Log:" },
                { "Browse", "Browse..." },
                { "BrowseFolder", "Add Folder..." },
                { "BrowseFile", "Add File..." },
                { "Start", "Start Plan" },
                { "Stop", "Stop" },
                { "File", "File" },
                { "Folder", "Folder" },
                { "10Min", "10 Minutes" },
                { "1Hour", "1 Hour" },
                { "4Hours", "4 Hours" },
                { "1Day", "1 Day" },
                { "Custom", "Custom: 2 Min" },
                { "ConfirmStop", "Are you sure you want to stop the backup plan?" },
                { "ConfirmTitle", "Confirm Stop" },
                { "InputError", "Please select source file and destination directory." },
                { "TrayTooltip", "Auto File Backup System" },
                { "TrayShow", "Show" },
                { "TrayExit", "Exit" },
                { "Incremental", "Incremental Backup" },
                { "AutoStart", "Run on Startup" },
                { "AppRunningInBackground", "Application is running in background." }
            };

            // Simplified Chinese
            _translations["zh-CN"] = new Dictionary<string, string> {
                { "Title", "自动文件备份系统" },
                { "Header", "文件备份配置" },
                { "SourcePath", "源路径:" },
                { "DestPath", "目标位置:" },
                { "Username", "用户名:" },
                { "Password", "密码:" },
                { "SrcUsername", "源用户:" },
                { "SrcPassword", "源密码:" },
                { "EcoMode", "🔋 节能模式" },
                { "Frequency", "频率:" },
                { "ActivityLog", "活动日志:" },
                { "Browse", "浏览..." },
                { "BrowseFolder", "添加文件夹..." },
                { "BrowseFile", "添加文件..." },
                { "Start", "开始计划" },
                { "Stop", "停止" },
                { "File", "文件" },
                { "Folder", "文件夹" },
                { "10Min", "10 分钟" },
                { "1Hour", "1 小时" },
                { "4Hours", "4 小时" },
                { "1Day", "1 天" },
                { "Custom", "自定义: 2分钟" },
                { "ConfirmStop", "您确定要停止备份计划吗？" },
                { "ConfirmTitle", "确认停止" },
                { "InputError", "请选择源文件和目标目录。" },
                { "TrayTooltip", "自动文件备份系统" },
                { "TrayShow", "显示" },
                { "TrayExit", "退出" },
                { "Incremental", "增量备份" },
                { "AutoStart", "开机自启" },
                { "AppRunningInBackground", "应用程序在后台运行。" }
            };

            // Vietnamese
            _translations["vi"] = new Dictionary<string, string> {
                { "Title", "Hệ thống sao lưu tự động" },
                { "Header", "Cấu hình sao lưu" },
                { "SourcePath", "Đường dẫn nguồn:" },
                { "DestPath", "Đích đến:" },
                { "Username", "Tên người dùng:" },
                { "Password", "Mật khẩu:" },
                { "SrcUsername", "Nguồn User:" },
                { "SrcPassword", "Nguồn Pass:" },
                { "EcoMode", "🔋 Tiết kiệm" },
                { "Frequency", "Tần suất:" },
                { "ActivityLog", "Nhật ký hoạt động:" },
                { "Browse", "Duyệt..." },
                { "Start", "Bắt đầu" },
                { "Stop", "Dừng" },
                { "File", "Tập tin" },
                { "Folder", "Thư mục" },
                { "10Min", "10 Phút" },
                { "1Hour", "1 Giờ" },
                { "4Hours", "4 Giờ" },
                { "1Day", "1 Ngày" },
                { "Custom", "Tùy chỉnh: 2 Phút" },
                { "ConfirmStop", "Bạn có chắc chắn muốn dừng kế hoạch sao lưu không?" },
                { "ConfirmTitle", "Xác nhận dừng" },
                { "InputError", "Vui lòng chọn nguồn và thư mục đích." },
                { "TrayTooltip", "Hệ thống sao lưu tự động" },
                { "TrayShow", "Hiện" },
                { "TrayExit", "Thoát" },
                { "Incremental", "Sao lưu gia tăng" },
                { "AutoStart", "Chạy khi khởi động" },
                { "AppRunningInBackground", "Ứng dụng đang chạy ngầm." }
            };

            // Thai
            _translations["th"] = new Dictionary<string, string> {
                { "Title", "ระบบสำรองข้อมูลอัตโนมัติ" },
                { "Header", "การกำหนดค่าการสำรองข้อมูล" },
                { "SourcePath", "เส้นทางต้นทาง:" },
                { "DestPath", "ปลายทาง:" },
                { "Username", "ชื่อผู้ใช้:" },
                { "Password", "รหัสผ่าน:" },
                { "Frequency", "ความถี่:" },
                { "ActivityLog", "บันทึกกิจกรรม:" },
                { "Browse", "เรียกดู..." },
                { "Start", "เริ่มแผน" },
                { "Stop", "หยุด" },
                { "File", "ไฟล์" },
                { "Folder", "โฟลเดอร์" },
                { "10Min", "10 นาที" },
                { "1Hour", "1 ชั่วโมง" },
                { "4Hours", "4 ชั่วโมง" },
                { "1Day", "1 วัน" },
                { "Custom", "กำหนดเอง: 2 นาที" },
                { "ConfirmStop", "คุณแน่ใจหรือไม่ว่าต้องการหยุดแผนการสำรองข้อมูล?" },
                { "ConfirmTitle", "ยืนยันการหยุด" },
                { "InputError", "โปรดเลือกไฟล์ต้นทางและไดเร็กทอรีปลายทาง" },
                { "TrayTooltip", "ระบบสำรองข้อมูลอัตโนมัติ" },
                { "TrayShow", "แสดง" },
                { "TrayExit", "ออก" },
                { "Incremental", "การสำรองข้อมูลส่วนเพิ่ม" },
                { "AutoStart", "รันเมื่อเริ่มต้น" },
                { "AppRunningInBackground", "แอปพลิเคชันกำลังทำงานในพื้นหลัง" }
            };

            // Hungarian
            _translations["hu"] = new Dictionary<string, string> {
                { "Title", "Automatikus Fájlmentő Rendszer" },
                { "Header", "Fájlmentés konfigurálása" },
                { "SourcePath", "Forrás elérési útja:" },
                { "DestPath", "Célállomás:" },
                { "Username", "Felhasználónév:" },
                { "Password", "Jelszó:" },
                { "Frequency", "Gyakoriság:" },
                { "ActivityLog", "Tevékenységnapló:" },
                { "Browse", "Tallózás..." },
                { "Start", "Terv indítása" },
                { "Stop", "Leállítás" },
                { "File", "Fájl" },
                { "Folder", "Mappa" },
                { "10Min", "10 perc" },
                { "1Hour", "1 óra" },
                { "4Hours", "4 óra" },
                { "1Day", "1 nap" },
                { "Custom", "Egyedi: 2 perc" },
                { "ConfirmStop", "Biztosan le akarja állítani a mentési tervet?" },
                { "ConfirmTitle", "Leállítás megerősítése" },
                { "InputError", "Kérjük, válassza ki a forrásfájlt és a célkönyvtárat." },
                { "TrayTooltip", "Automatikus Fájlmentő Rendszer" },
                { "TrayShow", "Megjelenítés" },
                { "TrayExit", "Kilépés" },
                { "Incremental", "Inkrementális mentés" },
                { "AutoStart", "Futtatás indításkor" },
                { "AppRunningInBackground", "Az alkalmazás a háttérben fut." }
            };

            // Spanish (MX)
            _translations["es-MX"] = new Dictionary<string, string> {
                { "Title", "Sistema de Respaldo Automático" },
                { "Header", "Configuración de Respaldo" },
                { "SourcePath", "Ruta de Origen:" },
                { "DestPath", "Destino:" },
                { "Username", "Usuario:" },
                { "Password", "Contraseña:" },
                { "Frequency", "Frecuencia:" },
                { "ActivityLog", "Registro de Actividad:" },
                { "Browse", "Examinar..." },
                { "Start", "Iniciar Plan" },
                { "Stop", "Detener" },
                { "File", "Archivo" },
                { "Folder", "Carpeta" },
                { "10Min", "10 Minutos" },
                { "1Hour", "1 Hora" },
                { "4Hours", "4 Horas" },
                { "1Day", "1 Día" },
                { "Custom", "Personalizado: 2 Min" },
                { "ConfirmStop", "¿Está seguro de que desea detener el plan de respaldo?" },
                { "ConfirmTitle", "Confirmar Detención" },
                { "InputError", "Por favor seleccione el archivo de origen y el directorio de destino." },
                { "TrayTooltip", "Sistema de Respaldo Automático" },
                { "TrayShow", "Mostrar" },
                { "TrayExit", "Salir" },
                { "Incremental", "Respaldo Incremental" },
                { "AutoStart", "Ejecutar al Inicio" },
                { "AppRunningInBackground", "La aplicación se está ejecutando en segundo plano." }
            };
        }

        private void CmbLang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbLang.SelectedItem is ComboBoxItem item && item.Tag is string langCode)
            {
                ApplyLanguage(langCode);
            }
        }

        private void ApplyLanguage(string langCode)
        {
            if (_translations.ContainsKey(langCode))
            {
                var dict = _translations[langCode];
                // Update UI elements by Key
                LblHeader.Text = GetString("Header", langCode);
                LblSource.Text = GetString("SourcePath", langCode);
                LblDest.Text = GetString("DestPath", langCode);
                LblUser.Text = GetString("Username", langCode);
                LblPass.Text = GetString("Password", langCode);
                LblSrcUser.Text = GetString("SrcUsername", langCode);
                LblSrcPass.Text = GetString("SrcPassword", langCode);
                LblFreq.Text = GetString("Frequency", langCode);
                LblLog.Text = GetString("ActivityLog", langCode);

                BtnBrowseSourceFolder.Content = GetString("BrowseFolder", langCode);
                BtnBrowseSourceFile.Content = GetString("BrowseFile", langCode);
                BtnBrowseDest.Content = GetString("Browse", langCode);
                BtnStart.Content = GetString("Start", langCode);
                BtnStop.Content = GetString("Stop", langCode);

                Cbi10Min.Content = GetString("10Min", langCode);
                Cbi1Hour.Content = GetString("1Hour", langCode);
                Cbi4Hours.Content = GetString("4Hours", langCode);
                Cbi1Day.Content = GetString("1Day", langCode);
                CbiCustom.Content = GetString("Custom", langCode);

                ChkIncremental.Content = GetString("Incremental", langCode);
                ChkAutoStart.Content = GetString("AutoStart", langCode);

                this.Title = $"{GetString("Title", langCode)} v{_clientVersion}";
                if (_notifyIcon != null) _notifyIcon.Text = GetString("TrayTooltip", langCode);
            }
        }

        private static string GetClientVersion()
        {
            var processPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(processPath))
            {
                var fileVersion = FileVersionInfo.GetVersionInfo(processPath).ProductVersion;
                if (!string.IsNullOrWhiteSpace(fileVersion))
                {
                    var normalized = fileVersion.Split('+')[0].Trim();
                    if (!string.IsNullOrWhiteSpace(normalized))
                    {
                        return normalized;
                    }
                }
            }

            return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
        }

        private string GetString(string key, string? langCode = null)
        {
            if (langCode == null)
            {
                if (CmbLang.SelectedItem is ComboBoxItem item && item.Tag is string code)
                    langCode = code;
                else
                    langCode = "en";
            }

            if (_translations.ContainsKey(langCode) && _translations[langCode].ContainsKey(key))
            {
                return _translations[langCode][key];
            }
            return key; // Fallback
        }

        private void SetupTrayIcon()

        {
            _notifyIcon = new NotifyIcon();

            // Try to load icon
            bool iconLoaded = false;
            try
            {
                // 1. Try to load from Embedded Resource (WPF) - "htkis-bksystem.png"
                try
                {
                    Uri uri = new Uri("pack://application:,,,/htkis-bksystem.png");
                    System.Windows.Resources.StreamResourceInfo info = System.Windows.Application.GetResourceStream(uri);
                    if (info != null)
                    {
                        using (var stream = info.Stream)
                        using (var bitmap = new System.Drawing.Bitmap(stream))
                        {
                            _notifyIcon.Icon = System.Drawing.Icon.FromHandle(bitmap.GetHicon());
                            iconLoaded = true;
                        }
                    }
                }
                catch { /* Resource not found or load failed, continue to next method */ }

                // 2. Try to load from file system if resource failed
                if (!iconLoaded)
                {
                    if (File.Exists("htkis-bksystem.ico"))
                    {
                        _notifyIcon.Icon = new System.Drawing.Icon("htkis-bksystem.ico");
                        iconLoaded = true;
                    }
                    else if (File.Exists("htkis-bksystem.png"))
                    {
                        using (var bitmap = new System.Drawing.Bitmap("htkis-bksystem.png"))
                        {
                            _notifyIcon.Icon = System.Drawing.Icon.FromHandle(bitmap.GetHicon());
                            iconLoaded = true;
                        }
                    }
                }

                // 3. Fallback: Extract from executable or default
                if (!iconLoaded)
                {
                    // Extract from executable
                    string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "";
                    if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                    {
                        _notifyIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                    }
                    else
                    {
                        _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                    }
                }
            }
            catch
            {
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
            }

            _notifyIcon.Visible = true;
            _notifyIcon.Text = GetString("TrayTooltip");
            _notifyIcon.DoubleClick += (s, e) => ShowWindow();

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add(GetString("TrayShow"), null, (s, e) => ShowWindow());
            contextMenu.Items.Add(GetString("TrayExit"), null, (s, e) =>
            {
                _isExplicitExit = true;
                this.Close();
            });
            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        private void ShowWindow()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Activate();
        }

        protected override void OnStateChanged(EventArgs e)
        {
            // Standard behavior: Minimize stays in Taskbar.
            // Only Close button hides to Tray (handled in OnClosing).
            base.OnStateChanged(e);
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_isExplicitExit)
            {
                e.Cancel = true;
                this.Hide();

                // Show Balloon Tip to inform user
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = true; // Ensure visible
                    _notifyIcon.ShowBalloonTip(3000, GetString("Title"), GetString("AppRunningInBackground"), ToolTipIcon.Info);
                }
            }
            else
            {
                foreach (var task in _tasks)
                {
                    task.Service.Stop();
                }
                _notifyIcon?.Dispose();
                base.OnClosing(e);
            }
        }

        private void BtnBrowseSourceFolder_Click(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string newPath = dlg.SelectedPath;
                    if (!string.IsNullOrWhiteSpace(TxtSource.Text))
                    {
                        // Check if already contains
                        if (!TxtSource.Text.Contains(newPath))
                            TxtSource.Text += ";" + newPath;
                    }
                    else
                    {
                        TxtSource.Text = newPath;
                    }
                }
            }
        }

        private void BtnBrowseSourceFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.Filter = "All Files (*.*)|*.*|Archives (*.zip;*.rar;*.7z)|*.zip;*.rar;*.7z";
            dlg.Multiselect = true; // Enable Multi-select

            if (dlg.ShowDialog() == true)
            {
                // Join multiple files with semicolon
                string paths = string.Join(";", dlg.FileNames);

                if (!string.IsNullOrWhiteSpace(TxtSource.Text))
                {
                    // Append
                    TxtSource.Text += ";" + paths;
                }
                else
                {
                    TxtSource.Text = paths;
                }
            }
        }

        private void BtnBrowseDest_Click(object sender, RoutedEventArgs e)
        {
            // Use WinForms FolderBrowserDialog
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    TxtDest.Text = dlg.SelectedPath;
                }
            }
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            if (_currentTask == null) return;
            SaveSettings(); // Save on Start

            string source = TxtSource.Text;
            string dest = TxtDest.Text;

            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(dest))
            {
                System.Windows.MessageBox.Show(GetString("InputError"));
                return;
            }

            int minutes = _currentTask.Config.FrequencyMinutes;
            bool incremental = ChkIncremental.IsChecked == true;

            _currentTask.Service.Start(_currentTask.Config.Id, _currentTask.Config.Name, source, dest, TxtUser.Text, TxtPass.Password, minutes, incremental, TxtSrcUser?.Text ?? "", TxtSrcPass?.Password ?? "", ChkEcoMode?.IsChecked == true);
            _currentTask.Config.IsRunning = true;
            UpdateUIState();
            UpdateReporterConfig();
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            if (System.Windows.MessageBox.Show(GetString("ConfirmStop"), GetString("ConfirmTitle"), MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                StopBackup();
            }
        }

        private void StopBackup()
        {
            if (_currentTask == null) return;
            _currentTask.Service.Stop();
            _currentTask.Config.IsRunning = false;
            UpdateUIState();
            UpdateReporterConfig();
        }

        private void HandleRemoteStop(AutoFileSystem.Shared.BackupJob job)
        {
            Log($"Received Stop command from Server for Job: {job.Name}");

            Dispatcher.Invoke(() =>
            {
                var task = _tasks.Find(t => t.Config.Id == job.Id);

                // Fallback by Name
                if (task == null) task = _tasks.Find(t => t.Config.Name == job.Name);

                // Legacy Fallback
                if (task == null && string.IsNullOrEmpty(job.Id)) task = _currentTask;

                if (task != null)
                {
                    if (task != _currentTask) SwitchTask(task);
                    StopBackup();
                }
                else
                {
                    Log($"Could not find task to stop: {job.Name} ({job.Id})");
                }
            });
        }

        private void HandleRemoteStart(AutoFileSystem.Shared.BackupJob job)
        {
            Log($"Received Start command from Server for Job: {job.Name}");

            Dispatcher.Invoke(() =>
            {
                var task = _tasks.Find(t => t.Config.Id == job.Id);

                // Fallback by Name
                if (task == null) task = _tasks.Find(t => t.Config.Name == job.Name);

                // Legacy Fallback
                if (task == null && string.IsNullOrEmpty(job.Id)) task = _currentTask;

                if (task != null)
                {
                    if (task != _currentTask) SwitchTask(task);

                    if (!task.Service.IsRunning)
                    {
                        BtnStart_Click(null, null);
                    }
                    else
                    {
                        Log($"Task '{task.Config.Name}' is already running.");
                    }
                }
                else
                {
                    Log($"Could not find task to start: {job.Name} ({job.Id})");
                }
            });
        }

        private void HandleDeleteTask(AutoFileSystem.Shared.BackupJob job)
        {
            Log($"Received DeleteTask command from Server for Job: {job.Name}");

            Dispatcher.Invoke(() =>
            {
                var task = _tasks.Find(t => t.Config.Id == job.Id);
                if (task == null) task = _tasks.Find(t => t.Config.Name == job.Name);
                if (task == null && string.IsNullOrEmpty(job.Id)) task = _currentTask;

                if (task == null)
                {
                    Log($"Could not find task to delete: {job.Name} ({job.Id})");
                    return;
                }

                if (task.Service.IsRunning)
                {
                    task.Service.Stop();
                    task.Config.IsRunning = false;
                }

                if (task.Button != null)
                {
                    PnlTaskButtons.Children.Remove(task.Button);
                }
                _tasks.Remove(task);

                if (_currentTask == task)
                {
                    _currentTask = null;
                    if (_tasks.Count > 0)
                    {
                        SwitchTask(_tasks[0]);
                    }
                    else
                    {
                        ClearTaskUI();
                    }
                }

                SaveSettings();
                UpdateUIState();
            });
        }

        private void Log(string msg)
        {
            // Write to file
            try
            {
                string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                Directory.CreateDirectory(logDir);
                string logFile = Path.Combine(logDir, $"Log_{DateTime.Now:yyyyMMdd}.txt");
                File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}{Environment.NewLine}");
            }
            catch { }

            Dispatcher.Invoke(() =>
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                TxtLog.AppendText($"[{timestamp}] {msg}{Environment.NewLine}");
                TxtLog.ScrollToEnd();
            });
        }

        private void Error(string msg)
        {
            // Write to file
            try
            {
                string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                Directory.CreateDirectory(logDir);
                string logFile = Path.Combine(logDir, $"Log_{DateTime.Now:yyyyMMdd}.txt");
                File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR: {msg}{Environment.NewLine}");
            }
            catch { }

            Dispatcher.Invoke(() =>
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                TxtLog.AppendText($"[{timestamp}] ERROR: {msg}{Environment.NewLine}");
                TxtLog.ScrollToEnd();
            });
        }

        // --- Remote Handlers ---

        private List<AutoFileSystem.Shared.RemoteDriveInfo> HandleGetDrives()
        {
            var list = new List<AutoFileSystem.Shared.RemoteDriveInfo>();
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (drive.IsReady)
                    {
                        list.Add(new AutoFileSystem.Shared.RemoteDriveInfo
                        {
                            Name = drive.Name,
                            VolumeLabel = drive.VolumeLabel,
                            DriveType = drive.DriveType.ToString(),
                            TotalSize = FormatSize(drive.TotalSize),
                            FreeSpace = FormatSize(drive.TotalFreeSpace),
                            TotalBytes = drive.TotalSize,
                            FreeBytes = drive.TotalFreeSpace
                        });
                    }
                }
            }
            catch (Exception ex) { Error($"GetDrives failed: {ex.Message}"); }
            return list;
        }

        private string FormatSize(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
            int counter = 0;
            decimal number = (decimal)bytes;
            while (Math.Round(number / 1024) >= 1)
            {
                number = number / 1024;
                counter++;
            }
            return string.Format("{0:n1}{1}", number, suffixes[counter]);
        }

        private List<AutoFileSystem.Shared.RemoteFileSystemEntry> HandleGetDirectory(string path)
        {
            var list = new List<AutoFileSystem.Shared.RemoteFileSystemEntry>();
            try
            {
                if (string.IsNullOrEmpty(path)) return list;

                var dirInfo = new DirectoryInfo(path);
                if (!dirInfo.Exists) return list;

                foreach (var d in dirInfo.GetDirectories())
                {
                    list.Add(new AutoFileSystem.Shared.RemoteFileSystemEntry
                    {
                        Name = d.Name,
                        FullPath = d.FullName,
                        IsDirectory = true,
                        LastModified = d.LastWriteTime
                    });
                }

                foreach (var f in dirInfo.GetFiles())
                {
                    list.Add(new AutoFileSystem.Shared.RemoteFileSystemEntry
                    {
                        Name = f.Name,
                        FullPath = f.FullName,
                        IsDirectory = false,
                        Size = f.Length,
                        LastModified = f.LastWriteTime
                    });
                }
            }
            catch (Exception ex) { Error($"GetDirectory failed: {ex.Message}"); }
            return list;
        }

        private async Task<string> HandleExecuteCommand(string cmd, string args)
        {
            try
            {
                // Delegate to shared service
                string commandLine = string.IsNullOrEmpty(args) ? cmd : $"{cmd} {args}";
                var result = await AutoFileSystem.Shared.TerminalService.ExecuteCommandAsync(commandLine);

                if (result.Success)
                {
                    if (result.Data != null)
                    {
                        return JsonSerializer.Serialize(result.Data, new JsonSerializerOptions { WriteIndented = true });
                    }
                    return result.Output;
                }
                else
                {
                    return $"Error: {result.Error}\n{result.Output}";
                }
            }
            catch (Exception ex)
            {
                return $"Execution failed: {ex.Message}";
            }
        }

        private bool HandleUpdateTask(AutoFileSystem.Shared.BackupJob job)
        {
            try
            {
                var task = _tasks.Find(t => t.Config.Id == job.Id);
                if (task == null && !string.IsNullOrWhiteSpace(job.Name))
                {
                    task = _tasks.Find(t => t.Config.Name == job.Name);
                }
                if (task == null) return false;
                if (string.IsNullOrWhiteSpace(task.Config.Id) && !string.IsNullOrWhiteSpace(job.Id))
                {
                    task.Config.Id = job.Id;
                }

                // Update Config
                task.Config.Name = job.Name;
                task.Config.SourcePath = job.SourcePath;
                task.Config.DestinationPath = job.DestinationPath;
                task.Config.Username = job.Username;
                task.Config.Password = job.Password;
                task.Config.FrequencyMinutes = job.FrequencyMinutes;
                task.Config.Incremental = job.Incremental;
                task.Config.SourceType = job.SourceType;
                ChkAutoStart.IsChecked = job.AutoStart;

                // Restart if running or needed
                if (task.Service.IsRunning)
                {
                    task.Service.Stop();
                    // Will restart when user clicks Start or we can auto-restart if job.IsRunning was true?
                    // Let's assume Update implies just config change. User must start again or we honor job.IsRunning.
                }

                // Refresh UI if it's current task
                if (_currentTask == task)
                {
                    LoadTaskToUI(task);
                }
                else
                {
                    task.Button.Content = task.Config.Name;
                }

                SaveSettings();
                return true;
            }
            catch (Exception ex)
            {
                Error($"UpdateTask failed: {ex.Message}");
                return false;
            }
        }

        private bool HandleCreateTask(AutoFileSystem.Shared.BackupJob job)
        {
            try
            {
                if (_tasks.Count >= 5) return false;
                var taskId = string.IsNullOrWhiteSpace(job.Id) ? Guid.NewGuid().ToString() : job.Id;
                if (_tasks.Any(t => t.Config.Id == taskId))
                {
                    taskId = Guid.NewGuid().ToString();
                }

                var newConfig = new BackupTaskConfig
                {
                    Id = taskId,
                    Name = job.Name,
                    SourcePath = job.SourcePath,
                    DestinationPath = job.DestinationPath,
                    Username = job.Username,
                    Password = job.Password,
                    FrequencyMinutes = job.FrequencyMinutes,
                    Incremental = job.Incremental,
                    SourceType = job.SourceType
                };

                var newTask = new BackupTask(newConfig);
                _tasks.Add(newTask);
                InitializeTask(newTask);

                ChkAutoStart.IsChecked = job.AutoStart;
                SaveSettings();
                return true;
            }
            catch (Exception ex)
            {
                Error($"CreateTask failed: {ex.Message}");
                return false;
            }
        }
    }
}
