using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

/// <summary>提醒列表中的单条可编辑提醒，属性变化即时写回设置。</summary>
public partial class ReminderOptionViewModel : ObservableObject
{
    private readonly SettingsService _settings;

    public ReminderDefinition Definition { get; }

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private ReminderType _type;

    [ObservableProperty]
    private double _intervalMinutes;

    [ObservableProperty]
    private string _timeText;

    [ObservableProperty]
    private string _message;

    [ObservableProperty]
    private ReminderStyle _style;

    [ObservableProperty]
    private bool _sound;

    [ObservableProperty]
    private bool _isExpanded;

    public bool IsInterval => Type == ReminderType.Interval;

    public bool IsDaily => Type == ReminderType.Daily;

    public string Summary => Type == ReminderType.Daily
        ? $"每日 {TimeText}"
        : $"每 {IntervalMinutes:F0} 分钟";

    public string ExpandButtonText => IsExpanded ? "收起" : "编辑";

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandButtonText));
    }

    [RelayCommand]
    private void ToggleExpand()
    {
        IsExpanded = !IsExpanded;
    }

    public ReminderOptionViewModel(SettingsService settings, ReminderDefinition definition)
    {
        _settings = settings;
        Definition = definition;
        _name = definition.Name;
        _enabled = definition.Enabled;
        _type = definition.Type;
        _intervalMinutes = definition.IntervalMinutes;
        _timeText = definition.TimeText;
        _message = definition.Message;
        _style = definition.Style;
        _sound = definition.Sound;
    }

    partial void OnNameChanged(string value)
    {
        value ??= "";
        if (value.Length > 20)
        {
            value = value[..20];
            _name = value;
            OnPropertyChanged(nameof(Name));
        }

        if (Definition.Name == value)
        {
            return;
        }

        Definition.Name = value;
        _settings.ApplyChange();
    }

    partial void OnEnabledChanged(bool value)
    {
        if (Definition.Enabled == value)
        {
            return;
        }

        Definition.Enabled = value;
        _settings.ApplyChange();
    }

    partial void OnTypeChanged(ReminderType value)
    {
        if (Definition.Type == value)
        {
            return;
        }

        Definition.Type = value;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(IsInterval));
        OnPropertyChanged(nameof(IsDaily));
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnIntervalMinutesChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 1, 240);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _intervalMinutes = clamped;
            OnPropertyChanged(nameof(IntervalMinutes));
        }

        if (Math.Abs(Definition.IntervalMinutes - clamped) <= 0.001)
        {
            return;
        }

        Definition.IntervalMinutes = clamped;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnTimeTextChanged(string value)
    {
        value ??= "";
        if (value.Length > 8)
        {
            value = value[..8];
            _timeText = value;
            OnPropertyChanged(nameof(TimeText));
        }

        if (Definition.TimeText == value)
        {
            return;
        }

        Definition.TimeText = value;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnMessageChanged(string value)
    {
        value ??= "";
        if (value.Length > 80)
        {
            value = value[..80];
            _message = value;
            OnPropertyChanged(nameof(Message));
        }

        if (Definition.Message == value)
        {
            return;
        }

        Definition.Message = value;
        _settings.ApplyChange();
    }

    partial void OnStyleChanged(ReminderStyle value)
    {
        if (Definition.Style == value)
        {
            return;
        }

        Definition.Style = value;
        _settings.ApplyChange();
    }

    partial void OnSoundChanged(bool value)
    {
        if (Definition.Sound == value)
        {
            return;
        }

        Definition.Sound = value;
        _settings.ApplyChange();
    }
}
