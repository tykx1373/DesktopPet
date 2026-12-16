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

    public bool AutoDockEnabled { get; set; } = true;

    public bool HideOnFullscreenEnabled { get; set; } = true;

    public double AutoDockDelaySeconds { get; set; } = 10;

    public bool BubbleEnabled { get; set; } = true;

    public List<string> BubbleLines { get; set; } =
    [
        "你好呀～",
        "戳我干嘛",
        "今天也要加油！",
        "该休息一下啦",
        "嘿嘿",
        "摸摸头",
    ];

    public bool WaterReminderEnabled { get; set; }

    public double WaterIntervalMinutes { get; set; } = 45;

    public bool SitReminderEnabled { get; set; }

    public double SitIntervalMinutes { get; set; } = 60;
}
