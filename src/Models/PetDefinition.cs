using System.Windows.Media;

namespace DesktopPet.Models;

public sealed class PetDefinition
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Group { get; init; }

    /// <summary>可选的区分标签（如「含音效」）。</summary>
    public string? Badge { get; init; }

    public required IReadOnlyList<SpriteFrame> IdleFrames { get; init; }

    public List<ReactionDefinition> Reactions { get; init; } = [];

    /// <summary>贴边停留时播放的点击动作 ID（素材包可选提供）。</summary>
    public string? EdgeReactionId { get; init; }

    /// <summary>可选的注视/眼神过渡帧（由素材包提供，例如从侧目到注视的多帧过渡）。</summary>
    public IReadOnlyList<SpriteFrame>? LookFrames { get; init; }

    /// <summary>可选的眨眼帧（普通眼神）。</summary>
    public IReadOnlyList<SpriteFrame>? BlinkFramesLow { get; init; }

    /// <summary>可选的眨眼帧（注视眼神）。</summary>
    public IReadOnlyList<SpriteFrame>? BlinkFramesHigh { get; init; }

    public double BlinkFps { get; init; } = 30;

    /// <summary>该形象资源所在目录（素材包或自定义素材目录），便于定位与打开。</summary>
    public string? ResourceDirectory { get; init; }

    public ImageSource PreviewImage => IdleFrames[0].Image;
}
