using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>根据高级导入向导的选项，自动整理帧序列、眨眼帧、长序列动作与音效并生成素材包。</summary>
public sealed class AdvancedPackBuilder
{
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _packsDir;
    private readonly CustomAssetService _customAssets;

    public AdvancedPackBuilder(SettingsService settings, CustomAssetService customAssets)
    {
        _packsDir = settings.Paths.PacksDirectory;
        _customAssets = customAssets;
    }

    public AdvancedPackResult Build(AdvancedPackRequest request)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("请填写形象名称");
        }

        if (string.IsNullOrWhiteSpace(request.BaseSourcePath))
        {
            throw new InvalidOperationException("请选择待机 / 眼神帧素材");
        }

        var packId = "advanced-" + Guid.NewGuid().ToString("N")[..8];
        var petId = "pet-" + Guid.NewGuid().ToString("N")[..6];
        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetAdvanced_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var petRoot = Path.Combine(tempDir, "pets", petId);
            var baseDir = Path.Combine(petRoot, "frames");
            var baseCount = CopyOrConvert(request.BaseSourcePath, Directory.Exists(request.BaseSourcePath), baseDir, 1000, "待机 / 眼神帧");
            string? lookDir = request.BaseAsLook && baseCount >= 1 ? $"pets/{petId}/frames" : null;

            string? blinkLowDir = null;
            if (!string.IsNullOrWhiteSpace(request.BlinkLowSource))
            {
                CopyOrConvert(request.BlinkLowSource, Directory.Exists(request.BlinkLowSource), Path.Combine(petRoot, "blink-low"), 300, "普通眨眼帧");
                blinkLowDir = $"pets/{petId}/blink-low";
            }

            string? blinkHighDir = null;
            if (!string.IsNullOrWhiteSpace(request.BlinkHighSource))
            {
                CopyOrConvert(request.BlinkHighSource, Directory.Exists(request.BlinkHighSource), Path.Combine(petRoot, "blink-high"), 300, "注视眨眼帧");
                blinkHighDir = $"pets/{petId}/blink-high";
            }

            var reactions = new List<PackReaction>();
            string? edgeReactionId = null;
            var index = 0;
            foreach (var item in request.Reactions)
            {
                index++;
                if (string.IsNullOrWhiteSpace(item.SourcePath))
                {
                    throw new InvalidOperationException($"请为动作「{(string.IsNullOrWhiteSpace(item.Name) ? $"动作 {index}" : item.Name)}」选择帧素材");
                }

                var reactionName = string.IsNullOrWhiteSpace(item.Name) ? $"动作 {index}" : item.Name.Trim();
                var reactionKey = "r" + index;
                var reactionDir = Path.Combine(tempDir, "reactions", petId, reactionKey);
                var frameCount = CopyOrConvert(item.SourcePath, item.SourceIsFolder, reactionDir, 1500, $"动作「{reactionName}」");
                var fps = item.Fps > 0 ? Math.Clamp(item.Fps, 1, 60) : 30;
                var relativeDir = $"reactions/{petId}/{reactionKey}";
                var reaction = new PackReaction
                {
                    Id = $"{petId}.{reactionKey}",
                    Name = reactionName,
                };

                if (frameCount <= 1)
                {
                    reaction.Effect = "Pop";
                    reaction.Duration = 1.5;
                    reaction.FramesDir = relativeDir;
                }
                else
                {
                    reaction.Effect = "None";
                    reaction.Duration = frameCount / fps;
                    reaction.SequenceDir = relativeDir;
                    reaction.SequenceFrames = frameCount;
                    reaction.SequenceFps = fps;
                    reaction.HoldLastFrame = item.HoldLastFrame;
                }

                if (!string.IsNullOrWhiteSpace(item.SoundPath))
                {
                    if (!File.Exists(item.SoundPath))
                    {
                        throw new InvalidOperationException($"找不到动作「{reactionName}」的音效文件");
                    }

                    if (!string.Equals(Path.GetExtension(item.SoundPath), ".wav", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("音效仅支持 WAV 格式");
                    }

                    var audioDest = Path.Combine(tempDir, "audio", $"{petId}-{reactionKey}.wav");
                    Directory.CreateDirectory(Path.GetDirectoryName(audioDest)!);
                    File.Copy(item.SoundPath, audioDest, true);
                    reaction.Sound = $"audio/{petId}-{reactionKey}.wav";
                }

                if (item.IsEdgeAction && edgeReactionId == null)
                {
                    edgeReactionId = reaction.Id;
                }

                reactions.Add(reaction);
            }

            var manifest = new PetPackManifest
            {
                Format = 1,
                Id = packId,
                Name = name + " 素材包",
                Version = "1.0.0",
                Author = "",
                Description = "通过高级导入向导生成",
                Pets =
                [
                    new PackPet
                    {
                        Id = petId,
                        Name = name,
                        Group = "高级导入",
                        FramesDir = $"pets/{petId}/frames",
                        EdgeReaction = edgeReactionId ?? "",
                        LookDir = lookDir,
                        BlinkLowDir = blinkLowDir,
                        BlinkHighDir = blinkHighDir,
                        BlinkFps = request.BlinkFps > 0 ? Math.Clamp(request.BlinkFps, 1, 60) : 30,
                        Reactions = reactions,
                    },
                ],
            };

            var manifestPath = Path.Combine(tempDir, "manifest.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, ManifestJsonOptions), new UTF8Encoding(false));

            var totalEntries = Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories).Length;
            if (totalEntries > 4000)
            {
                throw new InvalidOperationException("素材文件数量过多（超过 4000 个），请减少帧数量");
            }

            string? zipPath = null;
            if (request.ExportZip && !string.IsNullOrWhiteSpace(request.ExportZipPath))
            {
                zipPath = request.ExportZipPath;
                var zipFolder = Path.GetDirectoryName(zipPath);
                if (!string.IsNullOrEmpty(zipFolder))
                {
                    Directory.CreateDirectory(zipFolder);
                }

                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                ZipFile.CreateFromDirectory(tempDir, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
            }

            Directory.CreateDirectory(_packsDir);
            var targetDir = Path.Combine(_packsDir, packId);
            Directory.Move(tempDir, targetDir);
            return new AdvancedPackResult(packId, name, baseCount, reactions.Count, zipPath);
        }
        catch
        {
            TryDeleteDirectory(tempDir);
            throw;
        }
    }

    private int CopyOrConvert(string sourcePath, bool isFolder, string targetDir, int maxFrames, string label)
    {
        try
        {
            return isFolder
                ? CopyFolderFrames(sourcePath, targetDir, maxFrames, label)
                : _customAssets.ExportFrames(sourcePath, targetDir, maxFrames);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"{label}读取失败：{ex.Message}", ex);
        }
    }

    private static int CopyFolderFrames(string sourceFolder, string targetDir, int maxFrames, string label)
    {
        if (!Directory.Exists(sourceFolder))
        {
            throw new InvalidOperationException($"找不到{label}文件夹");
        }

        var files = Directory.GetFiles(sourceFolder, "*.png")
            .OrderBy(f => NaturalSortKey(Path.GetFileName(f)), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (files.Count == 0)
        {
            throw new InvalidOperationException($"{label}文件夹中没有 PNG 帧文件");
        }

        if (files.Count > maxFrames)
        {
            throw new InvalidOperationException($"{label}帧数量过多（{files.Count} 张，最多 {maxFrames} 张）");
        }

        Directory.CreateDirectory(targetDir);
        for (var i = 0; i < files.Count; i++)
        {
            File.Copy(files[i], Path.Combine(targetDir, $"{i:D3}.png"), overwrite: true);
        }

        return files.Count;
    }

    public static string NaturalSortKey(string fileName)
    {
        return Regex.Replace(fileName, "\\d+", match => match.Value.Length >= 8 ? match.Value : match.Value.PadLeft(8, '0'));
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
