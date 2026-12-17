namespace DesktopPet.Models;

public sealed class AppSettings
{
    /// <summary>配置结构版本：0/1 为旧结构，2 起内置健康提醒默认开启，3 起新增统计、音效、快捷键、位置记忆与停靠区等设置。</summary>
    public int SchemaVersion { get; set; }

    public bool WanderEnabled { get; set; } = true;

    public double WanderSpeed { get; set; } = 210;

    public double DisplayHeight { get; set; } = 200;

    /// <summary>待机 / 移动逐帧动画的播放速率（帧/秒，8–30），不是界面渲染刷新率。</summary>
    public double Fps { get; set; } = 22;

    /// <summary>界面动画 / 窗口切换允许使用 GPU 硬件加速；关闭时强制 WPF 软件渲染。</summary>
    public bool GpuAccelerationEnabled { get; set; } = true;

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

    /// <summary>自动归位方式：Edge 贴边 / Custom 回自选停靠区（二选一）。</summary>
    public DockMode DockMode { get; set; } = DockMode.Edge;

    /// <summary>自选停靠区中心（桌宠中心点，虚拟屏幕 DIP 坐标）。</summary>
    public double? DockAreaX { get; set; }

    public double? DockAreaY { get; set; }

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

    public bool RememberPosition { get; set; } = true;

    public double? WindowLeft { get; set; }

    public double? WindowTop { get; set; }

    public bool LookFollowEnabled { get; set; } = true;

    public bool EdgeActionEnabled { get; set; } = true;

    public bool StatsEnabled { get; set; } = true;

    public bool RemindersMuted { get; set; }

    /// <summary>桌宠被手动隐藏时，提醒 / 番茄钟完成改用托盘气泡通知（全屏自动隐藏期间始终静默）。</summary>
    public bool TrayNotifyWhenHidden { get; set; } = true;

    public double SnoozeMinutes { get; set; } = 5;

    public bool QuietHoursEnabled { get; set; }

    public string QuietStart { get; set; } = "23:00";

    public string QuietEnd { get; set; } = "08:00";

    public SoundSettings Sounds { get; set; } = new();

    public HotkeySettings Hotkeys { get; set; } = new();
}
