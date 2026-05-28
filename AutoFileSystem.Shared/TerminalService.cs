using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;

namespace AutoFileSystem.Shared
{
    public class TerminalResult
    {
        public bool Success { get; set; }
        public string Output { get; set; } = string.Empty;
        public string Error { get; set; } = string.Empty;
        public object? Data { get; set; }
        public Dictionary<string, string> MetaData { get; set; } = new Dictionary<string, string>();
    }

    public static class TerminalService
    {
        private static string _currentDirectory = AppDomain.CurrentDomain.BaseDirectory;

        private static readonly HashSet<string> AllowedCommands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Common
            "hostname", "whoami", "echo",
            // Windows
            "dir", "cd", "where", "ver", "ipconfig", "set", "type",
            // Linux/Mac
            "ls", "pwd", "find", "uname", "ifconfig", "ip", "env", "cat", "grep"
        };
        private static readonly bool AllowAllCommands = true;

        public static async Task<TerminalResult> ExecuteCommandAsync(string commandLine)
        {
            var result = new TerminalResult();

            if (string.IsNullOrWhiteSpace(commandLine))
            {
                result.Success = false;
                result.Error = "Empty command.";
                return result;
            }

            // Internal Commands
            if (commandLine.Trim().StartsWith("list ", StringComparison.OrdinalIgnoreCase) || commandLine.Trim() == "list")
            {
                return HandleListCommand(commandLine);
            }
            if (commandLine.Trim().StartsWith("search ", StringComparison.OrdinalIgnoreCase))
            {
                return HandleSearchCommand(commandLine);
            }
            if (commandLine.Trim().StartsWith("get ", StringComparison.OrdinalIgnoreCase))
            {
                return await HandleGetCommand(commandLine);
            }

            // Custom Internal Commands
            if (commandLine.Trim().ToLower() == "get-locations")
            {
                return GetSystemLocations();
            }

            // Handle CD command (Stateful)
            if (commandLine.Trim().StartsWith("cd ", StringComparison.OrdinalIgnoreCase))
            {
                string newPath = commandLine.Trim().Substring(3).Trim();
                // Handle quotes
                newPath = newPath.Trim('"');

                try
                {
                    // Resolve relative paths
                    string combined = Path.IsPathRooted(newPath) ? newPath : Path.Combine(_currentDirectory, newPath);
                    string resolved = Path.GetFullPath(combined);

                    if (Directory.Exists(resolved))
                    {
                        _currentDirectory = resolved;
                        return new TerminalResult
                        {
                            Success = true,
                            Output = _currentDirectory,
                            MetaData = new Dictionary<string, string> { { "CWD", _currentDirectory } }
                        };
                    }
                    else
                    {
                        return new TerminalResult { Success = false, Error = "Directory not found." };
                    }
                }
                catch (Exception ex)
                {
                    return new TerminalResult { Success = false, Error = ex.Message };
                }
            }

            // Basic Whitelist Check (Simple tokenization)
            var parts = commandLine.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string cmd = parts[0];

            // Allow "cmd /c" or "/bin/bash -c" wrappers if inner command is safe? 
            // For simplicity, we assume the Agent passes the raw user intent.
            // But usually the Agent invokes shell. Here we validate the *intent*.

            if (!AllowAllCommands && !AllowedCommands.Contains(cmd))
            {
                result.Success = false;
                result.Error = $"Command '{cmd}' is not in the allowlist. Access Denied.";
                return result;
            }

            try
            {
                var processStartInfo = new ProcessStartInfo();
                processStartInfo.RedirectStandardOutput = true;
                processStartInfo.RedirectStandardError = true;
                processStartInfo.UseShellExecute = false;
                processStartInfo.CreateNoWindow = true;
                processStartInfo.WorkingDirectory = _currentDirectory;

                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    processStartInfo.FileName = "cmd.exe";
                    processStartInfo.Arguments = $"/c {commandLine}";
                }
                else
                {
                    processStartInfo.FileName = "/bin/bash";
                    processStartInfo.Arguments = $"-c \"{commandLine.Replace("\"", "\\\"")}\"";
                }

                using (var process = new Process { StartInfo = processStartInfo })
                {
                    process.Start();

                    string output = await process.StandardOutput.ReadToEndAsync();
                    string error = await process.StandardError.ReadToEndAsync();
                    var exited = await Task.Run(() => process.WaitForExit(15000)); // 15s timeout
                    if (!exited)
                    {
                        try { process.Kill(); } catch { }
                        error = string.IsNullOrWhiteSpace(error) ? "Timeout waiting for process to exit." : error;
                    }

                    output = output.Replace("\t", "    ");
                    error = error.Replace("\t", "    ");
                    result.Output = output;
                    result.Error = error;
                    result.Success = exited ? process.ExitCode == 0 : false;

                    // Basic Metadata
                    result.MetaData["Timestamp"] = DateTime.Now.ToString("O");
                    result.MetaData["ExitCode"] = exited ? process.ExitCode.ToString() : "Timeout";
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = $"Execution Error: {ex.Message}";
            }

            return result;
        }

        private static TerminalResult GetSystemLocations()
        {
            var paths = new Dictionary<string, object>();

            try
            {
                paths["BaseDirectory"] = AppDomain.CurrentDomain.BaseDirectory;
                paths["OS"] = RuntimeInformation.OSDescription;

                // Config
                string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
                paths["ConfigPath"] = File.Exists(configPath) ? configPath : "Not Found";

                // Logs
                string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                paths["LogDirectory"] = Directory.Exists(logDir) ? logDir : "Not Found";

                // User Data
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    paths["AppData"] = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    paths["LocalAppData"] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                }
                else
                {
                    paths["Home"] = Environment.GetEnvironmentVariable("HOME") ?? "/";
                    paths["ConfigDir"] = Path.Combine(paths["Home"].ToString(), ".config");
                }

                return new TerminalResult
                {
                    Success = true,
                    Data = paths,
                    Output = JsonSerializer.Serialize(paths, new JsonSerializerOptions { WriteIndented = true }),
                    MetaData = new Dictionary<string, string> { { "Type", "SystemLocations" } }
                };
            }
            catch (Exception ex)
            {
                return new TerminalResult { Success = false, Error = ex.Message };
            }
        }
        private static TerminalResult HandleListCommand(string commandLine)
        {
            try
            {
                string path = _currentDirectory;
                string[] parts = commandLine.Split(new[] { ' ' }, 2);
                if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
                {
                    string p = parts[1].Trim('"');
                    path = Path.IsPathRooted(p) ? p : Path.Combine(_currentDirectory, p);
                }

                if (!Directory.Exists(path))
                {
                    return new TerminalResult { Success = false, Error = "Directory not found." };
                }

                var entries = new List<Dictionary<string, object>>();
                var dirInfo = new DirectoryInfo(path);

                foreach (var d in dirInfo.GetDirectories())
                {
                    entries.Add(new Dictionary<string, object>
                    {
                        { "Name", d.Name },
                        { "Type", "Directory" },
                        { "LastModified", d.LastWriteTime },
                        { "FullName", d.FullName }
                    });
                }

                foreach (var f in dirInfo.GetFiles())
                {
                    entries.Add(new Dictionary<string, object>
                    {
                        { "Name", f.Name },
                        { "Type", "File" },
                        { "Size", f.Length },
                        { "LastModified", f.LastWriteTime },
                        { "FullName", f.FullName }
                    });
                }

                return new TerminalResult
                {
                    Success = true,
                    Data = entries,
                    Output = JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true })
                };
            }
            catch (Exception ex)
            {
                return new TerminalResult { Success = false, Error = ex.Message };
            }
        }

        private static TerminalResult HandleSearchCommand(string commandLine)
        {
            try
            {
                string[] parts = commandLine.Split(new[] { ' ' }, 2);
                if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
                {
                    return new TerminalResult { Success = false, Error = "Usage: search <pattern>" };
                }

                string pattern = parts[1].Trim('"');
                var results = new List<string>();

                // Recursive search in current directory
                var dirInfo = new DirectoryInfo(_currentDirectory);
                foreach (var file in dirInfo.EnumerateFiles(pattern, SearchOption.AllDirectories))
                {
                    results.Add(file.FullName);
                    if (results.Count >= 100) break; // Limit results
                }

                return new TerminalResult
                {
                    Success = true,
                    Data = results,
                    Output = string.Join(Environment.NewLine, results)
                };
            }
            catch (Exception ex)
            {
                return new TerminalResult { Success = false, Error = ex.Message };
            }
        }

        private static async Task<TerminalResult> HandleGetCommand(string commandLine)
        {
            try
            {
                string[] parts = commandLine.Split(new[] { ' ' }, 2);
                if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[1]))
                {
                    return new TerminalResult { Success = false, Error = "Usage: get <file_path>" };
                }

                string p = parts[1].Trim('"');
                string path = Path.IsPathRooted(p) ? p : Path.Combine(_currentDirectory, p);

                if (!File.Exists(path))
                {
                    return new TerminalResult { Success = false, Error = "File not found." };
                }

                // Limit file size to 10MB for safety
                var info = new FileInfo(path);
                if (info.Length > 10 * 1024 * 1024)
                {
                    return new TerminalResult { Success = false, Error = "File too large (>10MB)." };
                }

                byte[] bytes;
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true))
                {
                    bytes = new byte[info.Length];
                    await fs.ReadAsync(bytes, 0, (int)info.Length);
                }
                string base64 = Convert.ToBase64String(bytes);

                return new TerminalResult
                {
                    Success = true,
                    Data = new { FileName = info.Name, Size = info.Length, ContentBase64 = base64 },
                    Output = $"File: {info.Name}, Size: {info.Length} bytes. (Content in Data field)"
                };
            }
            catch (Exception ex)
            {
                return new TerminalResult { Success = false, Error = ex.Message };
            }
        }
    }
}
