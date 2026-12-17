using System.IO;
using System.Text.Json;
using DesktopPet.Core;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed record AssetIssue(string Location, string Message, string? DeletableDirectory);

public sealed class AssetCheckReport
{
    public List<AssetIssue> Issues { get; } = [];

    public long CacheBytes { get; set; }

    public int DeletableCount => Issues
        .Where(i => !string.IsNullOrEmpty(i.DeletableDirectory))
        .Select(i => i.DeletableDirectory!)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Count();

    public bool HasCleanable => DeletableCount > 0 || CacheBytes > 0;
}

/// <summary>检查素材包与自定义素材的完整性，并可清理损坏目录与缓存。</summary>
public sealed class AssetCheckService
{
    private static readonly JsonSerializerOptions MetaJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly AppPaths _paths;

    public AssetCheckService(SettingsService settings)
    {
        _paths = settings.Paths;
    }

    public AssetCheckReport Check()
    {
        var report = new AssetCheckReport();
        CheckPacks(report);
        CheckCustomPets(report);
        CheckCustomReactions(report);
        report.CacheBytes = GetDirectorySize(_paths.CacheDirectory);
        return report;
    }

    /// <summary>清理检查结果中标记为可删除的损坏/孤立目录，并清空缓存目录；返回删除的目录数。</summary>
    public int Clean(AssetCheckReport report)
    {
        var deleted = 0;
        var dirs = report.Issues
            .Where(i => !string.IsNullOrEmpty(i.DeletableDirectory))
            .Select(i => i.DeletableDirectory!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var dir in dirs)
        {
            if (!IsSafeDeletable(dir))
            {
                continue;
            }

            try
            {
                if (Directory.Exists(dir))
                {
                    var before = Directory.EnumerateFileSystemEntries(dir).Count();
                    if (before > 0)
                    {
                        Directory.Delete(dir, true);
                    }
                    else
                    {
                        Directory.Delete(dir);
                    }

                    deleted++;
                }
            }
            catch
            {
                // 忽略删除失败，保留给用户手动处理
            }
        }

        try
        {
            if (Directory.Exists(_paths.CacheDirectory))
            {
                foreach (var entry in Directory.GetFileSystemEntries(_paths.CacheDirectory))
                {
                    if (Directory.Exists(entry))
                    {
                        Directory.Delete(entry, true);
                    }
                    else
                    {
                        File.Delete(entry);
                    }
                }
            }
        }
        catch
        {
            // 忽略缓存清理失败
        }

        return deleted;
    }

    private void CheckPacks(AssetCheckReport report)
    {
        if (!Directory.Exists(_paths.PacksDirectory))
        {
            return;
        }

        foreach (var dir in Directory.GetDirectories(_paths.PacksDirectory))
        {
            var manifest = PackService.TryLoadManifest(dir);
            var name = Path.GetFileName(dir);
            if (manifest == null)
            {
                report.Issues.Add(new AssetIssue(name, "素材包缺少有效的 manifest.json", dir));
                continue;
            }

            foreach (var pet in manifest.Pets)
            {
                var petLabel = string.IsNullOrWhiteSpace(pet.Name) ? pet.Id : pet.Name;
                var reactionOnlyPack = string.IsNullOrWhiteSpace(pet.FramesDir) &&
                                       string.IsNullOrWhiteSpace(pet.LookDir) &&
                                       pet.Reactions.Count > 0;
                var framesOk = HasFrames(dir, pet.FramesDir) || HasFrames(dir, pet.LookDir);
                if (!reactionOnlyPack && !framesOk)
                {
                    report.Issues.Add(new AssetIssue($"{name} / {petLabel}", "缺少形象帧文件", null));
                }

                foreach (var reaction in pet.Reactions)
                {
                    var reactionLabel = string.IsNullOrWhiteSpace(reaction.Name) ? reaction.Id : reaction.Name;
                    var hasFrames = HasFrames(dir, reaction.FramesDir) || HasFrames(dir, reaction.SequenceDir);
                    if (!hasFrames)
                    {
                        report.Issues.Add(new AssetIssue($"{name} / {petLabel} / {reactionLabel}", "动作缺少帧文件", null));
                    }

                    if (!string.IsNullOrWhiteSpace(reaction.Sound) &&
                        ResolveUnder(dir, reaction.Sound) is { } soundPath &&
                        !File.Exists(soundPath))
                    {
                        report.Issues.Add(new AssetIssue($"{name} / {petLabel} / {reactionLabel}", $"音效文件缺失：{reaction.Sound}", null));
                    }
                }
            }
        }
    }

