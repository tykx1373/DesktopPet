using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

/// <summary>单个全局快捷键动作的录制与开关状态。</summary>
public partial class HotkeyOptionViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly Action<HotkeyOptionViewModel> _onChanged;
    private bool _syncing;

    public string ActionKey { get; }

    public string Title { get; }

    public string Hint { get; }

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private string _gesture = "";

    public string GestureDisplay => string.IsNullOrWhiteSpace(Gesture) ? "点击后按键录制" : Gesture;

    public HotkeyOptionViewModel(
        SettingsService settings,
        HotkeyAction action,
        string actionKey,
        string title,
        string hint,
        Action<HotkeyOptionViewModel> onChanged)
    {
        _settings = settings;
        ActionKey = actionKey;
        Title = title;
        Hint = hint;
        _onChanged = onChanged;

        var binding = GetBinding();
        _gesture = binding.Gesture ?? "";
        _enabled = binding.Enabled;
    }

    public HotkeyBinding GetBinding()
    {
        var hotkeys = _settings.Current.Hotkeys ??= new HotkeySettings();
        return ActionKey switch
        {
            "toggle-pet" => hotkeys.TogglePet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+P" },
            "next-pet" => hotkeys.NextPet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+N" },
            "pomodoro" => hotkeys.PomodoroToggle ??= new HotkeyBinding { Gesture = "Ctrl+Alt+Space" },
            "mute" => hotkeys.MuteReminders ??= new HotkeyBinding { Gesture = "Ctrl+Alt+M" },
            _ => hotkeys.ToggleLock ??= new HotkeyBinding { Gesture = "Ctrl+Alt+L" },
        };
    }

    public void SetGesture(string gesture, bool enable)
    {
        gesture ??= "";
        _syncing = true;
        Gesture = gesture;
        Enabled = enable;
        _syncing = false;

        var binding = GetBinding();
        binding.Gesture = gesture;
        binding.Enabled = enable;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(GestureDisplay));
        _onChanged(this);
    }

    public void SyncFromSettings()
    {
        _syncing = true;
        var binding = GetBinding();
        Gesture = binding.Gesture ?? "";
        Enabled = binding.Enabled;
        _syncing = false;
        OnPropertyChanged(nameof(GestureDisplay));
    }

    partial void OnGestureChanged(string value)
    {
        value ??= "";
        if (value.Length > 40)
        {
            value = value[..40];
            _gesture = value;
            OnPropertyChanged(nameof(Gesture));
        }

        OnPropertyChanged(nameof(GestureDisplay));
    }

    partial void OnEnabledChanged(bool value)
    {
        if (_syncing)
        {
            return;
        }

        var binding = GetBinding();
        if (binding.Enabled == value)
        {
            return;
        }

        binding.Enabled = value;
        _settings.ApplyChange();
        _onChanged(this);
    }
}
