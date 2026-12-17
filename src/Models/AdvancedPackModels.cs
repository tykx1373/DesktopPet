namespace DesktopPet.Models;

public sealed class AdvancedPackRequest
{
    public string Name { get; set; } = "";

    public string BaseSourcePath { get; set; } = "";

    public bool BaseAsLook { get; set; }

    public string? BlinkLowSource { get; set; }

    public string? BlinkHighSource { get; set; }

    public double BlinkFps { get; set; } = 30;

    public List<AdvancedReactionRequest> Reactions { get; set; } = [];

    public bool ExportZip { get; set; }

    public string? ExportZipPath { get; set; }
}

public sealed class AdvancedReactionRequest
{
    public string Name { get; set; } = "";

    public string SourcePath { get; set; } = "";

    public bool SourceIsFolder { get; set; }

    public double Fps { get; set; } = 30;

    public string? SoundPath { get; set; }

    public bool HoldLastFrame { get; set; }

    /// <summary>是否把该动作设为贴边停留时播放的动作。</summary>
    public bool IsEdgeAction { get; set; }
}

public sealed record AdvancedPackResult(
    string PackId,
    string PackName,
    int FrameCount,
    int ReactionCount,
    string? ZipPath);
