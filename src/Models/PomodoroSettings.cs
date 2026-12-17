namespace DesktopPet.Models;

public sealed class PomodoroSettings
{
    public double FocusMinutes { get; set; } = 25;

    public double BreakMinutes { get; set; } = 5;

    public bool QuietWhileFocus { get; set; } = true;

    public string FocusDoneMessage { get; set; } = "专注完成，休息一下吧～";

    public string BreakDoneMessage { get; set; } = "休息结束，继续加油！";

    public bool SoundEnabled { get; set; } = true;
}
