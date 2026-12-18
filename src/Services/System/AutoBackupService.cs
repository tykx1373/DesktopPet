using System.Globalization;
using System.IO;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed record AutoBackupInfo(string Path, DateTime CreatedAt, long SizeBytes)
{
    public string DisplayName => System.IO.Path.GetFileName(Path);

    public string TimeText => CreatedAt.ToString("yyyy-MM-dd HH:mm");

    public string SizeText => SizeBytes < 1024
        ? $"{SizeBytes} B"
        : SizeBytes < 1024 * 1024
            ? $"{SizeBytes / 1024.0:F1} KB"
            : $"{SizeBytes / (1024.0 * 1024.0):F1} MB";
}

/// <summary>每日自动备份设置与统计（不打包素材）：每天一份，覆盖当天，超过保留份数时删除最旧的。</summary>
public sealed class AutoBackupService
{
    private readonly SettingsService _settings;
    private readonly BackupService _backup;

    public AutoBackupService(SettingsService settings, BackupService backup)
    {
        _settings = settings;
        _backup = backup;
    }

    public string BackupDirectory => _settings.Paths.BackupsDirectory;

    public string TodayPath => Path.Combine(BackupDirectory, $"auto-{DateTime.Now:yyyyMMdd}.zip");

    public IReadOnlyList<AutoBackupInfo> List()
    {
        var list = new List<AutoBackupInfo>();
        if (!Directory.Exists(BackupDirectory))
        {
            return list;
        }

        try
        {
            foreach (var file in Directory.GetFiles(BackupDirectory, "auto-*.zip"))
            {
                try
                {
                    var info = new FileInfo(file);
                    list.Add(new AutoBackupInfo(file, info.LastWriteTime, info.Length));
                }
                catch
                {
                    // 忽略单个文件读取失败
                }
            }
        }
        catch
        {
            // 忽略目录读取失败
        }

        return list.OrderByDescending(x => x.CreatedAt).ToList();
    }

    public AutoBackupInfo? Latest => List().FirstOrDefault();

    /// <summary>当天还没有自动备份时创建一份；返回是否新创建。</summary>
    public bool EnsureToday()
    {
        if (!_settings.Current.AutoBackupEnabled)
        {
            return false;
        }

        if (File.Exists(TodayPath))
        {
            Prune();
            return false;
        }

        Create();
        return true;
    }

    /// <summary>立即创建（或更新）当天的自动备份并裁剪旧份。</summary>
    public string Create()
    {
        Directory.CreateDirectory(BackupDirectory);
        _backup.ExportSettingsOnly(TodayPath);
        Prune();
        LogService.Info($"自动备份完成：{Path.GetFileName(TodayPath)}，保留 {List().Count} 份");
        return TodayPath;
    }

    public int Prune()
    {
        var keep = Math.Clamp(_settings.Current.AutoBackupKeepCount <= 0 ? 5 : _settings.Current.AutoBackupKeepCount, 1, 20);
        var removed = 0;
        foreach (var item in List().Skip(keep))
        {
            try
            {
                File.Delete(item.Path);
                removed++;
            }
            catch
            {
                // 忽略删除失败
            }
        }

        return removed;
    }
}

/// <summary>自动备份展示用文本。</summary>
public static class AutoBackupFormatter
{
    public static string Summary(IReadOnlyList<AutoBackupInfo> backups)
    {
        if (backups.Count == 0)
        {
            return "暂无自动备份（每天首次运行与退出时各保存一次，只包含设置与统计，不含素材）";
        }

        var total = backups.Sum(b => b.SizeBytes);
        var latest = backups[0];
        return string.Create(
            CultureInfo.InvariantCulture,
            $"最近自动备份：{latest.TimeText}（{latest.SizeText}）· 共 {backups.Count} 份 · 占用 {FormatSize(total)}");
    }

    public static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        return bytes < 1024 * 1024
            ? string.Create(CultureInfo.InvariantCulture, $"{bytes / 1024.0:F1} KB")
            : string.Create(CultureInfo.InvariantCulture, $"{bytes / (1024.0 * 1024.0):F1} MB");
    }
}
