namespace DesktopPet.Models;

public sealed class CustomPetMeta
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string Group { get; set; } = "自定义";
}

public sealed class CustomReactionMeta
{
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public string TargetPetId { get; set; } = "";

    public double Duration { get; set; } = 1.5;
}
