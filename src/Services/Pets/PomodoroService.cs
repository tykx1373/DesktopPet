using System.Windows.Threading;

namespace DesktopPet.Services;

public enum PomodoroPhase
{
    Idle,
    Focus,
    Break,
    LongBreak,
}

/// <summary>番茄钟状态机：Idle → Focus →（可选长休息）Break → Idle，支持暂停、跳过与重置。</summary>
public sealed class PomodoroService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private DateTime? _deadline;
    private int _lastShownSecond = -1;
    private int _completedFocusInCycle;

    public PomodoroPhase Phase { get; private set; } = PomodoroPhase.Idle;

    public bool IsPaused { get; private set; }

    public double RemainingSeconds { get; private set; }

    /// <summary>当前长休息周期内已自然完成的专注轮数。</summary>
    public int CompletedFocusInCycle => _completedFocusInCycle;

    public bool IsQuietFocus => Phase == PomodoroPhase.Focus && _settings.Current.Pomodoro.QuietWhileFocus;

    /// <summary>阶段、暂停状态或剩余时长重置时触发。</summary>
    public event Action? StateChanged;

    /// <summary>显示的剩余秒数变化时触发（约每秒一次）。</summary>
    public event Action? Tick;

    /// <summary>一个阶段自然结束时触发；触发时已完成自动切换（专注结束已进入休息或待机，休息结束已回到待机或下一轮专注）。</summary>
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

    /// <summary>专注中跳到普通休息（不弹完成提醒、不计轮数），休息中回到待机。</summary>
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

    /// <summary>重置当前阶段并清空本轮长休息计数。</summary>
    public void Reset()
    {
        _completedFocusInCycle = 0;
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
        return phase switch
        {
            PomodoroPhase.Focus => Math.Clamp(pomodoro.FocusMinutes, 5, 90),
            PomodoroPhase.LongBreak => Math.Clamp(pomodoro.LongBreakMinutes > 0 ? pomodoro.LongBreakMinutes : 15, 5, 45),
            _ => Math.Clamp(pomodoro.BreakMinutes, 1, 30),
        };
    }

    /// <summary>判断本轮专注结束后应进入长休息还是普通休息。</summary>
    public bool ShouldTakeLongBreak()
    {
        var pomodoro = _settings.Current.Pomodoro;
        if (!pomodoro.LongBreakEnabled)
        {
            return false;
        }

        var every = Math.Clamp(pomodoro.LongBreakEveryRounds <= 0 ? 4 : pomodoro.LongBreakEveryRounds, 2, 8);
        var nextCount = _completedFocusInCycle + 1;
        return nextCount > 0 && nextCount % every == 0;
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
            CompletePhase(finished);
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

    private void CompletePhase(PomodoroPhase finished)
    {
        var pomodoro = _settings.Current.Pomodoro;
        if (finished == PomodoroPhase.Focus)
        {
            _completedFocusInCycle++;
            if (pomodoro.AutoStartBreak)
            {
                Begin(ShouldTakeLongBreak() ? PomodoroPhase.LongBreak : PomodoroPhase.Break);
            }
            else
            {
                Stop();
            }

            return;
        }

        if (finished == PomodoroPhase.LongBreak)
        {
            _completedFocusInCycle = 0;
        }

        if (pomodoro.AutoStartNextFocus)
        {
            Begin(PomodoroPhase.Focus);
        }
        else
        {
            Stop();
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= (_, _) => OnTick();
    }
}
