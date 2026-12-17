using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using DesktopPet.Core;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed record AssetExportResult(string Name, int ReactionCount, string ZipPath);

/// <summary>把自定义形象 / 点击动作导出为标准素材包（.zip），可再次导入或分享。</summary>
public sealed class AssetExportService
{
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions MetaJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly AppPaths _paths;

    public AssetExportService(SettingsService settings)
    {
        _paths = settings.Paths;
    }

    public AssetExportResult ExportCustomPet(string petId, string zipPath)
    {
        var petDir = SafeChild(_paths.CustomPetsDirectory, petId);
        if (petDir == null || !Directory.Exists(petDir))
        {
            throw new InvalidOperationException("找不到该自定义形象");
        }

        var meta = ReadJson<CustomPetMeta>(Path.Combine(petDir, "meta.json"))
            ?? throw new InvalidOperationException("自定义形象缺少 meta.json");
        var name = string.IsNullOrWhiteSpace(meta.Name) ? "自定义形象" : meta.Name;
        var tempDir = CreateTempDir();
        try
        {
            var exportPetId = "export-pet-" + Guid.NewGuid().ToString("N")[..8];
            var framesRel = $"pets/{exportPetId}/frames";
            var framesDir = Path.Combine(tempDir, framesRel);
            var frameCount = CopyPngFrames(petDir, framesDir);
            if (frameCount == 0)
            {
                throw new InvalidOperationException("该形象缺少可导出的 PNG 帧");
            }

            var reactions = new List<PackReaction>();
            var index = 0;
            foreach (var reactionDir in Directory.GetDirectories(_paths.CustomReactionsDirectory))
            {
                var reactionMeta = ReadJson<CustomReactionMeta>(Path.Combine(reactionDir, "meta.json"));
                if (reactionMeta == null || reactionMeta.TargetPetId != petId)
                {
                    continue;
                }

                index++;
                var reactionKey = "r" + index;
                var reactionRel = $"reactions/{exportPetId}/{reactionKey}";
                var copied = CopyPngFrames(reactionDir, Path.Combine(tempDir, reactionRel));
                if (copied == 0)
                {
                    continue;
                }

                reactions.Add(new PackReaction
                {
                    Id = $"export.{exportPetId}.r{index}",
                    Name = string.IsNullOrWhiteSpace(reactionMeta.Name) ? $"动作 {index}" : reactionMeta.Name,
                    Effect = "Pop",
                    Duration = reactionMeta.Duration > 0.3 ? Math.Clamp(reactionMeta.Duration, 0.3, 10.0) : 1.5,
                    FramesDir = reactionRel,
                });
            }

            var manifest = new PetPackManifest
            {
                Format = 1,
                Id = "export-" + Guid.NewGuid().ToString("N")[..8],
                Name = name + "（导出）",
                Version = "1.0.0",
                Author = "DesktopPet 导出",
                Description = "由自定义形象导出",
                Pets =
                [
                    new PackPet
                    {
                        Id = exportPetId,
                        Name = name,
                        Group = "素材包",
                        FramesDir = framesRel,
                        Reactions = reactions,
                    },
                ],
            };

            WriteManifestAndZip(tempDir, manifest, zipPath);
            return new AssetExportResult(name, reactions.Count, zipPath);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    public AssetExportResult ExportCustomReaction(string reactionId, string zipPath)
    {
        var reactionDir = SafeChild(_paths.CustomReactionsDirectory, reactionId);
        if (reactionDir == null || !Directory.Exists(reactionDir))
        {
            throw new InvalidOperationException("找不到该自定义动作");
        }

        var meta = ReadJson<CustomReactionMeta>(Path.Combine(reactionDir, "meta.json"))
            ?? throw new InvalidOperationException("自定义动作缺少 meta.json");
        if (string.IsNullOrWhiteSpace(meta.TargetPetId))
        {
            throw new InvalidOperationException("自定义动作缺少目标形象 ID");
        }

        var reactionName = string.IsNullOrWhiteSpace(meta.Name) ? "自定义动作" : meta.Name;
        var tempDir = CreateTempDir();
        try
        {
            var packId = "export-" + Guid.NewGuid().ToString("N")[..8];
            var petId = meta.TargetPetId;
            var targetCustomDir = SafeChild(_paths.CustomPetsDirectory, meta.TargetPetId);
            var targetMeta = targetCustomDir != null
                ? ReadJson<CustomPetMeta>(Path.Combine(targetCustomDir, "meta.json"))
                : null;

            string? framesRel = null;
            string petName;
            if (targetCustomDir != null && Directory.Exists(targetCustomDir) && targetMeta != null)
            {
                // 目标本身是自定义形象：连同基础帧一起导出，导入后成为完整的新形象
                petId = "export-pet-" + Guid.NewGuid().ToString("N")[..8];
                framesRel = $"pets/{petId}/frames";
                if (CopyPngFrames(targetCustomDir, Path.Combine(tempDir, framesRel)) == 0)
                {
                    throw new InvalidOperationException("目标自定义形象缺少可导出的 PNG 帧");
                }

                petName = string.IsNullOrWhiteSpace(targetMeta.Name) ? meta.TargetPetId : targetMeta.Name;
            }
            else
            {
                // 目标为内置或素材包形象：只导出动作，导入时合并到同 ID 形象
                petName = meta.TargetPetId;
            }

            var reactionRel = $"reactions/{petId}/r1";
            if (CopyPngFrames(reactionDir, Path.Combine(tempDir, reactionRel)) == 0)
            {
                throw new InvalidOperationException("该动作缺少可导出的 PNG 帧");
            }

            var manifest = new PetPackManifest
            {
                Format = 1,
                Id = packId,
                Name = reactionName + "（动作导出）",
                Version = "1.0.0",
                Author = "DesktopPet 导出",
                Description = "由自定义动作导出",
                Pets =
                [
                    new PackPet
                    {
                        Id = petId,
                        Name = petName,
                        Group = "素材包",
                        FramesDir = framesRel ?? "",
                        Reactions =
                        [
                            new PackReaction
                            {
                                Id = $"export.{packId}.r1",
                                Name = reactionName,
                                Effect = "Pop",
                                Duration = meta.Duration > 0.3 ? Math.Clamp(meta.Duration, 0.3, 10.0) : 1.5,
                                FramesDir = reactionRel,
                            },
                        ],
                    },
                ],
            };

            WriteManifestAndZip(tempDir, manifest, zipPath);
            return new AssetExportResult(reactionName, 1, zipPath);
        }
        finally
        {
            TryDeleteDirectory(tempDir);
        }
    }

    private static void WriteManifestAndZip(string tempDir, PetPackManifest manifest, string zipPath)
    {
        var manifestPath = Path.Combine(tempDir, "manifest.json");
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, ManifestJsonOptions), new UTF8Encoding(false));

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

    private static int CopyPngFrames(string sourceDir, string targetDir)
    {
        var files = Directory.GetFiles(sourceDir, "*.png")
            .Where(f => !Path.GetFileName(f).Equals("preview.png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => NaturalSortKey(Path.GetFileName(f)), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (files.Count == 0)
        {
            return 0;
        }

        Directory.CreateDirectory(targetDir);
        for (var i = 0; i < files.Count; i++)
        {
            File.Copy(files[i], Path.Combine(targetDir, $"{i:D3}.png"), overwrite: true);
        }

        return files.Count;
    }

    private static string NaturalSortKey(string fileName)
    {
        return Regex.Replace(fileName, "\\d+", m => m.Value.Length >= 8 ? m.Value : m.Value.PadLeft(8, '0'));
    }

    private static string? SafeChild(string root, string id)
    {
        if (string.IsNullOrWhiteSpace(id) || Path.GetFileName(id) != id)
        {
            return null;
        }

        return Path.Combine(root, id);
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

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "DesktopPetExport_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(dir);
        return dir;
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
            // 忽略临时目录清理失败
        }
    }
}