    private void CheckCustomPets(AssetCheckReport report)
    {
        if (!Directory.Exists(_paths.CustomPetsDirectory))
        {
            return;
        }

        foreach (var dir in Directory.GetDirectories(_paths.CustomPetsDirectory))
        {
            var name = Path.GetFileName(dir);
            var meta = ReadJson<CustomPetMeta>(Path.Combine(dir, "meta.json"));
            if (meta == null)
            {
                report.Issues.Add(new AssetIssue($"自定义形象 / {name}", "缺少有效的 meta.json", dir));
                continue;
            }

            if (!HasFrames(dir, ""))
            {
                report.Issues.Add(new AssetIssue($"自定义形象 / {name}", "缺少 000.png 帧文件", dir));
            }
        }
    }

    private void CheckCustomReactions(AssetCheckReport report)
    {
        if (!Directory.Exists(_paths.CustomReactionsDirectory))
        {
            return;
        }

        foreach (var dir in Directory.GetDirectories(_paths.CustomReactionsDirectory))
        {
            var name = Path.GetFileName(dir);
            var meta = ReadJson<CustomReactionMeta>(Path.Combine(dir, "meta.json"));
            if (meta == null)
            {
                report.Issues.Add(new AssetIssue($"自定义动作 / {name}", "缺少有效的 meta.json", dir));
                continue;
            }

            if (!HasFrames(dir, ""))
            {
                report.Issues.Add(new AssetIssue($"自定义动作 / {name}", "缺少 000.png 帧文件", dir));
            }
        }
    }

    private static bool HasFrames(string root, string? relativeDir)
    {
        if (relativeDir == null)
        {
            return false;
        }

        string? dir;
        if (string.IsNullOrWhiteSpace(relativeDir))
        {
            dir = root;
        }
        else
        {
            dir = ResolveUnder(root, relativeDir);
        }

        if (dir == null || !Directory.Exists(dir))
        {
            return false;
        }

        try
        {
            return Directory.EnumerateFiles(dir, "*.png").Any();
        }
        catch
        {
            return false;
        }
    }

    private static string? ResolveUnder(string root, string relativePath)
    {
        try
        {
            var rootFull = Path.GetFullPath(root);
            var combined = Path.GetFullPath(Path.Combine(rootFull, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!combined.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(combined, rootFull, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return combined;
        }
        catch
        {
            return null;
        }
    }

    private bool IsSafeDeletable(string dir)
    {
        try
        {
            var full = Path.GetFullPath(dir);
            foreach (var root in new[] { _paths.CustomPetsDirectory, _paths.CustomReactionsDirectory, _paths.PacksDirectory })
            {
                var rootFull = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
                if (full.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase) && Path.GetFileName(full).Length > 0)
                {
                    return true;
                }
            }
        }
        catch
        {
            // 忽略路径错误
        }

        return false;
    }

    private static long GetDirectorySize(string dir)
    {
        if (!Directory.Exists(dir))
        {
            return 0;
        }

        long total = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch
                {
                    // 忽略单个文件读取失败
                }
            }
        }
        catch
        {
            // 忽略目录统计失败
        }

        return total;
    }

    private static T? ReadJson<T>(string path) where T : class
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), MetaJsonOptions)
                : null;
        }
        catch
        {
            return null;
        }
    }
}
