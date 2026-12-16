using System.Diagnostics;
using System.IO;
using System.Text;
using DesktopPet.Core;

namespace DesktopPet.Services;

/// <summary>轻量本地日志：按天写入、按大小滚动、保留近期日志，便于反馈 Bug 时附带。</summary>
public static class LogService
{
    private const long MaxFileBytes = 2 * 1024 * 1024;
    private const int RetainDays = 14;
    private static readonly object Sync = new();
    private static string? _logDirectory;
    private static string? _logFile;
    private static string? _userName;

    public static string? LogDirectory => _logDirectory;

    public static string? CurrentLogFile => _logFile;

    public static void Initialize(AppPaths paths)
    {
        try
        {
            lock (Sync)
            {
                _logDirectory = Path.Combine(paths.DataDirectory, "logs");
                Directory.CreateDirectory(_logDirectory);
                _userName = Environment.UserName;
                _logFile = Path.Combine(_logDirectory, $"app-{DateTime.Now:yyyyMMdd}.log");
                CleanupOldLogs();
            }

            var version = typeof(LogService).Assembly.GetName().Version?.ToString(3) ?? "unknown";
            Info($"应用启动：版本={version}，系统={Environment.OSVersion}，64位={Environment.Is64BitOperatingSystem}，运行时={Environment.Version}，数据目录={paths.DataDirectory}");
        }
        catch
        {
            // 日志初始化失败不影响主程序
        }
    }

    public static void Info(string message)
    {
        Write("INFO", message, null);
    }

    public static void Warn(string message, Exception? exception = null)
    {
        Write("WARN", message, exception);
    }

    public static void Error(string message, Exception? exception = null)
    {
        Write("ERROR", message, exception);
    }

    private static void Write(string level, string message, Exception? exception)
    {
        try
        {
            var line = new StringBuilder();
            line.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
            line.Append(" [").Append(level.PadRight(5)).Append("] ");
            line.Append(Sanitize(message));
            if (exception != null)
            {
                line.AppendLine();
                foreach (var row in exception.ToString().Split('\n'))
                {
                    line.Append("    ").AppendLine(Sanitize(row.TrimEnd('\r')));
                }
            }

            var text = line.ToString();
            Debug.WriteLine(text);
            lock (Sync)
            {
                if (string.IsNullOrEmpty(_logDirectory) || string.IsNullOrEmpty(_logFile))
                {
                    return;
                }

                Directory.CreateDirectory(_logDirectory);
                RotateIfNeeded();
                File.AppendAllText(_logFile, text + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // 写日志失败不影响主程序
        }
    }

    private static void RotateIfNeeded()
    {
        try
        {
            if (_logFile == null || !File.Exists(_logFile))
            {
                return;
            }

            var info = new FileInfo(_logFile);
            if (info.Length < MaxFileBytes)
            {
                return;
            }

            var dir = info.DirectoryName;
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }

            var rotated = Path.Combine(dir, $"app-{DateTime.Now:yyyyMMdd-HHmmssfff}.log");
            File.Move(_logFile, rotated);
        }
        catch
        {
            // 滚动失败时继续写当前文件
        }
    }

    private static void CleanupOldLogs()
    {
        try
        {
            if (string.IsNullOrEmpty(_logDirectory) || !Directory.Exists(_logDirectory))
            {
                return;
            }

            var cutoff = DateTime.Now.AddDays(-RetainDays);
            foreach (var file in Directory.GetFiles(_logDirectory, "app-*.log"))
            {
                try
                {
                    if (File.GetLastWriteTime(file) < cutoff)
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // 忽略单个文件删除失败
                }
            }
        }
        catch
        {
            // 清理失败不影响程序
        }
    }

    private static string Sanitize(string text)
    {
        if (!string.IsNullOrEmpty(_userName) && _userName.Length > 1)
        {
            return text.Replace(_userName, "%USER%", StringComparison.OrdinalIgnoreCase);
        }

        return text;
    }
}
