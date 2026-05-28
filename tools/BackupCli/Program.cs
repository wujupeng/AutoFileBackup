using System.CommandLine;
using System.Text;
using AutoFileSystem.Shared.Backup;

// CLI option for source path
var sourceOption = new Option<string>("--sourcePath", "Source path to backup")
{
    IsRequired = true
};
sourceOption.AddAlias("-s");
sourceOption.AddAlias("--source");

// CLI option for target path
var targetOption = new Option<string>("--targetPath", "Target path for backup output")
{
    IsRequired = true
};
targetOption.AddAlias("-t");
targetOption.AddAlias("--target");

// CLI option for backup mode
var modeOption = new Option<string>("--mode", () => "incremental", "Backup mode: full | incremental");
// CLI option for compare strategy
var compareOption = new Option<string>("--compareStrategy", () => "time-size", "Compare strategy: time-size | hash");
compareOption.AddAlias("--compare");
// CLI option for log level
var logLevelOption = new Option<string>("--logLevel", () => "info", "Log level: trace | info | warn | error");
logLevelOption.AddAlias("--log-level");
// CLI option for optional log file
var logFileOption = new Option<string?>("--logFile", "Optional log file path");
logFileOption.AddAlias("--log-file");

var root = new RootCommand("BackupCli - Cross-platform backup tool");
root.AddOption(sourceOption);
root.AddOption(targetOption);
root.AddOption(modeOption);
root.AddOption(compareOption);
root.AddOption(logLevelOption);
root.AddOption(logFileOption);

// Main CLI handler
root.SetHandler(async (string sourcePath, string targetPath, string mode, string compareStrategy, string logLevel, string? logFile) =>
{
    var parsedMode = ParseBackupMode(mode);
    var parsedCompare = ParseCompareMode(compareStrategy);
    var parsedLogLevel = ParseLogLevel(logLevel);
    var logger = new CliBackupLogger(parsedLogLevel, logFile);
    var engine = new BackupEngine(logger);
    var options = new BackupEngineOptions
    {
        SourcePath = sourcePath,
        TargetPath = targetPath,
        Mode = parsedMode,
        CompareMode = parsedCompare
    };

    try
    {
        await engine.RunAsync(options);
        Environment.ExitCode = 0;
    }
    catch (Exception ex)
    {
        logger.Log(BackupLogLevel.Error, ex.Message);
        Environment.ExitCode = 2;
    }
}, sourceOption, targetOption, modeOption, compareOption, logLevelOption, logFileOption);

await root.InvokeAsync(args);

// Parse backup mode string into enum
static BackupMode ParseBackupMode(string value)
{
    if (string.Equals(value, "full", StringComparison.OrdinalIgnoreCase)) return BackupMode.Full;
    return BackupMode.Incremental;
}

// Parse compare strategy string into enum
static CompareMode ParseCompareMode(string value)
{
    if (string.Equals(value, "hash", StringComparison.OrdinalIgnoreCase)) return CompareMode.Hash;
    if (string.Equals(value, "time-size", StringComparison.OrdinalIgnoreCase)) return CompareMode.TimeSize;
    return CompareMode.TimeSize;
}

// Parse log level string into enum
static BackupLogLevel ParseLogLevel(string value)
{
    if (string.Equals(value, "trace", StringComparison.OrdinalIgnoreCase)) return BackupLogLevel.Trace;
    if (string.Equals(value, "warn", StringComparison.OrdinalIgnoreCase)) return BackupLogLevel.Warn;
    if (string.Equals(value, "error", StringComparison.OrdinalIgnoreCase)) return BackupLogLevel.Error;
    return BackupLogLevel.Info;
}

// Basic CLI logger to console and optional file
sealed class CliBackupLogger : IBackupLogger
{
    private readonly BackupLogLevel _level;
    private readonly string? _logFile;
    private readonly object _lock = new();

    public CliBackupLogger(BackupLogLevel level, string? logFile)
    {
        _level = level;
        _logFile = string.IsNullOrWhiteSpace(logFile) ? null : logFile;
    }

    public void Log(BackupLogLevel level, string message)
    {
        if (level < _level) return;
        var line = $"{DateTime.UtcNow:O} [{level}] {message}";
        lock (_lock)
        {
            Console.WriteLine(line);
            if (!string.IsNullOrWhiteSpace(_logFile))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_logFile))!);
                File.AppendAllText(_logFile, line + Environment.NewLine, Encoding.UTF8);
            }
        }
    }
}
