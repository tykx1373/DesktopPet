using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace DesktopPet.Services;

/// <summary>检测前台是否有其他应用全屏，用于自动隐藏 / 恢复桌宠。</summary>
public sealed class FullscreenWatcherService : IDisposable
{
    private const int GwlStyle = -16;
    private const long WsCaption = 0x00C00000;
    private const uint MonitorDefaultToNearest = 2;
    private const uint EventSystemForeground = 0x0003;
    private const uint EventObjectLocationChange = 0x800B;
    private const int ObjidWindow = 0;
    private const int ChildIdSelf = 0;
    private const uint WineventOutofcontext = 0x0000;

    private delegate void WinEventDelegate(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow",
    };

    private readonly SettingsService _settings;
    private readonly DispatcherTimer _timer;
    private readonly Dispatcher _dispatcher;
    private readonly WinEventDelegate _winEventDelegate;
    private readonly uint _ownProcessId = (uint)Environment.ProcessId;
    private IntPtr _foregroundHook;
    private IntPtr _locationHook;
    private bool _checkScheduled;
    private bool _disposed;

    public bool IsFullscreen { get; private set; }

    public event Action<bool>? FullscreenChanged;

    public FullscreenWatcherService(SettingsService settings)
    {
        _settings = settings;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _winEventDelegate = OnWinEvent;

        // 监听前台窗口切换与前台窗口位置/大小变化，全屏切换时立即响应；定时器仅作为兜底
        _foregroundHook = SetWinEventHook(EventSystemForeground, EventSystemForeground, IntPtr.Zero, _winEventDelegate, 0, 0, WineventOutofcontext);
        _locationHook = SetWinEventHook(EventObjectLocationChange, EventObjectLocationChange, IntPtr.Zero, _winEventDelegate, 0, 0, WineventOutofcontext);

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000),
        };
        _timer.Tick += (_, _) => CheckState();
        _timer.Start();
    }

    public void Refresh()
    {
        CheckState();
    }

    private void OnWinEvent(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (_disposed)
        {
            return;
        }

        if (eventType == EventObjectLocationChange)
        {
            if (idObject != ObjidWindow || idChild != ChildIdSelf || hwnd != GetForegroundWindow())
            {
                return;
            }
        }

        ScheduleCheck();
    }

    private void ScheduleCheck()
    {
        if (_disposed || _checkScheduled)
        {
            return;
        }

        _checkScheduled = true;
        _dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            _checkScheduled = false;
            if (!_disposed)
            {
                CheckState();
            }
        }));
    }

    private void CheckState()
    {
        if (_disposed)
        {
            return;
        }

        var fullscreen = _settings.Current.HideOnFullscreenEnabled && DetectForegroundFullscreen();
        if (fullscreen == IsFullscreen)
        {
            return;
        }

        IsFullscreen = fullscreen;
        FullscreenChanged?.Invoke(fullscreen);
    }

    private bool DetectForegroundFullscreen()
    {
        try
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero || hwnd == GetShellWindow())
            {
                return false;
            }

            if (!IsWindowVisible(hwnd) || IsIconic(hwnd))
            {
                return false;
            }

            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == _ownProcessId)
            {
                return false;
            }

            var className = new StringBuilder(128);
            GetClassName(hwnd, className, className.Capacity);
            if (IgnoredClasses.Contains(className.ToString()))
            {
                return false;
            }

            var style = GetWindowLongPtr(hwnd, GwlStyle).ToInt64();
            if (IsZoomed(hwnd) && (style & WsCaption) == WsCaption)
            {
                // 普通最大化窗口不算全屏（保留任务栏或窗口边框）
                return false;
            }

            if (!GetWindowRect(hwnd, out var windowRect))
            {
                return false;
            }

            var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero)
            {
                return false;
            }

            var info = new MonitorInfo
            {
                Size = Marshal.SizeOf<MonitorInfo>(),
            };
            if (!GetMonitorInfo(monitor, ref info))
            {
                return false;
            }

            var monitorRect = info.Monitor;
            const int tolerance = 2;
            return Math.Abs(windowRect.Left - monitorRect.Left) <= tolerance
                && Math.Abs(windowRect.Top - monitorRect.Top) <= tolerance
                && Math.Abs(windowRect.Right - monitorRect.Right) <= tolerance
                && Math.Abs(windowRect.Bottom - monitorRect.Bottom) <= tolerance;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        if (_foregroundHook != IntPtr.Zero)
        {
            UnhookWinEvent(_foregroundHook);
            _foregroundHook = IntPtr.Zero;
        }

        if (_locationHook != IntPtr.Zero)
        {
            UnhookWinEvent(_locationHook);
            _locationHook = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public RECT Monitor;
        public RECT Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder buffer, int maxCount);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWinEventHook(
        uint eventMin,
        uint eventMax,
        IntPtr hmodWinEventProc,
        WinEventDelegate eventProc,
        uint idProcess,
        uint idThread,
        uint flags);

    [DllImport("user32.dll")]
    private static extern bool UnhookWinEvent(IntPtr hWinEventHook);
}
