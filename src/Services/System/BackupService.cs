using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using DesktopPet.Core;

namespace DesktopPet.Services;

public sealed record BackupRestoreResult(bool HasSettings, int PackFiles, int CustomFiles);

/// <summary>导出 / 恢复用户配置、素材包与自定义素材，便于备份和换机迁移。</summary>
public sealed class BackupService
{
    private const int MaxEntries = 12000;
    private const long MaxTotalBytes = 1024L * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly AppPaths _paths;

    public AppPaths Paths => _paths;

    public BackupService(SettingsService settings)
    {
        _paths = settings.Paths;
    }

    /// <summary>完整备份：设置、统计、素材包、自定义素材（含粒子图片与提示音）。</summary>
    public void Export(string zipPath)
    {
        WriteArchive(zipPath, includeAssets: true, kind: "full");
    }

    /// <summary>轻量备份：只包含设置与统计（json），适合自动备份与快速迁移。</summary>
    public void ExportSettingsOnly(string zipPath)
    {
        WriteArchive(zipPath, includeAssets: false, kind: "settings");
    }

    private void WriteArchive(string zipPath, bool includeAssets, string kind)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetBackup_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        try
        {
            if (File.Exists(_paths.SettingsFile))
            {
                File.Copy(_paths.SettingsFile, Path.Combine(tempDir, "settings.json"), overwrite: true);
            }

            if (File.Exists(_paths.StatsFile))
            {
                File.Copy(_paths.StatsFile, Path.Combine(tempDir, "stats.json"), overwrite: true);
            }

            if (includeAssets && Directory.Exists(_paths.PacksDirectory))
            {
                CopyDirectory(_paths.PacksDirectory, Path.Combine(tempDir, "packs"));
            }

            if (includeAssets && Directory.Exists(_paths.CustomDirectory))
            {
                CopyDirectory(_paths.CustomDirectory, Path.Combine(tempDir, "custom"));
            }

            var info = new
            {
                kind,
                createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                appVersion = typeof(BackupService).Assembly.GetName().Version?.ToString(3) ?? "unknown",
            };
            File.WriteAllText(Path.Combine(tempDir, "backup.json"), JsonSerializer.Serialize(info, JsonOptions), new UTF8Encoding(false));

            var folder = Path.GetDirectoryName(zipPath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    public BackupRestoreResult Restore(string zipPath)
    {
        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("找不到备份文件", zipPath);
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetRestore_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tempDir);
        try
        {
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                if (archive.Entries.Count > MaxEntries)
                {
                    throw new InvalidOperationException("备份文件条目过多");
                }

                long total = 0;
                foreach (var entry in archive.Entries)
                {
                    total += entry.Length;
                }

                if (total > MaxTotalBytes)
                {
                    throw new InvalidOperationException("备份文件过大（超过 1 GB）");
                }

                var root = Path.GetFullPath(tempDir) + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    var normalized = entry.FullName.Replace('\\', '/');
                    if (string.IsNullOrEmpty(normalized) || normalized.EndsWith("/"))
                    {
                        continue;
                    }

                    var dest = Path.GetFullPath(Path.Combine(tempDir, normalized.Replace('/', Path.DirectorySeparatorChar)));
                    if (!dest.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("备份文件包含非法路径");
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    using var source = entry.Open();
                    using var target = File.Create(dest);
                    source.CopyTo(target);
                }
            }

            var hasSettings = File.Exists(Path.Combine(tempDir, "settings.json"));
            var hasStats = File.Exists(Path.Combine(tempDir, "stats.json"));
            var packsDir = Path.Combine(tempDir, "packs");
            var customDir = Path.Combine(tempDir, "custom");
            if (!hasSettings && !hasStats && !Directory.Exists(packsDir) && !Directory.Exists(customDir))
            {
                throw new InvalidOperationException("不是有效的桌面宠物备份文件");
            }

            var packFiles = 0;
            var customFiles = 0;
            if (hasSettings || hasStats)
            {
                Directory.CreateDirectory(_paths.DataDirectory);
            }

            if (hasSettings)
            {
                File.Copy(Path.Combine(tempDir, "settings.json"), _paths.SettingsFile, overwrite: true);
            }

            if (hasStats)
            {
                File.Copy(Path.Combine(tempDir, "stats.json"), _paths.StatsFile, overwrite: true);
            }

            if (Directory.Exists(packsDir))
            {
                packFiles = CopyDirectory(packsDir, _paths.PacksDirectory);
            }

            if (Directory.Exists(customDir))
            {
                customFiles = CopyDirectory(customDir, _paths.CustomDirectory);
            }

            return new BackupRestoreResult(hasSettings, packFiles, customFiles);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    private static int CopyDirectory(string sourceDir, string targetDir)
    {
        var count = 0;
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(sourceDir, file);
            var dest = Path.Combine(targetDir, relative);
            var folder = Path.GetDirectoryName(dest);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.Copy(file, dest, overwrite: true);
            count++;
        }

        return count;
    }

    private static void TryDeleteDirectory(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
        catch
        {
            // 忽略清理失败
        }
    }
}
