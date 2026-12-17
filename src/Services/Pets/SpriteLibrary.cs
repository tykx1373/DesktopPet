using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed class SpriteLibrary
{
    private readonly CustomAssetService _customAssets;
    private readonly PackService _packService;
    private readonly BuiltInAssetService _builtIn;

    public List<PetDefinition> Pets { get; } = [];

    public SpriteLibrary(CustomAssetService customAssets, PackService packService, BuiltInAssetService builtIn)
    {
        _customAssets = customAssets;
        _packService = packService;
        _builtIn = builtIn;
    }

    public void Load(AppSettings settings)
    {
        Pets.Clear();
        var removed = new HashSet<string>(settings.RemovedReactionIds ?? []);
        var customReactions = LoadCustomReactions(removed);
        var seenPetIds = new HashSet<string>(StringComparer.Ordinal);

        // 内置形象优先，其次是素材包中的形象与动作
        var sources = new List<(PetPackManifest Manifest, string Dir, bool BuiltIn)>();
        var builtInDir = _builtIn.EnsureExtracted();
        var builtInManifest = PackService.TryLoadManifest(builtInDir);
        if (builtInManifest != null)
        {
            sources.Add((builtInManifest, builtInDir, true));
        }

        foreach (var (manifest, packDir) in _packService.LoadPacks())
        {
            sources.Add((manifest, packDir, false));
        }

        foreach (var (manifest, packDir, isBuiltIn) in sources)
        {
            foreach (var packPet in manifest.Pets)
            {
                var petId = string.IsNullOrWhiteSpace(packPet.Id) ? "pack-pet-" + Guid.NewGuid().ToString("N")[..8] : packPet.Id;
                var frames = LoadFramesFromPackDir(packDir, packPet.FramesDir);
                List<SpriteFrame>? lookFrames = LoadOptionalFrames(packDir, packPet.LookDir);
                var blinkLow = LoadOptionalFrames(packDir, packPet.BlinkLowDir);
                var blinkHigh = LoadOptionalFrames(packDir, packPet.BlinkHighDir);

                if (frames.Count == 0 && lookFrames is { Count: > 0 })
                {
                    frames = [lookFrames[0]];
                }

                var petResourceDir = string.IsNullOrWhiteSpace(packPet.FramesDir) ? packDir : ResolvePackPath(packDir, packPet.FramesDir);
                var reactions = new List<ReactionDefinition>();
                foreach (var packReaction in packPet.Reactions)
                {
                    if (string.IsNullOrWhiteSpace(packReaction.Id) || removed.Contains(packReaction.Id))
                    {
                        continue;
                    }

                    var effect = Enum.TryParse<ReactionEffect>(packReaction.Effect, true, out var parsedEffect)
                        ? parsedEffect
                        : ReactionEffect.Pop;

                    IReadOnlyList<SpriteFrame>? overrideFrames = null;
                    if (!string.IsNullOrWhiteSpace(packReaction.FramesDir))
                    {
                        var list = LoadFramesFromPackDir(packDir, packReaction.FramesDir);
                        if (list.Count > 0)
                        {
                            overrideFrames = list;
                        }
                    }

                    SpriteSequence? sequence = null;
                    if (!string.IsNullOrWhiteSpace(packReaction.SequenceDir))
                    {
                        var seqDir = ResolvePackPath(packDir, packReaction.SequenceDir);
                        var count = packReaction.SequenceFrames > 0
                            ? packReaction.SequenceFrames
                            : Directory.Exists(seqDir) ? Directory.GetFiles(seqDir, "*.png").Length : 0;
                        if (count > 0)
                        {
                            var fps = packReaction.SequenceFps > 0 ? packReaction.SequenceFps : 30;
                            var frameLoader = new SequenceFrameLoader(seqDir, count, LoadFrameFromFile);
                            sequence = new SpriteSequence
                            {
                                FrameCount = count,
                                Fps = fps,
                                LoadFrame = frameLoader.GetFrame,
                            };
                        }
                    }

                    string? soundPath = null;
                    if (!string.IsNullOrWhiteSpace(packReaction.Sound))
                    {
                        var candidate = ResolvePackPath(packDir, packReaction.Sound);
                        if (File.Exists(candidate))
                        {
                            soundPath = candidate;
                        }
                    }

                    var duration = packReaction.Duration > 0.05
                        ? packReaction.Duration
                        : sequence != null
                            ? sequence.Duration
                            : overrideFrames is { Count: > 1 }
                                ? overrideFrames.Count / 15.0
                                : 1.5;

                    string? reactionResourceDir = null;
                    if (!string.IsNullOrWhiteSpace(packReaction.FramesDir))
                    {
                        reactionResourceDir = ResolvePackPath(packDir, packReaction.FramesDir);
                    }
                    else if (!string.IsNullOrWhiteSpace(packReaction.SequenceDir))
                    {
                        reactionResourceDir = ResolvePackPath(packDir, packReaction.SequenceDir);
                    }

                    reactions.Add(new ReactionDefinition(
                        packReaction.Id,
                        string.IsNullOrWhiteSpace(packReaction.Name) ? "动作" : packReaction.Name,
                        effect,
                        duration,
                        overrideFrames,
                        sequence,
                        soundPath,
                        packReaction.HoldLastFrame,
                        reactionResourceDir));
                }

                foreach (var (reaction, targetPetId) in customReactions)
                {
                    if (targetPetId == petId && reactions.All(r => r.Id != reaction.Id))
                    {
                        reactions.Add(reaction);
                    }
                }

                var existing = Pets.FirstOrDefault(p => p.Id == petId);
                if (existing != null)
                {
                    // 同 ID 的补充素材包（如单独导出的动作包）：把新的点击动作合并到已有形象
                    foreach (var reaction in reactions)
                    {
                        if (!removed.Contains(reaction.Id) && existing.Reactions.All(r => r.Id != reaction.Id))
                        {
                            existing.Reactions.Add(reaction);
                        }
                    }

                    continue;
                }

                if (frames.Count == 0)
                {
                    continue;
                }

                if (!seenPetIds.Add(petId))
                {
                    continue;
                }

                var edgeReactionId = !string.IsNullOrWhiteSpace(packPet.EdgeReaction) &&
                                     reactions.Any(r => r.Id == packPet.EdgeReaction.Trim())
                    ? packPet.EdgeReaction.Trim()
                    : null;

                Pets.Add(new PetDefinition
                {
                    Id = petId,
                    Name = string.IsNullOrWhiteSpace(packPet.Name) ? petId : packPet.Name,
                    Group = string.IsNullOrWhiteSpace(packPet.Group) ? (isBuiltIn ? "内置" : "素材包") : packPet.Group,
                    Badge = string.IsNullOrWhiteSpace(packPet.Badge) ? null : packPet.Badge.Trim(),
                    IdleFrames = frames,
                    Reactions = reactions,
                    EdgeReactionId = edgeReactionId,
                    LookFrames = lookFrames,
                    BlinkFramesLow = blinkLow,
                    BlinkFramesHigh = blinkHigh,
                    BlinkFps = packPet.BlinkFps > 0 ? packPet.BlinkFps : 30,
                    ResourceDirectory = petResourceDir,
                });
            }
        }

        // 用户单独导入的自定义形象
        foreach (var (meta, dir) in _customAssets.LoadPetMetas())
        {
            if (!seenPetIds.Add(meta.Id))
            {
                continue;
            }

            var frames = LoadFramesFromDirectory(dir);
            if (frames.Count == 0)
            {
                continue;
            }

            var reactions = new List<ReactionDefinition>();
            AddReaction(reactions, removed, new ReactionDefinition($"{meta.Id}.hop", "蹦跳", ReactionEffect.HopBig, 1.2));
            AddReaction(reactions, removed, new ReactionDefinition($"{meta.Id}.wobble", "摇头晃脑", ReactionEffect.Wobble, 1.3));
            foreach (var (reaction, targetPetId) in customReactions)
            {
                if (targetPetId == meta.Id && reactions.All(r => r.Id != reaction.Id))
                {
                    reactions.Add(reaction);
                }
            }

            Pets.Add(new PetDefinition
            {
                Id = meta.Id,
                Name = string.IsNullOrWhiteSpace(meta.Name) ? "自定义形象" : meta.Name,
                Group = string.IsNullOrWhiteSpace(meta.Group) ? "自定义" : meta.Group,
                IdleFrames = frames,
                Reactions = reactions,
                ResourceDirectory = dir,
            });
        }
    }

    private List<(ReactionDefinition Reaction, string TargetPetId)> LoadCustomReactions(HashSet<string> removed)
    {
        var list = new List<(ReactionDefinition, string)>();
        foreach (var (meta, dir) in _customAssets.LoadReactionMetas())
        {
            if (removed.Contains(meta.Id))
            {
                continue;
            }

            var frames = LoadFramesFromDirectory(dir);
            if (frames.Count == 0)
            {
                continue;
            }

            var duration = meta.Duration > 0.3 ? meta.Duration : 1.5;
            var reaction = new ReactionDefinition(meta.Id, string.IsNullOrWhiteSpace(meta.Name) ? "自定义动作" : meta.Name, ReactionEffect.Pop, duration, frames, ResourceDirectory: dir);
            list.Add((reaction, meta.TargetPetId));
        }

        return list;
    }

    private static void AddReaction(List<ReactionDefinition> list, HashSet<string> removed, ReactionDefinition reaction)
    {
        if (!removed.Contains(reaction.Id))
        {
            list.Add(reaction);
        }
    }

    private static string ResolvePackPath(string packDir, string relativePath)
    {
        var normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(packDir, normalized));
    }

    private static List<SpriteFrame> LoadFramesFromPackDir(string packDir, string? relativeDir)
    {
        if (string.IsNullOrWhiteSpace(relativeDir))
        {
            return [];
        }

        var dir = ResolvePackPath(packDir, relativeDir);
        return Directory.Exists(dir) ? LoadFramesFromDirectory(dir) : [];
    }

    private static List<SpriteFrame>? LoadOptionalFrames(string packDir, string? relativeDir)
    {
        if (string.IsNullOrWhiteSpace(relativeDir))
        {
            return null;
        }

        var dir = ResolvePackPath(packDir, relativeDir);
        if (!Directory.Exists(dir))
        {
            return null;
        }

        var frames = LoadFramesFromDirectory(dir);
        return frames.Count > 0 ? frames : null;
    }

    private static List<SpriteFrame> LoadFramesFromDirectory(string dir)
    {
        var frames = new List<SpriteFrame>();
        for (var i = 0; i < 1000; i++)
        {
            var path = Path.Combine(dir, $"{i:D3}.png");
            if (!File.Exists(path))
            {
                break;
            }

            var frame = LoadFrameFromFile(path);
            if (frame == null)
            {
                break;
            }

            frames.Add(frame);
        }

        return frames;
    }

    private static SpriteFrame? LoadFrameFromFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bitmap.EndInit();
            bitmap.Freeze();
            return ConvertToFrame(bitmap);
        }
        catch
        {
            return null;
        }
    }

    private static SpriteFrame ConvertToFrame(BitmapSource source)
    {
        var bgra = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        var width = bgra.PixelWidth;
        var height = bgra.PixelHeight;
        var pixels = new byte[width * height * 4];
        bgra.CopyPixels(pixels, width * 4, 0);

        var alpha = new byte[width * height];
        for (var i = 0; i < alpha.Length; i++)
        {
            alpha[i] = pixels[i * 4 + 3];
        }

        return new SpriteFrame
        {
            Image = source,
            Width = width,
            Height = height,
            Alpha = alpha,
        };
    }
}
