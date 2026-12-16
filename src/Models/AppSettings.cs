namespace DesktopPet.Models;

public sealed class AppSettings
{
    public bool WanderEnabled { get; set; } = true;

    public double WanderSpeed { get; set; } = 210;

    public double DisplayHeight { get; set; } = 200;

    public double Fps { get; set; } = 22;

    public string SelectedPetId { get; set; } = "";

    public List<string> RemovedReactionIds { get; set; } = [];

    public bool SoundEnabled { get; set; } = true;

    public bool AutoInteractEnabled { get; set; } = true;

    public bool AutoRotateEnabled { get; set; }
}
