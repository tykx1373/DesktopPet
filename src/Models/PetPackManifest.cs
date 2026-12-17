namespace DesktopPet.Models;

public sealed class PetPackManifest
{
    public int Format { get; set; } = 1;

    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Version { get; set; } = "1.0.0";

    public string Author { get; set; } = "";

    public string Description { get; set; } = "";

    public List<PackPet> Pets { get; set; } = [];
}

public sealed class PackPet
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Group { get; set; } = "素材包";

    /// <summary>可选标签（例如「含音效」），在形象卡片与菜单中显示以区分同角色形象。</summary>
    public string? Badge { get; set; }

    public string FramesDir { get; set; } = "";

    /// <summary>可选的贴边动作 ID（该形象贴近屏幕边缘停留时播放）。</summary>
    public string EdgeReaction { get; set; } = "";

    public string? LookDir { get; set; }

    public string? BlinkLowDir { get; set; }

    public string? BlinkHighDir { get; set; }

    public double BlinkFps { get; set; } = 30;

    public List<PackReaction> Reactions { get; set; } = [];
}

public sealed class PackReaction
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Effect { get; set; } = "Pop";

    public double Duration { get; set; } = 1.5;

    public string? FramesDir { get; set; }

    public string? SequenceDir { get; set; }

    public int SequenceFrames { get; set; }

    public double SequenceFps { get; set; } = 30;

    public string? Sound { get; set; }

    public bool HoldLastFrame { get; set; }
}
