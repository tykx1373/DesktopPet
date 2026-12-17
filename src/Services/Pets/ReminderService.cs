using System.Globalization;
using System.Windows.Threading;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>按设置中的提醒列表调度：支持间隔重复与每日定时，基于真实时钟以正确处理休眠唤醒。</summary>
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

    public event Action<ReminderDefinition>? ReminderDue;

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

        foreach (var reminder in reminders)
        {
            if (!reminder.Enabled)
            {
                _schedules.Remove(reminder.Id);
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

            // 先安排下一次再触发，避免回调期间修改设置造成重复触发
            schedule.NextDue = reminder.Type == ReminderType.Daily
                ? ComputeNextDaily(now, ParseTime(reminder.TimeText))
                : now.AddMinutes(Math.Clamp(reminder.IntervalMinutes, 1, 240));
            ReminderDue?.Invoke(reminder);
        }
    }

    private static string BuildSignature(ReminderDefinition reminder)
    {
        return reminder.Type == ReminderType.Daily
            ? $"D|{reminder.TimeText}"
            : $"I|{reminder.IntervalMinutes:F2}";
    }

    private static DateTime ComputeNextDue(ReminderDefinition reminder, DateTime now)
    {
        if (reminder.Type == ReminderType.Daily)
        {
            return ComputeNextDaily(now, ParseTime(reminder.TimeText));
        }

        return now.AddMinutes(Math.Clamp(reminder.IntervalMinutes, 1, 240));
    }

    private static DateTime ComputeNextDaily(DateTime now, TimeOnly time)
    {
        var today = now.Date + time.ToTimeSpan();
        return today > now ? today : today.AddDays(1);
    }

    private static TimeOnly ParseTime(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text) &&
            TimeOnly.TryParse(text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        return new TimeOnly(9, 0);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTimerTick;
    }
}
