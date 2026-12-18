using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>导出诊断包：最近日志、脱敏后的设置摘要、统计摘要与版本 / 系统 / 渲染信息，便于反馈问题时排查。</summary>
public sealed class DiagnosticService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly SettingsService _settings;
    private readonly StatsService _stats;

    public DiagnosticService(SettingsService settings, StatsService stats)
    {
        _settings = settings;
        _stats = stats;
    }

    public string Export(string zipFilePath)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetDiag_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        try
        {
            var current = _settings.Current;
            var version = typeof(DiagnosticService).Assembly.GetName().Version?.ToString(3) ?? "unknown";

            // 脱敏：去掉窗口 / 停靠区坐标
            var sanitized = BuildSanitizedSettings(current);

            var statsSummary = new
            {
                enabled = current.StatsEnabled,
                today = new
                {
                    focusRounds = _stats.TodayFocusRounds,
                    focusMinutes = _stats.TodayFocusMinutes,
                    reminders = new
                    {
                        water = _stats.TodayReminderCount(ReminderCategory.Water),
                        sit = _stats.TodayReminderCount(ReminderCategory.Sit),
                        eye = _stats.TodayReminderCount(ReminderCategory.Eye),
                        stretch = _stats.TodayReminderCount(ReminderCategory.Stretch),
                    },
                },
                last7Days = Totals(7),
                last30Days = Totals(30),
            };

            var info = new
            {
                appVersion = version,
                generatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                os = Environment.OSVersion.ToString(),
                runtime = Environment.Version.ToString(),
                renderTier = System.Windows.Media.RenderCapability.Tier >> 16,
                gpuAcceleration = current.GpuAccelerationEnabled,
                theme = current.Theme.ToString(),
                accentColor = current.AccentColor,
                schemaVersion = current.SchemaVersion,
                reminderCount = current.Reminders.Count,
                currentPetId = current.SelectedPetId,
                stats = statsSummary,
                backups = Directory.Exists(_settings.Paths.BackupsDirectory)
                    ? Directory.GetFiles(_settings.Paths.BackupsDirectory, "auto-*.zip").Length
                    : 0,
            };

            File.WriteAllText(Path.Combine(tempDir, "diagnostic.json"), JsonSerializer.Serialize(info, JsonOptions), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(tempDir, "settings.sanitized.json"), JsonSerializer.Serialize(sanitized, JsonOptions), new UTF8Encoding(false));

            if (File.Exists(_settings.Paths.StatsFile))
            {
                File.Copy(_settings.Paths.StatsFile, Path.Combine(tempDir, "stats.json"), overwrite: true);
            }

            // 最近 3 个日志文件
            var logDir = LogService.LogDirectory;
            if (!string.IsNullOrEmpty(logDir) && Directory.Exists(logDir))
            {
                var logs = Directory.GetFiles(logDir, "app-*.log")
                    .Select(f => new FileInfo(f))
                    .OrderByDescending(f => f.LastWriteTime)
                    .Take(3)
                    .ToList();
                if (logs.Count > 0)
                {
                    var destLogs = Path.Combine(tempDir, "logs");
                    Directory.CreateDirectory(destLogs);
                    foreach (var log in logs)
                    {
                        try
                        {
                            File.Copy(log.FullName, Path.Combine(destLogs, log.Name), overwrite: true);
                        }
                        catch
                        {
                            // 忽略被占用的日志文件
                        }
                    }
                }
            }

            var folder = Path.GetDirectoryName(zipFilePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            if (File.Exists(zipFilePath))
            {
                File.Delete(zipFilePath);
            }

            ZipFile.CreateFromDirectory(tempDir, zipFilePath, CompressionLevel.Optimal, includeBaseDirectory: false);
            LogService.Info($"已导出诊断包：{zipFilePath}");
            return zipFilePath;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
            catch
            {
                // 忽略清理失败
            }
        }
    }

    private object Totals(int days)
    {
        var focus = _stats.GetFocusTotals(days);
        var reminders = _stats.GetReminderTotals(days);
        return new
        {
            focusRounds = focus.Rounds,
            focusMinutes = focus.Minutes,
            reminders = new
            {
                water = reminders.GetValueOrDefault(ReminderCategory.Water),
                sit = reminders.GetValueOrDefault(ReminderCategory.Sit),
                eye = reminders.GetValueOrDefault(ReminderCategory.Eye),
                stretch = reminders.GetValueOrDefault(ReminderCategory.Stretch),
                other = reminders.GetValueOrDefault(ReminderCategory.General),
            },
        };
    }

    private static JsonNode? BuildSanitizedSettings(AppSettings current)
    {
        var node = JsonSerializer.SerializeToNode(current, JsonOptions);
        if (node is JsonObject obj)
        {
            obj.Remove("WindowLeft");
            obj.Remove("WindowTop");
            obj.Remove("DockAreaX");
            obj.Remove("DockAreaY");
        }

        return node;
    }
}
