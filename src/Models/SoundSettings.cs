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
}
