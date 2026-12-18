using System.Text.Json.Serialization;

namespace DesktopPet.Models;

public enum ReactionEffect
{
    None,
    Pop,
    Hop,
    HopBig,
    Wobble,
    Squash,
    Stretch,
    Jiggle,
}

/// <summary>点击动作在随机池中的出现权重：较少 / 普通 / 常驻。</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReactionWeight
{
    Low,
    Normal,
    High,
}

public sealed record ReactionDefinition(
    string Id,
    string Name,
    ReactionEffect Effect,
    double Duration,
    IReadOnlyList<SpriteFrame>? OverrideFrames = null,
    SpriteSequence? OverrideSequence = null,
    string? SoundUri = null,
    bool HoldLastFrame = false,
    string? ResourceDirectory = null);

public sealed class SpriteSequence
{
    public required int FrameCount { get; init; }

    public required double Fps { get; init; }

    public required Func<int, SpriteFrame?> LoadFrame { get; init; }

    public double Duration => FrameCount / Fps;
}
