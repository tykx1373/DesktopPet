using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed class FocusBarViewModel
{
    public string Label { get; init; } = "";

    public double Height { get; init; } = 3;

    public string ValueText { get; init; } = "";

    public string Tooltip { get; init; } = "";
}

public sealed record FocusReminderModeOption(FocusReminderMode Value, string Label);

/// <summary>番茄钟窗口的视图模型：倒计时显示、阶段文案、控制命令、长休息 / 目标设置与专注统计。</summary>
public partial class PomodoroViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly PomodoroService _service;
    private readonly StatsService _statsService;
    private readonly Action? _openStats;

    [ObservableProperty]
    private string _timeText = "25:00";

    [ObservableProperty]
    private string _phaseText = "未开始";

    [ObservableProperty]
    private string _cycleText = "";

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
    private bool _longBreakEnabled;

    [ObservableProperty]
    private double _longBreakEveryRounds;

    [ObservableProperty]
    private double _longBreakMinutes;

    [ObservableProperty]
    private bool _autoStartNextFocus;

    [ObservableProperty]
    private bool _autoStartBreak;

    [ObservableProperty]
    private bool _dailyGoalEnabled;

    [ObservableProperty]
    private double _dailyGoalRounds;

    [ObservableProperty]
    private FocusReminderMode _focusReminderMode;

    [ObservableProperty]
    private bool _quietWhileFocus;

    [ObservableProperty]
    private string _focusDoneMessage = "";

    [ObservableProperty]
    private string _breakDoneMessage = "";

    [ObservableProperty]
    private bool _soundEnabled;

    [ObservableProperty]
    private string _todayFocusSummary = "今日专注 0 轮 · 0 分钟";

    [ObservableProperty]
    private string _weekFocusSummary = "近 7 天 0 轮 · 0 分钟 · 连续专注 0 天";

    [ObservableProperty]
    private string _goalSummary = "";

    [ObservableProperty]
    private double _goalProgress;

    public ObservableCollection<FocusBarViewModel> WeekBars { get; } = [];

    public IReadOnlyList<FocusReminderModeOption> FocusReminderOptions { get; } =
    [
        new(FocusReminderMode.Normal, "照常提醒"),
        new(FocusReminderMode.Silent, "静默（只记日志）"),
        new(FocusReminderMode.DelayToBreak, "延迟到休息时提示"),
    ];

    public PomodoroViewModel(SettingsService settings, PomodoroService service, StatsService statsService, Action? openStats = null)
    {
        _settings = settings;
        _service = service;
        _statsService = statsService;
        _openStats = openStats;
        var pomodoro = settings.Current.Pomodoro;
        _focusMinutes = pomodoro.FocusMinutes;
        _breakMinutes = pomodoro.BreakMinutes;
        _longBreakEnabled = pomodoro.LongBreakEnabled;
        _longBreakEveryRounds = pomodoro.LongBreakEveryRounds;
        _longBreakMinutes = pomodoro.LongBreakMinutes;
        _autoStartNextFocus = pomodoro.AutoStartNextFocus;
        _autoStartBreak = pomodoro.AutoStartBreak;
        _dailyGoalEnabled = pomodoro.DailyGoalEnabled;
        _dailyGoalRounds = pomodoro.DailyGoalRounds;
        _focusReminderMode = pomodoro.FocusReminderMode;
        _quietWhileFocus = pomodoro.QuietWhileFocus;
        _focusDoneMessage = pomodoro.FocusDoneMessage;
        _breakDoneMessage = pomodoro.BreakDoneMessage;
        _soundEnabled = pomodoro.SoundEnabled;

        _service.StateChanged += Refresh;
        _service.Tick += UpdateTime;
        _statsService.Changed += RefreshStats;
        Refresh();
        RefreshStats();
    }

    public void RefreshStats()
    {
        var pomodoro = _settings.Current.Pomodoro;
        if (!_settings.Current.StatsEnabled)
        {
            TodayFocusSummary = "统计已关闭（在「提醒」页可重新开启）";
            WeekFocusSummary = "统计已关闭，暂不记录专注与提醒数据";
            GoalSummary = "统计已关闭，不统计今日目标进度";
            GoalProgress = 0;
        }
        else
        {
            TodayFocusSummary = $"今日专注 {_statsService.TodayFocusRounds} 轮 · {_statsService.TodayFocusMinutes} 分钟";
            var totals = _statsService.GetFocusTotals(7);
            WeekFocusSummary = $"近 7 天 {totals.Rounds} 轮 · {totals.Minutes} 分钟 · 连续专注 {_statsService.GetFocusStreakDays()} 天";
            if (pomodoro.DailyGoalEnabled)
            {
                var goal = Math.Clamp(pomodoro.DailyGoalRounds, 1, 12);
                var rounds = _statsService.TodayFocusRounds;
                GoalSummary = $"今日目标 {Math.Min(rounds, goal)} / {goal} 轮{(rounds >= goal ? " · 已达成" : "")}";
                GoalProgress = Math.Clamp(rounds * 100.0 / goal, 0, 100);
            }
            else
            {
                GoalSummary = "未开启每日专注目标（可在下方设置）";
                GoalProgress = 0;
            }
        }

        var days = _statsService.GetRecentFocusDays(7);
        var maxMinutes = Math.Max(1, days.Max(d => d.Minutes));
        WeekBars.Clear();
        foreach (var day in days)
        {
            var height = day.Minutes <= 0 ? 3.0 : Math.Max(6.0, 56.0 * day.Minutes / maxMinutes);
            var weekday = day.Date.DayOfWeek switch
            {
                DayOfWeek.Monday => "一",
                DayOfWeek.Tuesday => "二",
                DayOfWeek.Wednesday => "三",
                DayOfWeek.Thursday => "四",
                DayOfWeek.Friday => "五",
                DayOfWeek.Saturday => "六",
                _ => "日",
            };
            WeekBars.Add(new FocusBarViewModel
            {
                Label = weekday,
                Height = Math.Round(height, 1),
                ValueText = day.Minutes > 0 ? day.Minutes.ToString(CultureInfo.InvariantCulture) : "",
                Tooltip = $"{day.Date:MM-dd}：{day.Rounds} 轮 · {day.Minutes} 分钟",
            });
        }
    }

    public void SyncFromSettings()
    {
        var pomodoro = _settings.Current.Pomodoro;
        FocusMinutes = Math.Clamp(pomodoro.FocusMinutes, 5, 90);
        BreakMinutes = Math.Clamp(pomodoro.BreakMinutes, 1, 30);
        LongBreakEnabled = pomodoro.LongBreakEnabled;
        LongBreakEveryRounds = Math.Clamp(pomodoro.LongBreakEveryRounds <= 0 ? 4 : pomodoro.LongBreakEveryRounds, 2, 8);
        LongBreakMinutes = Math.Clamp(pomodoro.LongBreakMinutes <= 0 ? 15 : pomodoro.LongBreakMinutes, 5, 45);
        AutoStartNextFocus = pomodoro.AutoStartNextFocus;
        AutoStartBreak = pomodoro.AutoStartBreak;
        DailyGoalEnabled = pomodoro.DailyGoalEnabled;
        DailyGoalRounds = Math.Clamp(pomodoro.DailyGoalRounds <= 0 ? 4 : pomodoro.DailyGoalRounds, 1, 12);
        FocusReminderMode = pomodoro.FocusReminderMode;
        QuietWhileFocus = pomodoro.QuietWhileFocus;
        FocusDoneMessage = pomodoro.FocusDoneMessage;
        BreakDoneMessage = pomodoro.BreakDoneMessage;
        SoundEnabled = pomodoro.SoundEnabled;
        Refresh();
        RefreshStats();
    }

    private void Refresh()
    {
        UpdateTime();
        PhaseText = _service.Phase switch
        {
            PomodoroPhase.Focus => _service.IsPaused ? "专注 · 已暂停" : "专注中",
            PomodoroPhase.Break => _service.IsPaused ? "休息 · 已暂停" : "休息中",
            PomodoroPhase.LongBreak => _service.IsPaused ? "长休息 · 已暂停" : "长休息中",
            _ => "未开始",
        };
        PrimaryButtonText = _service.Phase == PomodoroPhase.Idle
            ? "开始专注"
            : _service.IsPaused
                ? (_service.Phase == PomodoroPhase.Focus ? "继续专注" : "继续休息")
                : "暂停";
        CanSkip = _service.Phase != PomodoroPhase.Idle;
        CanReset = _service.Phase != PomodoroPhase.Idle;

        var pomodoro = _settings.Current.Pomodoro;
        if (pomodoro.LongBreakEnabled)
        {
            var every = Math.Clamp(pomodoro.LongBreakEveryRounds <= 0 ? 4 : pomodoro.LongBreakEveryRounds, 2, 8);
            var done = _service.CompletedFocusInCycle;
            var inCycle = done % every;
            if (_service.Phase == PomodoroPhase.LongBreak && inCycle == 0 && done > 0)
            {
                inCycle = every;
            }

            CycleText = $"长休息周期：{inCycle} / {every} 轮（每 {every} 轮后休息 {Math.Clamp(pomodoro.LongBreakMinutes, 5, 45)} 分钟）";
        }
        else
        {
            CycleText = "";
        }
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

    partial void OnLongBreakEnabledChanged(bool value)
    {
        if (_settings.Current.Pomodoro.LongBreakEnabled == value)
        {
            return;
        }

        _settings.Current.Pomodoro.LongBreakEnabled = value;
        _settings.ApplyChange();
        Refresh();
    }

    partial void OnLongBreakEveryRoundsChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 2, 8);
        if (Math.Abs(clamped - value) > 0.001)
        {
            LongBreakEveryRounds = clamped;
            return;
        }

        if (Math.Abs(_settings.Current.Pomodoro.LongBreakEveryRounds - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.Pomodoro.LongBreakEveryRounds = (int)clamped;
        _settings.ApplyChange();
        Refresh();
    }

    partial void OnLongBreakMinutesChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 5, 45);
        if (Math.Abs(clamped - value) > 0.001)
        {
            LongBreakMinutes = clamped;
            return;
        }

        if (Math.Abs(_settings.Current.Pomodoro.LongBreakMinutes - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.Pomodoro.LongBreakMinutes = (int)clamped;
        _settings.ApplyChange();
        Refresh();
    }

    partial void OnAutoStartNextFocusChanged(bool value)
    {
        if (_settings.Current.Pomodoro.AutoStartNextFocus == value)
        {
            return;
        }

        _settings.Current.Pomodoro.AutoStartNextFocus = value;
        _settings.ApplyChange();
    }

    partial void OnAutoStartBreakChanged(bool value)
    {
        if (_settings.Current.Pomodoro.AutoStartBreak == value)
        {
            return;
        }

        _settings.Current.Pomodoro.AutoStartBreak = value;
        _settings.ApplyChange();
    }

    partial void OnDailyGoalEnabledChanged(bool value)
    {
        if (_settings.Current.Pomodoro.DailyGoalEnabled == value)
        {
            return;
        }

        _settings.Current.Pomodoro.DailyGoalEnabled = value;
        _settings.ApplyChange();
        RefreshStats();
    }

    partial void OnDailyGoalRoundsChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 1, 12);
        if (Math.Abs(clamped - value) > 0.001)
        {
            DailyGoalRounds = clamped;
            return;
        }

        if (Math.Abs(_settings.Current.Pomodoro.DailyGoalRounds - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.Pomodoro.DailyGoalRounds = (int)clamped;
        _settings.ApplyChange();
        RefreshStats();
    }

    partial void OnFocusReminderModeChanged(FocusReminderMode value)
    {
        if (_settings.Current.Pomodoro.FocusReminderMode == value)
        {
            return;
        }

        _settings.Current.Pomodoro.FocusReminderMode = value;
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

    [RelayCommand]
    private void OpenStats()
    {
        _openStats?.Invoke();
    }
}
