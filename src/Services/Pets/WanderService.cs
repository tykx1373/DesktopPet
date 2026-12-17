using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed class WanderService
{
    private const double DockMargin = 8.0;
    private const double CustomDockWanderX = 36.0;
    private const double CustomDockWanderY = 26.0;
    private const double CustomDockTolerance = 52.0;

    private readonly Window _window;
    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();

    private double _lastTick;
    private double _pauseRemaining;
    private double _waitRemaining;
    private double _idleTime;
    private bool _hasTarget;
    private bool _isDocking;
    private Point _target;

    public bool IsMovingNow { get; private set; }

    public double Direction { get; private set; } = 1.0;

    /// <summary>当前是否贴近屏幕工作区边缘（供贴边动作判断）。</summary>
    public bool IsNearEdgeNow => IsNearEdge();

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
        _idleTime = 0;
        IsMovingNow = false;
    }

    public void BeginDrag()
    {
        _hasTarget = false;
        _isDocking = false;
        _idleTime = 0;
        _pauseRemaining = 3600;
        IsMovingNow = false;
    }

    public void ResumeAfterRest()
    {
        _pauseRemaining = 0;
        _hasTarget = false;
        _isDocking = false;
        _idleTime = 0;
        _waitRemaining = 1.2;
        IsMovingNow = false;
    }

    public void OnDragEnd()
    {
        // 松手后先在原地停留一会儿，避免刚放下就自己跑开
        _hasTarget = false;
        _isDocking = false;
        _idleTime = 0;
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
            _idleTime = 0;
            IsMovingNow = false;
            return;
        }

        if (AdditionalPause?.Invoke() ?? false)
        {
            _idleTime = 0;
            IsMovingNow = false;
            return;
        }

        if (_waitRemaining > 0)
        {
            _waitRemaining -= dt;
            IsMovingNow = false;
            return;
        }

        var dockEnabled = _settings.Current.AutoDockEnabled;
        if (!_hasTarget)
        {
            if (dockEnabled && !IsAtDockArea())
            {
                _idleTime += dt;
                var delay = Math.Clamp(_settings.Current.AutoDockDelaySeconds > 0 ? _settings.Current.AutoDockDelaySeconds : 10.0, 3.0, 120.0);
                if (_idleTime >= delay && TryGetDockTarget(nearest: true, out var dockTarget))
                {
                    _idleTime = 0;
                    _target = dockTarget;
                    _hasTarget = true;
                    _isDocking = true;
                }
            }
            else
            {
                _idleTime = 0;
            }
        }

        if (!_hasTarget)
        {
            if (!_settings.Current.WanderEnabled)
            {
                IsMovingNow = false;
                return;
            }

            PickTarget();
            _isDocking = false;
        }

        if (!_settings.Current.WanderEnabled && !_isDocking)
        {
            _hasTarget = false;
            IsMovingNow = false;
            return;
        }

        var curX = _window.Left;
        var curY = _window.Top;
        var dx = _target.X - curX;
        var dy = _target.Y - curY;
        var dist = Math.Sqrt(dx * dx + dy * dy);

        if (dist <= 2.0)
        {
            _hasTarget = false;
            _isDocking = false;
            _idleTime = 0;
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
        if (_settings.Current.AutoDockEnabled && TryGetDockTarget(nearest: false, out var dockTarget))
        {
            _target = dockTarget;
            _hasTarget = true;
            return;
        }

        var w = _window.Width;
        var h = _window.Height;
        var area = ScreenGeometry.GetWorkAreaDip(_window);
        var left = area.Left;
        var top = area.Top;
        var right = area.Right;
        var bottom = area.Bottom;

        var curX = _window.Left;
        var curY = _window.Top;
        var tx = curX + (_random.NextDouble() * 2 - 1) * 320;
        var ty = curY + (_random.NextDouble() * 2 - 1) * 240;

        // 让宠物中心留在当前显示器工作区内，允许窗口透明边缘出屏
        tx = Math.Clamp(tx, left - w / 2, right - w / 2);
        ty = Math.Clamp(ty, top - h / 2, bottom - h / 2);

        _target = new Point(tx, ty);
        _hasTarget = true;
    }

    private Point PickEdgeTarget(bool nearest)
    {
        var w = _window.Width;
        var h = _window.Height;
        var area = ScreenGeometry.GetWorkAreaDip(_window);
        var left = area.Left;
        var top = area.Top;
        var right = area.Right;
        var bottom = area.Bottom;
        var petHalf = _settings.Current.DisplayHeight / 2.0;

        var minCenterX = left + petHalf + DockMargin;
        var maxCenterX = right - petHalf - DockMargin;
        var minCenterY = top + petHalf + DockMargin;
        var maxCenterY = bottom - petHalf - DockMargin;
        if (maxCenterX < minCenterX)
        {
            minCenterX = maxCenterX = (left + right) / 2.0;
        }

        if (maxCenterY < minCenterY)
        {
            minCenterY = maxCenterY = (top + bottom) / 2.0;
        }

        var curCenterX = _window.Left + w / 2.0;
        var curCenterY = _window.Top + h / 2.0;
        var dLeft = Math.Abs(curCenterX - minCenterX);
        var dRight = Math.Abs(curCenterX - maxCenterX);
        var dTop = Math.Abs(curCenterY - minCenterY);
        var dBottom = Math.Abs(curCenterY - maxCenterY);
        var min = Math.Min(Math.Min(dLeft, dRight), Math.Min(dTop, dBottom));
        double centerX;
        double centerY;

        // 固定在最靠近的这条边上，非停靠时只沿当前边小范围移动，避免横穿屏幕中间
        if (min == dLeft)
        {
            centerX = minCenterX;
            centerY = nearest
                ? Math.Clamp(curCenterY, minCenterY, maxCenterY)
                : Math.Clamp(curCenterY + (_random.NextDouble() * 2 - 1) * 260.0, minCenterY, maxCenterY);
        }
        else if (min == dRight)
        {
            centerX = maxCenterX;
            centerY = nearest
                ? Math.Clamp(curCenterY, minCenterY, maxCenterY)
                : Math.Clamp(curCenterY + (_random.NextDouble() * 2 - 1) * 260.0, minCenterY, maxCenterY);
        }
        else if (min == dTop)
        {
            centerY = minCenterY;
            centerX = nearest
                ? Math.Clamp(curCenterX, minCenterX, maxCenterX)
                : Math.Clamp(curCenterX + (_random.NextDouble() * 2 - 1) * 320.0, minCenterX, maxCenterX);
        }
        else
        {
            centerY = maxCenterY;
            centerX = nearest
                ? Math.Clamp(curCenterX, minCenterX, maxCenterX)
                : Math.Clamp(curCenterX + (_random.NextDouble() * 2 - 1) * 320.0, minCenterX, maxCenterX);
        }

        return new Point(centerX - w / 2.0, centerY - h / 2.0);
    }

    private bool IsNearEdge()
    {
        var w = _window.Width;
        var h = _window.Height;
        var area = ScreenGeometry.GetWorkAreaDip(_window);
        var petHalf = _settings.Current.DisplayHeight / 2.0;
        var tolerance = 48.0;
        var curCenterX = _window.Left + w / 2.0;
        var curCenterY = _window.Top + h / 2.0;

        return curCenterX <= area.Left + petHalf + DockMargin + tolerance
            || curCenterX >= area.Right - petHalf - DockMargin - tolerance
            || curCenterY <= area.Top + petHalf + DockMargin + tolerance
            || curCenterY >= area.Bottom - petHalf - DockMargin - tolerance;
    }

    /// <summary>当前是否位于选定的停靠位置（贴边模式判断边缘，自选模式判断停靠区）。</summary>
    private bool IsAtDockArea()
    {
        if (_settings.Current.DockMode == DockMode.Custom)
        {
            // 自选停靠区未设置或已失效（如更换显示器）时不强制归位
            if (!TryGetCustomDockCenter(out var dockX, out var dockY))
            {
                return true;
            }

            var curCenterX = _window.Left + _window.Width / 2.0;
            var curCenterY = _window.Top + _window.Height / 2.0;
            return Math.Abs(curCenterX - dockX) <= CustomDockTolerance &&
                   Math.Abs(curCenterY - dockY) <= CustomDockTolerance;
        }

        return IsNearEdge();
    }

    private bool TryGetCustomDockCenter(out double centerX, out double centerY)
    {
        centerX = 0;
        centerY = 0;
        if (_settings.Current.DockMode != DockMode.Custom)
        {
            return false;
        }

        if (_settings.Current.DockAreaX is not double x || _settings.Current.DockAreaY is not double y ||
            double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y))
        {
            return false;
        }

        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vRight = vLeft + SystemParameters.VirtualScreenWidth;
        var vBottom = vTop + SystemParameters.VirtualScreenHeight;
        if (x < vLeft + 24 || x > vRight - 24 || y < vTop + 24 || y > vBottom - 24)
        {
            return false;
        }

        centerX = x;
        centerY = y;
        return true;
    }

    /// <summary>按当前归位模式取目标位置；自选模式未设置有效停靠区时返回 false（回退为原地自由活动）。</summary>
    private bool TryGetDockTarget(bool nearest, out Point target)
    {
        if (_settings.Current.DockMode == DockMode.Custom)
        {
            target = default;
            if (!TryGetCustomDockCenter(out var dockX, out var dockY))
            {
                return false;
            }

            var targetCenterX = dockX;
            var targetCenterY = dockY;
            if (!nearest)
            {
                targetCenterX += (_random.NextDouble() * 2 - 1) * CustomDockWanderX;
                targetCenterY += (_random.NextDouble() * 2 - 1) * CustomDockWanderY;
            }

            var petHalf = _settings.Current.DisplayHeight / 2.0 + DockMargin;
            var vLeft = SystemParameters.VirtualScreenLeft;
            var vTop = SystemParameters.VirtualScreenTop;
            var vRight = vLeft + SystemParameters.VirtualScreenWidth;
            var vBottom = vTop + SystemParameters.VirtualScreenHeight;
            var minX = vLeft + petHalf;
            var maxX = Math.Max(minX, vRight - petHalf);
            var minY = vTop + petHalf;
            var maxY = Math.Max(minY, vBottom - petHalf);
            targetCenterX = Math.Clamp(targetCenterX, minX, maxX);
            targetCenterY = Math.Clamp(targetCenterY, minY, maxY);

            target = new Point(
                targetCenterX - _window.Width / 2.0,
                targetCenterY - _window.Height / 2.0);
            return true;
        }

        target = PickEdgeTarget(nearest);
        return true;
    }

}
