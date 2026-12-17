namespace DesktopPet.Models;

public sealed class HotkeyBinding
{
    public bool Enabled { get; set; }

    public string Gesture { get; set; } = "";
}

public sealed class HotkeySettings
{
    public HotkeyBinding TogglePet { get; set; } = new() { Gesture = "Ctrl+Alt+P" };

    public HotkeyBinding NextPet { get; set; } = new() { Gesture = "Ctrl+Alt+N" };

    public HotkeyBinding PomodoroToggle { get; set; } = new() { Gesture = "Ctrl+Alt+Space" };

    public HotkeyBinding MuteReminders { get; set; } = new() { Gesture = "Ctrl+Alt+M" };

    public HotkeyBinding ToggleLock { get; set; } = new() { Gesture = "Ctrl+Alt+L" };
}
