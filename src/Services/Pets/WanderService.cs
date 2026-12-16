using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace DesktopPet.Services;

public sealed class WanderService
{
    private readonly Window _window;
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();

    private double _lastTick;
    private double _pauseRemaining;
    private double _waitRemaining;
    private bool _hasTarget;
    private Point _target;

    public bool IsMovingNow { get; private set; }

    public double Direction { get; private set; } = 1.0;

    public Func<bool>? AdditionalPause { get; set; }

    public WanderService(Window window, SettingsService settings)
    {
        _window = window;
        _settings = settings;

        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16),
        };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public void PauseFor(double seconds)
    {
        _pauseRemaining = Math.Max(_pauseRemaining, seconds);
        IsMovingNow = false;
    }

    public void BeginDrag()
    {
        _hasTarget = false;
        _pauseRemaining = 3600;
        IsMovingNow = false;
    }

    public void ResumeAfterRest()
    {
        _pauseRemaining = 0;
        _hasTarget = false;
        _waitRemaining = 1.2;
        IsMovingNow = false;
    }

    public void OnDragEnd()
    {
        // 松手后先在原地停留一会儿，避免刚放下就自己跑开
        _hasTarget = false;
        _pauseRemaining = 0;
        _waitRemaining = 10.0;
        IsMovingNow = false;
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var dt = now - _lastTick;
        _lastTick = now;
        if (dt <= 0)
        {
            return;
        }

        if (dt > 0.1)
        {
            dt = 0.1;
        }

        if (_pauseRemaining > 0)
        {
            _pauseRemaining -= dt;
            IsMovingNow = false;
            return;
        }

        if (!_settings.Current.WanderEnabled || (AdditionalPause?.Invoke() ?? false))
        {
            IsMovingNow = false;
            return;
        }

        if (_waitRemaining > 0)
        {
            _waitRemaining -= dt;
            IsMovingNow = false;
            return;
        }

        if (!_hasTarget)
        {
            PickTarget();
        }

        var curX = _window.Left;
        var curY = _window.Top;
        var dx = _target.X - curX;
        var dy = _target.Y - curY;
        var dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist <= 2.0)
        {
            _hasTarget = false;
            _waitRemaining = _random.NextDouble() * 4.0 + 2.0;
            IsMovingNow = false;
            return;
        }

        if (Math.Abs(dx) > 0.5)
        {
            Direction = Math.Sign(dx);
        }

        var step = Math.Min(_settings.Current.WanderSpeed * dt, dist);
        _window.Left = curX + dx / dist * step;
        _window.Top = curY + dy / dist * step;
        IsMovingNow = true;
    }

    private void PickTarget()
    {
        var w = _window.Width;
        var h = _window.Height;
        var left = SystemParameters.VirtualScreenLeft;
        var top = SystemParameters.VirtualScreenTop;
        var right = left + SystemParameters.VirtualScreenWidth;
        var bottom = top + SystemParameters.VirtualScreenHeight;

        var curX = _window.Left;
        var curY = _window.Top;
        var tx = curX + (_random.NextDouble() * 2 - 1) * 320;
        var ty = curY + (_random.NextDouble() * 2 - 1) * 240;

        // 让宠物中心留在屏幕内，允许窗口透明边缘出屏
        tx = Math.Clamp(tx, left - w / 2, right - w / 2);
        ty = Math.Clamp(ty, top - h / 2, bottom - h / 2);

        _target = new Point(tx, ty);
        _hasTarget = true;
    }
}
