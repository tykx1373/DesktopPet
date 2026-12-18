using System.Globalization;
using System.Windows.Threading;
using DesktopPet.Models;

namespace DesktopPet.Services;

public readonly record struct ReminderTriggerInfo(bool IsSnooze, bool Suppressed);

/// <summary>按设置中的提醒列表调度：支持间隔重复与每日定时（可限定星期与工作时段）、稍后提醒与免打扰时段，基于真实时钟以正确处理休眠唤醒。</summary>
public sealed class ReminderService : IDisposable
{
    private sealed class Schedule
    {
        public DateTime NextDue;
        public string Signature = "";
    }

    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<string, Schedule> _schedules = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTime> _snoozes = new(StringComparer.Ordinal);
    private ReminderDefinition? _lastFired;
    private DateTime _lastFiredAt;

    public event Action<ReminderDefinition, ReminderTriggerInfo>? ReminderDue;

    public ReminderService(SettingsService settings)
    {
        _settings = settings;
        _timer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(500),
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public bool CanSnooze
    {
        get
        {
            if (_lastFired == null || _settings.Current.RemindersMuted)
            {
                return false;
            }

            if (DateTime.Now - _lastFiredAt > TimeSpan.FromMinutes(10))
            {
                return false;
            }

            var reminder = _lastFired;
            return reminder.Enabled && _settings.Current.Reminders.Any(r => ReferenceEquals(r, reminder));
        }
    }

    public string SnoozeMenuText
    {
        get
        {
            var name = _lastFired?.Name ?? "提醒";
            var minutes = Math.Clamp(Math.Round(_settings.Current.SnoozeMinutes <= 0 ? 5 : _settings.Current.SnoozeMinutes), 1, 30);
            return $"稍后提醒：{name}（{minutes:F0} 分钟）";
        }
    }

    /// <summary>为刚触发过的提醒安排一次延迟提醒；返回是否成功安排。</summary>
    public bool SnoozeLast()
    {
        if (!CanSnooze || _lastFired == null)
        {
            return false;
        }

        var minutes = Math.Clamp(Math.Round(_settings.Current.SnoozeMinutes <= 0 ? 5 : _settings.Current.SnoozeMinutes), 1, 30);
        _snoozes[_lastFired.Id] = DateTime.Now.AddMinutes(minutes);
        _lastFired = null;
        return true;
    }

    public bool IsSuppressedNow()
    {
        if (_settings.Current.RemindersMuted)
        {
            return true;
        }

        return _settings.Current.QuietHoursEnabled && IsInQuietHours(DateTime.Now);
    }

    public bool IsInQuietHours(DateTime now)
    {
        if (!_settings.Current.QuietHoursEnabled)
        {
            return false;
        }

        var start = ParseTime(_settings.Current.QuietStart, new TimeOnly(23, 0));
        var end = ParseTime(_settings.Current.QuietEnd, new TimeOnly(8, 0));
        if (start == end)
        {
            return false;
        }

        var current = TimeOnly.FromDateTime(now);
        return start < end
            ? current >= start && current < end
            : current >= start || current < end;
    }

    private void OnTimerTick(object? sender, EventArgs e) => Check();

    private void Check()
    {
        var now = DateTime.Now;
        var reminders = _settings.Current.Reminders;

        var stale = _schedules.Keys.Where(id => reminders.All(r => r.Id != id)).ToList();
        foreach (var id in stale)
        {
            _schedules.Remove(id);
        }

        foreach (var id in _snoozes.Keys.Where(id => reminders.All(r => r.Id != id || !r.Enabled)).ToList())
        {
            _snoozes.Remove(id);
        }

        foreach (var reminder in reminders)
        {
            if (!reminder.Enabled)
            {
                _schedules.Remove(reminder.Id);
                _snoozes.Remove(reminder.Id);
                continue;
            }

            var signature = BuildSignature(reminder);
            if (!_schedules.TryGetValue(reminder.Id, out var schedule) || schedule.Signature != signature)
            {
                _schedules[reminder.Id] = new Schedule
                {
                    Signature = signature,
                    NextDue = ComputeNextDue(reminder, now),
                };
                continue;
            }

            if (now < schedule.NextDue)
            {
                continue;
            }

            // 到点但正处在工作时段之外（例如修改了时段或电脑从睡眠唤醒）：不触发，直接对齐到下一个可用时间
            if (!IsWithinActiveHours(reminder, now))
            {
                schedule.NextDue = AdjustToActiveHours(
                    reminder.Type == ReminderType.Daily
                        ? ComputeNextDaily(now, ParseTime(reminder.TimeText, new TimeOnly(9, 0)), reminder.Weekdays)
                        : now.AddMinutes(Math.Clamp(reminder.IntervalMinutes, 1, 240)),
                    reminder);
                continue;
            }

            // 先安排下一次再触发，避免回调期间修改设置造成重复触发
            schedule.NextDue = reminder.Type == ReminderType.Daily
                ? ComputeNextDaily(now, ParseTime(reminder.TimeText, new TimeOnly(9, 0)), reminder.Weekdays)
                : AdjustToActiveHours(now.AddMinutes(Math.Clamp(reminder.IntervalMinutes, 1, 240)), reminder);
            Fire(reminder, isSnooze: false, now);
        }

        foreach (var (id, due) in _snoozes.ToList())
        {
            if (now < due)
            {
                continue;
            }

            _snoozes.Remove(id);
            var reminder = reminders.FirstOrDefault(r => r.Id == id && r.Enabled);
            if (reminder == null)
            {
                continue;
            }

            Fire(reminder, isSnooze: true, now);
        }
    }

    private void Fire(ReminderDefinition reminder, bool isSnooze, DateTime now)
    {
        var suppressed = IsSuppressedNow();
        if (!suppressed)
        {
            _lastFired = reminder;
            _lastFiredAt = now;
        }

        ReminderDue?.Invoke(reminder, new ReminderTriggerInfo(isSnooze, suppressed));
    }

    private static string BuildSignature(ReminderDefinition reminder)
    {
        if (reminder.Type == ReminderType.Daily)
        {
            return $"D|{reminder.TimeText}|{(int)reminder.Weekdays}";
        }

        return reminder.ActiveHoursEnabled
            ? $"I|{reminder.IntervalMinutes:F2}|A|{reminder.ActiveStart}-{reminder.ActiveEnd}"
            : $"I|{reminder.IntervalMinutes:F2}";
    }

    public static DateTime ComputeNextDue(ReminderDefinition reminder, DateTime now)
    {
        if (reminder.Type == ReminderType.Daily)
        {
            return ComputeNextDaily(now, ParseTime(reminder.TimeText, new TimeOnly(9, 0)), reminder.Weekdays);
        }

        return AdjustToActiveHours(now.AddMinutes(Math.Clamp(reminder.IntervalMinutes, 1, 240)), reminder);
    }

    /// <summary>按星期掩码找到下一个允许的每日触发时间（含当天）。</summary>
    public static DateTime ComputeNextDaily(DateTime now, TimeOnly time, WeekdayMask mask = WeekdayMask.All)
    {
        if (mask == WeekdayMask.None)
        {
            mask = WeekdayMask.All;
        }

        var today = now.Date + time.ToTimeSpan();
        for (var offset = 0; offset < 8; offset++)
        {
            var candidate = today.AddDays(offset);
            if (!IsDayAllowed(candidate.DayOfWeek, mask))
            {
                continue;
            }

            if (candidate > now)
            {
                return candidate;
            }
        }

        // 兜底：理论不会走到（All 一定会在 7 天内命中）
        return today.AddDays(7);
    }

    public static bool IsDayAllowed(DayOfWeek day, WeekdayMask mask)
    {
        if (mask == WeekdayMask.None)
        {
            return true;
        }

        var flag = day switch
        {
            DayOfWeek.Monday => WeekdayMask.Mon,
            DayOfWeek.Tuesday => WeekdayMask.Tue,
            DayOfWeek.Wednesday => WeekdayMask.Wed,
            DayOfWeek.Thursday => WeekdayMask.Thu,
            DayOfWeek.Friday => WeekdayMask.Fri,
            DayOfWeek.Saturday => WeekdayMask.Sat,
            _ => WeekdayMask.Sun,
        };
        return (mask & flag) != 0;
    }

    /// <summary>间隔提醒是否处于允许的工作时段内（未启用或起止相同视为全天允许）。</summary>
    public static bool IsWithinActiveHours(ReminderDefinition reminder, DateTime time)
    {
        if (!reminder.ActiveHoursEnabled || reminder.Type != ReminderType.Interval)
        {
            return true;
        }

        var start = ParseTime(reminder.ActiveStart, new TimeOnly(9, 0));
        var end = ParseTime(reminder.ActiveEnd, new TimeOnly(18, 0));
        if (start == end)
        {
            return true;
        }

        var current = TimeOnly.FromDateTime(time);
        return start < end
            ? current >= start && current < end
            : current >= start || current < end;
    }

    /// <summary>把候选触发时间对齐到工作时段内；落在时段外时推迟到下一个时段开始。</summary>
    public static DateTime AdjustToActiveHours(DateTime candidate, ReminderDefinition reminder)
    {
        if (IsWithinActiveHours(reminder, candidate))
        {
            return candidate;
        }

        var start = ParseTime(reminder.ActiveStart, new TimeOnly(9, 0));
        var end = ParseTime(reminder.ActiveEnd, new TimeOnly(18, 0));
        if (start == end)
        {
            return candidate;
        }

        var current = TimeOnly.FromDateTime(candidate);
        if (start < end)
        {
            // 同一天内：早于开始 → 当天开始；晚于结束 → 次日开始
            var target = current < start
                ? candidate.Date + start.ToTimeSpan()
                : candidate.Date.AddDays(1) + start.ToTimeSpan();
            return target;
        }

        // 跨夜时段（如 22:00–06:00）：空隙在 [end, start)
        return candidate.Date + start.ToTimeSpan();
    }

    private static TimeOnly ParseTime(string? text, TimeOnly fallback)
    {
        if (!string.IsNullOrWhiteSpace(text) &&
            TimeOnly.TryParse(text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        return fallback;
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
    }
}
