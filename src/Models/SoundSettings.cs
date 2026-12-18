namespace DesktopPet.Models;

public enum SoundSlot
{
    Click,
    Reminder,
    Pomodoro,
}

public sealed class SoundSlotSettings
{
    public bool Enabled { get; set; } = true;

    public double Volume { get; set; } = 80;
}

public sealed class SoundSettings
{
    public SoundSlotSettings Click { get; set; } = new() { Enabled = false };

    public SoundSlotSettings Reminder { get; set; } = new();

    public SoundSlotSettings Pomodoro { get; set; } = new();

    /// <summary>总音量（0–100），作用于导入的自定义音频与动作自带 WAV；系统默认提示音不受控。</summary>
    public double MasterVolume { get; set; } = 100;
}
