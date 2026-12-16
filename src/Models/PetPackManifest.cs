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

    public string FramesDir { get; set; } = "";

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
