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

    [ObservableProperty]
    private bool _activeHoursEnabled;

    [ObservableProperty]
    private string _activeStart = "09:00";

    [ObservableProperty]
    private string _activeEnd = "18:00";

    public bool IsInterval => Type == ReminderType.Interval;

    public bool IsDaily => Type == ReminderType.Daily;

    public bool Mon
    {
        get => HasDay(WeekdayMask.Mon);
        set => SetDay(WeekdayMask.Mon, value);
    }

    public bool Tue
    {
        get => HasDay(WeekdayMask.Tue);
        set => SetDay(WeekdayMask.Tue, value);
    }

    public bool Wed
    {
        get => HasDay(WeekdayMask.Wed);
        set => SetDay(WeekdayMask.Wed, value);
    }

    public bool Thu
    {
        get => HasDay(WeekdayMask.Thu);
        set => SetDay(WeekdayMask.Thu, value);
    }

    public bool Fri
    {
        get => HasDay(WeekdayMask.Fri);
        set => SetDay(WeekdayMask.Fri, value);
    }

    public bool Sat
    {
        get => HasDay(WeekdayMask.Sat);
        set => SetDay(WeekdayMask.Sat, value);
    }

    public bool Sun
    {
        get => HasDay(WeekdayMask.Sun);
        set => SetDay(WeekdayMask.Sun, value);
    }

    public string Summary
    {
        get
        {
            if (Type == ReminderType.Daily)
            {
                return $"{DescribeWeekdays(Definition.Weekdays)} {TimeText}";
            }

            var text = $"每 {IntervalMinutes:F0} 分钟";
            if (ActiveHoursEnabled)
            {
                text += $"（仅 {ActiveStart}–{ActiveEnd}）";
            }

            return text;
        }
    }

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

    [RelayCommand]
    private void SetWeekdaysEveryday()
    {
        ApplyWeekdays(WeekdayMask.All, "已设为每天");
    }

    [RelayCommand]
    private void SetWeekdaysWorkdays()
    {
        ApplyWeekdays(WeekdayMask.Workdays, "已设为工作日（周一至周五）");
    }

    [RelayCommand]
    private void SetWeekdaysWeekend()
    {
        ApplyWeekdays(WeekdayMask.Weekend, "已设为周末");
    }

    private void ApplyWeekdays(WeekdayMask mask, string message)
    {
        if (Definition.Weekdays == mask)
        {
            return;
        }

        Definition.Weekdays = mask;
        _settings.ApplyChange();
        RaiseWeekdayProperties();
    }

    private bool HasDay(WeekdayMask flag) => (Definition.Weekdays & flag) != 0;

    private void SetDay(WeekdayMask flag, bool value)
    {
        var current = Definition.Weekdays;
        var next = value ? current | flag : current & ~flag;
        if (next == current)
        {
            return;
        }

        if (next == WeekdayMask.None)
        {
            // 至少保留一天
            next = flag;
        }

        Definition.Weekdays = next;
        _settings.ApplyChange();
        RaiseWeekdayProperties();
    }

    private void RaiseWeekdayProperties()
    {
        OnPropertyChanged(nameof(Mon));
        OnPropertyChanged(nameof(Tue));
        OnPropertyChanged(nameof(Wed));
        OnPropertyChanged(nameof(Thu));
        OnPropertyChanged(nameof(Fri));
        OnPropertyChanged(nameof(Sat));
        OnPropertyChanged(nameof(Sun));
        OnPropertyChanged(nameof(Summary));
    }

    public static string DescribeWeekdays(WeekdayMask mask)
    {
        if (mask == WeekdayMask.All)
        {
            return "每日";
        }

        if (mask == WeekdayMask.Workdays)
        {
            return "工作日";
        }

        if (mask == WeekdayMask.Weekend)
        {
            return "周末";
        }

        var parts = new List<string>();
        if ((mask & WeekdayMask.Mon) != 0) parts.Add("周一");
        if ((mask & WeekdayMask.Tue) != 0) parts.Add("周二");
        if ((mask & WeekdayMask.Wed) != 0) parts.Add("周三");
        if ((mask & WeekdayMask.Thu) != 0) parts.Add("周四");
        if ((mask & WeekdayMask.Fri) != 0) parts.Add("周五");
        if ((mask & WeekdayMask.Sat) != 0) parts.Add("周六");
        if ((mask & WeekdayMask.Sun) != 0) parts.Add("周日");
        return parts.Count == 0 ? "每日" : string.Join("、", parts);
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
        _activeHoursEnabled = definition.ActiveHoursEnabled;
        _activeStart = definition.ActiveStart;
        _activeEnd = definition.ActiveEnd;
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

    partial void OnActiveHoursEnabledChanged(bool value)
    {
        if (Definition.ActiveHoursEnabled == value)
        {
            return;
        }

        Definition.ActiveHoursEnabled = value;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnActiveStartChanged(string value)
    {
        value ??= "";
        if (value.Length > 5)
        {
            value = value[..5];
            _activeStart = value;
            OnPropertyChanged(nameof(ActiveStart));
        }

        if (Definition.ActiveStart == value)
        {
            return;
        }

        Definition.ActiveStart = value.Length == 5 ? value : Definition.ActiveStart;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnActiveEndChanged(string value)
    {
        value ??= "";
        if (value.Length > 5)
        {
            value = value[..5];
            _activeEnd = value;
            OnPropertyChanged(nameof(ActiveEnd));
        }

        if (Definition.ActiveEnd == value)
        {
            return;
        }

        Definition.ActiveEnd = value.Length == 5 ? value : Definition.ActiveEnd;
        _settings.ApplyChange();
        OnPropertyChanged(nameof(Summary));
    }
}
