using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

/// <summary>提醒页番茄钟卡片的视图模型：倒计时显示、阶段文案与控制命令。</summary>
public partial class PomodoroViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly PomodoroService _service;

    [ObservableProperty]
    private string _timeText = "25:00";

    [ObservableProperty]
    private string _phaseText = "未开始";

    [ObservableProperty]
    private string _primaryButtonText = "开始专注";

    [ObservableProperty]
    private bool _canSkip;

    [ObservableProperty]
    private bool _canReset;

    [ObservableProperty]
    private double _focusMinutes;

    [ObservableProperty]
    private double _breakMinutes;

    [ObservableProperty]
    private bool _quietWhileFocus;

    [ObservableProperty]
    private string _focusDoneMessage = "";

    [ObservableProperty]
    private string _breakDoneMessage = "";

    [ObservableProperty]
    private bool _soundEnabled;

    public PomodoroViewModel(SettingsService settings, PomodoroService service)
    {
        _settings = settings;
        _service = service;
        var pomodoro = settings.Current.Pomodoro;
        _focusMinutes = pomodoro.FocusMinutes;
        _breakMinutes = pomodoro.BreakMinutes;
        _quietWhileFocus = pomodoro.QuietWhileFocus;
        _focusDoneMessage = pomodoro.FocusDoneMessage;
        _breakDoneMessage = pomodoro.BreakDoneMessage;
        _soundEnabled = pomodoro.SoundEnabled;

        _service.StateChanged += Refresh;
        _service.Tick += UpdateTime;
        Refresh();
    }

    public void SyncFromSettings()
    {
        var pomodoro = _settings.Current.Pomodoro;
        FocusMinutes = Math.Clamp(pomodoro.FocusMinutes, 5, 90);
        BreakMinutes = Math.Clamp(pomodoro.BreakMinutes, 1, 30);
        QuietWhileFocus = pomodoro.QuietWhileFocus;
        FocusDoneMessage = pomodoro.FocusDoneMessage;
        BreakDoneMessage = pomodoro.BreakDoneMessage;
        SoundEnabled = pomodoro.SoundEnabled;
        Refresh();
    }

    private void Refresh()
    {
        UpdateTime();
        PhaseText = _service.Phase switch
        {
            PomodoroPhase.Focus => _service.IsPaused ? "专注 · 已暂停" : "专注中",
            PomodoroPhase.Break => _service.IsPaused ? "休息 · 已暂停" : "休息中",
            _ => "未开始",
        };
        PrimaryButtonText = _service.Phase == PomodoroPhase.Idle
            ? "开始专注"
            : _service.IsPaused
                ? (_service.Phase == PomodoroPhase.Focus ? "继续专注" : "继续休息")
                : "暂停";
        CanSkip = _service.Phase != PomodoroPhase.Idle;
        CanReset = _service.Phase != PomodoroPhase.Idle;
    }

    private void UpdateTime()
    {
        var seconds = _service.Phase == PomodoroPhase.Idle
            ? Math.Clamp(_settings.Current.Pomodoro.FocusMinutes, 5, 90) * 60.0
            : Math.Max(0, _service.RemainingSeconds);
        var total = (int)Math.Ceiling(seconds);
        var text = $"{total / 60:00}:{total % 60:00}";
        if (TimeText != text)
        {
            TimeText = text;
        }
    }

    partial void OnFocusMinutesChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 5, 90);
        if (Math.Abs(clamped - value) > 0.001)
        {
            FocusMinutes = clamped;
            return;
        }

        if (Math.Abs(_settings.Current.Pomodoro.FocusMinutes - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.Pomodoro.FocusMinutes = clamped;
        _settings.ApplyChange();
        if (_service.Phase == PomodoroPhase.Idle)
        {
            UpdateTime();
        }
    }

    partial void OnBreakMinutesChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 1, 30);
        if (Math.Abs(clamped - value) > 0.001)
        {
            BreakMinutes = clamped;
            return;
        }

        if (Math.Abs(_settings.Current.Pomodoro.BreakMinutes - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.Pomodoro.BreakMinutes = clamped;
        _settings.ApplyChange();
    }

    partial void OnQuietWhileFocusChanged(bool value)
    {
        if (_settings.Current.Pomodoro.QuietWhileFocus == value)
        {
            return;
        }

        _settings.Current.Pomodoro.QuietWhileFocus = value;
        _settings.ApplyChange();
    }

    partial void OnFocusDoneMessageChanged(string value)
    {
        value ??= "";
        if (value.Length > 40)
        {
            value = value[..40];
            FocusDoneMessage = value;
            return;
        }

        if (_settings.Current.Pomodoro.FocusDoneMessage == value)
        {
            return;
        }

        _settings.Current.Pomodoro.FocusDoneMessage = value;
        _settings.ApplyChange();
    }

    partial void OnBreakDoneMessageChanged(string value)
    {
        value ??= "";
        if (value.Length > 40)
        {
            value = value[..40];
            BreakDoneMessage = value;
            return;
        }

        if (_settings.Current.Pomodoro.BreakDoneMessage == value)
        {
            return;
        }

        _settings.Current.Pomodoro.BreakDoneMessage = value;
        _settings.ApplyChange();
    }

    partial void OnSoundEnabledChanged(bool value)
    {
        if (_settings.Current.Pomodoro.SoundEnabled == value)
        {
            return;
        }

        _settings.Current.Pomodoro.SoundEnabled = value;
        _settings.ApplyChange();
    }

    [RelayCommand]
    private void Primary()
    {
        if (_service.Phase == PomodoroPhase.Idle)
        {
            _service.Start();
        }
        else if (_service.IsPaused)
        {
            _service.Resume();
        }
        else
        {
            _service.Pause();
        }
    }

    [RelayCommand]
    private void Skip()
    {
        _service.Skip();
    }

    [RelayCommand]
    private void Reset()
    {
        _service.Reset();
    }
}
