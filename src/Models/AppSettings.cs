namespace DesktopPet.Models;

public sealed class AppSettings
{
    /// <summary>配置结构版本：0/1 为旧结构，2 起内置健康提醒默认开启。</summary>
    public int SchemaVersion { get; set; }

    public bool WanderEnabled { get; set; } = true;

    public double WanderSpeed { get; set; } = 210;

    public double DisplayHeight { get; set; } = 200;

    public double Fps { get; set; } = 22;

    public string SelectedPetId { get; set; } = "";

    public List<string> RemovedReactionIds { get; set; } = [];

    public bool SoundEnabled { get; set; } = true;

    public bool ParticlesEnabled { get; set; } = true;

    public double ParticleAmount { get; set; } = 1.0;

    public bool ParticleHeartEnabled { get; set; } = true;

    public bool ParticleSparkleEnabled { get; set; } = true;

    public bool ParticleDropletEnabled { get; set; } = true;

    public bool ParticleNoteEnabled { get; set; } = true;

    public bool AutoInteractEnabled { get; set; } = true;

    public bool AutoRotateEnabled { get; set; }

    public double AutoRotateSeconds { get; set; } = 20;

    public bool AutoDockEnabled { get; set; } = true;

    public bool HideOnFullscreenEnabled { get; set; } = true;

    public double AutoDockDelaySeconds { get; set; } = 10;

    public bool BubbleEnabled { get; set; } = true;

    public double BubbleChance { get; set; } = 35;

    public double BubbleSeconds { get; set; } = 2.6;

    public bool ImportSuccessBubbleEnabled { get; set; } = true;

    public string ImportSuccessText { get; set; } = "导入成功！";

    public List<string> BubbleLines { get; set; } =
    [
        "你好呀～",
        "戳我干嘛",
        "今天也要加油！",
        "该休息一下啦",
        "嘿嘿",
        "摸摸头",
    ];

    public List<ReminderDefinition> Reminders { get; set; } = ReminderDefinition.CreateDefaults();

    public PomodoroSettings Pomodoro { get; set; } = new();
}
