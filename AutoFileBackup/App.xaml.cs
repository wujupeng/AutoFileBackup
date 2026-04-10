using System.Configuration;
using System.Data;
using System.Windows;
using System.Threading;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace AutoFileBackup;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    private static Mutex? _mutex = null;
    private static EventWaitHandle? _eventWaitHandle = null;
    private const string AppName = "AutoFileBackup_SingleInstance_Mutex";
    private const string EventName = "AutoFileBackup_Show_Event";

    protected override void OnStartup(StartupEventArgs e)
    {
        if (!PrepareRuntime(e.Args))
        {
            Shutdown();
            return;
        }

        bool createdNew;
        _mutex = new Mutex(true, AppName, out createdNew);

        if (!createdNew)
        {
            // App is already running!
            // Signal the other instance to show itself
            try
            {
                using (var eventHandle = EventWaitHandle.OpenExisting(EventName))
                {
                    eventHandle.Set();
                }
            }
            catch
            {
                // Ignore if event doesn't exist for some reason
            }

            // Exit this new instance
            Shutdown();
            return;
        }

        // We are the first instance
        // Create the event handle for others to signal us
        _eventWaitHandle = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);

        // Start a thread to wait for signals
        Thread thread = new Thread(() =>
        {
            while (true)
            {
                _eventWaitHandle.WaitOne();
                Dispatcher.Invoke(() =>
                {
                    if (MainWindow != null)
                    {
                        MainWindow.Show();
                        MainWindow.WindowState = WindowState.Normal;
                        MainWindow.Activate();

                        // Bring to front brute force if needed
                        MainWindow.Topmost = true;
                        MainWindow.Topmost = false;
                        MainWindow.Focus();
                    }
                });
            }
        });
        thread.IsBackground = true;
        thread.Start();

        base.OnStartup(e);
    }

    private bool PrepareRuntime(string[] args)
    {
        if (TryLaunchPreferredArchitecture(args))
        {
            return false;
        }

        if (!EnsureWindowsPatch())
        {
            return false;
        }

        return true;
    }

    private bool TryLaunchPreferredArchitecture(string[] args)
    {
        if (!Environment.Is64BitOperatingSystem || Environment.Is64BitProcess)
        {
            return false;
        }

        var currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe))
        {
            return false;
        }

        var currentDir = Path.GetDirectoryName(currentExe);
        if (string.IsNullOrWhiteSpace(currentDir))
        {
            return false;
        }

        var dirInfo = new DirectoryInfo(currentDir);
        if (!dirInfo.Name.Equals("x86", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var binDir = dirInfo.Parent;
        if (binDir == null || !binDir.Name.Equals("bin", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var x64Exe = Path.Combine(binDir.FullName, "x64", "AutoFileBackup.exe");
        if (!File.Exists(x64Exe))
        {
            return false;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = x64Exe,
            WorkingDirectory = Path.GetDirectoryName(x64Exe) ?? binDir.FullName,
            UseShellExecute = true,
            Arguments = BuildArguments(args)
        };
        Process.Start(startInfo);
        return true;
    }

    private static string BuildArguments(string[] args)
    {
        if (args == null || args.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(" ", args.Select(EscapeArgument));
    }

    private static string EscapeArgument(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        if (!value.Any(ch => char.IsWhiteSpace(ch) || ch == '"'))
        {
            return value;
        }

        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    private bool EnsureWindowsPatch()
    {
        if (!IsWindows7())
        {
            return true;
        }

        if (HasAnyRequiredKb())
        {
            return true;
        }

        var patchFiles = GetOfflinePatchPaths();
        if (patchFiles.Count == 0)
        {
            System.Windows.MessageBox.Show("系统缺少关键补丁(KB2533623/KB3063858)，且未找到离线安装包，请先手动安装后再启动客户端。", "环境不满足", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        var install = System.Windows.MessageBox.Show("检测到系统缺少关键补丁，是否立即自动安装？安装后需要重启系统。", "环境检测", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (install != MessageBoxResult.Yes)
        {
            return false;
        }

        try
        {
            var installed = false;
            var lastExitCode = -1;
            foreach (var patchFile in patchFiles)
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "wusa.exe",
                    Arguments = $"\"{patchFile}\" /quiet /norestart",
                    UseShellExecute = true,
                    Verb = "runas"
                };
                using var proc = Process.Start(startInfo);
                proc?.WaitForExit();
                lastExitCode = proc?.ExitCode ?? -1;
                if (lastExitCode == 0 || lastExitCode == 3010 || lastExitCode == 2359302)
                {
                    installed = true;
                    break;
                }
            }

            if (installed || HasAnyRequiredKb())
            {
                System.Windows.MessageBox.Show("系统补丁安装完成，请重启电脑后再启动客户端。", "安装完成", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }

            System.Windows.MessageBox.Show($"补丁安装失败，错误码: {lastExitCode}。请在 Redist 目录中优先安装与系统位数一致的 KB2533623，再安装 KB3063858。", "安装失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"补丁安装失败: {ex.Message}", "安装失败", MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private static bool IsWindows7()
    {
        var version = Environment.OSVersion.Version;
        return version.Major == 6 && version.Minor == 1;
    }

    private static readonly string[] RequiredKbs = ["KB2533623", "KB3063858", "KB4457144"];

    private static bool HasAnyRequiredKb()
    {
        if (HasModernDllLoadingApi())
        {
            return true;
        }
        return RequiredKbs.Any(HasKb);
    }

    private static bool HasModernDllLoadingApi()
    {
        try
        {
            var module = GetModuleHandle("kernel32.dll");
            if (module == IntPtr.Zero)
            {
                return false;
            }
            return GetProcAddress(module, "SetDefaultDllDirectories") != IntPtr.Zero
                && GetProcAddress(module, "AddDllDirectory") != IntPtr.Zero;
        }
        catch
        {
            return false;
        }
    }

    private static bool HasKb(string kb)
    {
        return QueryKb(kb, RegistryView.Registry64) || QueryKb(kb, RegistryView.Registry32);
    }

    private static bool QueryKb(string kb, RegistryView view)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var key = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages");
            if (key == null)
            {
                return false;
            }

            foreach (var name in key.GetSubKeyNames())
            {
                if (name.IndexOf(kb, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
        }
        catch
        {
        }

        return false;
    }

    private static List<string> GetOfflinePatchPaths()
    {
        var candidates = new List<string>();
        var baseDir = AppContext.BaseDirectory;
        var current = new DirectoryInfo(baseDir);

        for (var i = 0; i < 4 && current != null; i++)
        {
            candidates.Add(Path.Combine(current.FullName, "Redist"));
            current = current.Parent;
        }

        var arch = Environment.Is64BitOperatingSystem ? "x64" : "x86";
        var preferred = new[]
        {
            $"Windows6.1-KB2533623-{arch}.msu",
            $"Windows6.1-KB3063858-{arch}.msu"
        };
        var result = new List<string>();

        foreach (var dir in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var fileName in preferred)
            {
                var file = Path.Combine(dir, fileName);
                if (File.Exists(file))
                {
                    var info = new FileInfo(file);
                    if (info.Length > 1024 * 1024)
                    {
                        result.Add(file);
                    }
                }
            }

            if (!Directory.Exists(dir))
            {
                continue;
            }

            foreach (var kb in new[] { "KB2533623", "KB3063858" })
            {
                var pattern = $"*{kb}*{arch}*.msu";
                foreach (var file in Directory.GetFiles(dir, pattern, SearchOption.TopDirectoryOnly))
                {
                    var info = new FileInfo(file);
                    if (info.Length > 1024 * 1024)
                    {
                        result.Add(file);
                    }
                }
            }
        }

        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = false)]
    private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);
}

