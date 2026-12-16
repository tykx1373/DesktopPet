using System.Windows.Threading;

namespace DesktopPet.Services;

/// <summary>按设定间隔触发喝水 / 久坐提醒。</summary>
public sealed class ReminderService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private double _waterElapsed;
    private double _sitElapsed;
    private double _waterIntervalSnapshot;
    private double _sitIntervalSnapshot;

    public event Action<string>? ReminderDue;

    public ReminderService(SettingsService settings)
    {
        _settings = settings;
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var current = _settings.Current;
        Tick(ref _waterElapsed, ref _waterIntervalSnapshot, current.WaterReminderEnabled, current.WaterIntervalMinutes, "该喝水啦，补充点水分吧！");
        Tick(ref _sitElapsed, ref _sitIntervalSnapshot, current.SitReminderEnabled, current.SitIntervalMinutes, "坐太久啦，起来活动一下吧！");
    }

    private void Tick(ref double elapsed, ref double snapshot, bool enabled, double intervalMinutes, string message)
    {
        if (!enabled)
        {
            elapsed = 0;
            snapshot = intervalMinutes;
            return;
        }

        var interval = Math.Clamp(intervalMinutes, 5, 240);
        if (Math.Abs(interval - snapshot) > 0.01)
        {
            elapsed = 0;
            snapshot = interval;
        }

        elapsed += 1;
        if (elapsed >= interval * 60)
        {
            elapsed = 0;
            ReminderDue?.Invoke(message);
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
    }
}
