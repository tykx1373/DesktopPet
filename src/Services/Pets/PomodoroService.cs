using System.Windows.Threading;

namespace DesktopPet.Services;

public enum PomodoroPhase
{
    Idle,
    Focus,
    Break,
}

/// <summary>番茄钟状态机：Idle → Focus →（自动）Break → Idle，支持暂停、跳过与重置。</summary>
public sealed class PomodoroService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private DateTime? _deadline;
    private int _lastShownSecond = -1;

    public PomodoroPhase Phase { get; private set; } = PomodoroPhase.Idle;

    public bool IsPaused { get; private set; }

    public double RemainingSeconds { get; private set; }

    public bool IsQuietFocus => Phase == PomodoroPhase.Focus && _settings.Current.Pomodoro.QuietWhileFocus;

    /// <summary>阶段、暂停状态或剩余时长重置时触发。</summary>
    public event Action? StateChanged;

    /// <summary>显示的剩余秒数变化时触发（约每秒一次）。</summary>
    public event Action? Tick;

    /// <summary>一个阶段自然结束时触发；触发时已完成自动切换（专注结束已进入休息，休息结束已回到待机）。</summary>
    public event Action<PomodoroPhase>? PhaseCompleted;

    public PomodoroService(SettingsService settings)
    {
        _settings = settings;
        _timer = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(200),
        };
        _timer.Tick += (_, _) => OnTick();
    }

    public void Start()
    {
        if (Phase == PomodoroPhase.Idle)
        {
            Begin(PomodoroPhase.Focus);
            return;
        }

        if (IsPaused)
        {
            Resume();
        }
    }

    public void Pause()
    {
        if (Phase == PomodoroPhase.Idle || IsPaused)
        {
            return;
        }

        if (_deadline is { } deadline)
        {
            RemainingSeconds = Math.Max(0, (deadline - DateTime.Now).TotalSeconds);
        }

        IsPaused = true;
        _deadline = null;
        _timer.Stop();
        StateChanged?.Invoke();
    }

    public void Resume()
    {
        if (Phase == PomodoroPhase.Idle || !IsPaused)
        {
            return;
        }

        IsPaused = false;
        _deadline = DateTime.Now.AddSeconds(Math.Max(1.0, RemainingSeconds));
        _timer.Start();
        StateChanged?.Invoke();
    }

    /// <summary>专注中跳到休息（不弹完成提醒），休息中回到待机。</summary>
    public void Skip()
    {
        if (Phase == PomodoroPhase.Idle)
        {
            return;
        }

        if (Phase == PomodoroPhase.Focus)
        {
            Begin(PomodoroPhase.Break);
        }
        else
        {
            Stop();
        }
    }

    public void Reset()
    {
        Stop();
    }

    private void Begin(PomodoroPhase phase)
    {
        Phase = phase;
        IsPaused = false;
        RemainingSeconds = DurationMinutes(phase) * 60.0;
        _deadline = DateTime.Now.AddSeconds(RemainingSeconds);
        _lastShownSecond = -1;
        _timer.Start();
        StateChanged?.Invoke();
        Tick?.Invoke();
    }

    private void Stop()
    {
        _timer.Stop();
        _deadline = null;
        Phase = PomodoroPhase.Idle;
        IsPaused = false;
        RemainingSeconds = 0;
        _lastShownSecond = -1;
        StateChanged?.Invoke();
    }

    private double DurationMinutes(PomodoroPhase phase)
    {
        var pomodoro = _settings.Current.Pomodoro;
        return phase == PomodoroPhase.Focus
            ? Math.Clamp(pomodoro.FocusMinutes, 5, 90)
            : Math.Clamp(pomodoro.BreakMinutes, 1, 30);
    }

    private void OnTick()
    {
        if (Phase == PomodoroPhase.Idle || IsPaused || _deadline is not { } deadline)
        {
            return;
        }

        var remaining = (deadline - DateTime.Now).TotalSeconds;
        if (remaining <= 0)
        {
            var finished = Phase;
            if (finished == PomodoroPhase.Focus)
            {
                Begin(PomodoroPhase.Break);
            }
            else
            {
                Stop();
            }

            PhaseCompleted?.Invoke(finished);
            return;
        }

        RemainingSeconds = remaining;
        var shown = (int)Math.Ceiling(remaining);
        if (shown != _lastShownSecond)
        {
            _lastShownSecond = shown;
            Tick?.Invoke();
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= (_, _) => OnTick();
    }
}
