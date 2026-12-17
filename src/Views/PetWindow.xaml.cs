using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopPet.Services;
using DesktopPet.ViewModels;
using DesktopPet.Views.Controls;
using Forms = System.Windows.Forms;

namespace DesktopPet.Views;

public partial class PetWindow : Window
{
    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x20;
    private const long WsExToolWindow = 0x80;
    private const long WsExAppWindow = 0x40000;
    private const double DragThreshold = 5.0;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [ComImport]
    [Guid("56FDF344-FD6D-11D0-958A-006097C9A090")]
    private class TaskbarListCom
    {
    }

    [ComImport]
    [Guid("56FDF342-FD6D-11D0-958A-006097C9A090")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITaskbarList
    {
        void HrInit();

        void AddTab(IntPtr hwnd);

        void DeleteTab(IntPtr hwnd);

        void ActivateTab(IntPtr hwnd);

        void SetActiveAlt(IntPtr hwnd);
    }

    private readonly DispatcherTimer _hitTimer;
    private readonly ParticleSystem _particles = new();
    private readonly Stopwatch _particleClock = Stopwatch.StartNew();
    private PetViewModel? _viewModel;
    private SettingsViewModel? _settingsViewModel;
    private SettingsService? _settings;
    private WanderService? _wander;
    private IntPtr _hwnd;
    private double _lastParticleTick;
    private bool _particleLoopRunning;
    private bool _clickThrough;
    private bool _leftPressed;
    private bool _dragging;
    private Point _dragStartCursor;
    private double _dragStartLeft;
    private double _dragStartTop;
    private double _windowSizeApplied;
    private bool _positioned;
    private bool _handlingDrop;

    public bool IsContextMenuOpen => PetMenuPopup.IsOpen;

    /// <summary>锁定后桌宠窗口进入鼠标穿透状态，只能从托盘菜单或全局快捷键解除。</summary>
    public bool IsLocked { get; private set; }

    /// <summary>点击右键菜单「番茄钟…」时调用（由 App 打开独立番茄钟窗口）。</summary>
    public Action? PomodoroRequested { get; set; }

    public PetWindow()
    {
        InitializeComponent();

        SizeChanged += OnPetWindowSizeChanged;
        BubblePopup.PlacementTarget = PetImage;
        ParticleLayer.Attach(_particles);

        _hitTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(20),
        };
        _hitTimer.Tick += (_, _) => UpdateClickThrough();

        Loaded += (_, _) =>
        {
            HideFromTaskSwitcher();
            _hitTimer.Start();
            UpdateClickThrough();
        };
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            HideFromTaskSwitcher();
        };
        Closed += (_, _) =>
        {
            _hitTimer.Stop();
            StopParticles();
        };
        KeyDown += OnWindowKeyDown;
    }

    private void HideFromTaskSwitcher()
    {
        if (_hwnd == IntPtr.Zero)
        {
            return;
        }

        // 桌宠只作为工具窗口存在，不出现在 Win+Tab 任务视图和 Alt+Tab 中
        var style = GetWindowLongPtr(_hwnd, GwlExStyle).ToInt64();
        style |= WsExToolWindow;
        style &= ~WsExAppWindow;
        SetWindowLongPtr(_hwnd, GwlExStyle, new IntPtr(style));

        try
        {
            var taskbar = (ITaskbarList)new TaskbarListCom();
            taskbar.HrInit();
            taskbar.DeleteTab(_hwnd);
            Marshal.FinalReleaseComObject(taskbar);
        }
        catch
        {
            // 忽略任务栏清理失败
        }
    }

    public void Attach(
        PetViewModel viewModel,
        SettingsViewModel settingsViewModel,
        WanderService wander,
        ParticleAssetService particleAssets,
        SettingsService settings)
    {
        if (_viewModel != null)
        {
            _viewModel.ParticleRequested -= OnParticleRequested;
        }

        _viewModel = viewModel;
        _settingsViewModel = settingsViewModel;
        _settings = settings;
        _wander = wander;
        _viewModel.ParticleRequested += OnParticleRequested;
        _viewModel.CursorRelativeProvider = GetCursorRelativeToPet;
        ParticleLayer.AttachAssets(particleAssets);

        DataContext = _viewModel;
        PetMenuPopup.DataContext = _settingsViewModel;

        _windowSizeApplied = _viewModel.WindowSize;
        PositionInitially(_windowSizeApplied);
        _positioned = true;
    }

    private void OnParticleRequested(ParticleKind kind)
    {
        PlayParticles(kind);
    }

    /// <summary>在桌宠附近播放一组粒子（窗口隐藏、总开关关闭或该场景关闭时不播放）。</summary>
    public void PlayParticles(ParticleKind kind)
    {
        if (_viewModel == null || _settingsViewModel is { ParticlesEnabled: false })
        {
            return;
        }

        if (_settingsViewModel != null && !_settingsViewModel.IsParticleKindEnabled(kind))
        {
            return;
        }

        if (!IsVisible || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        var cx = ActualWidth / 2.0;
        var cy = ActualHeight / 2.0;
        var originY = cy - _viewModel.DisplayHeight * 0.18;
        var amount = _settingsViewModel?.ParticleAmount ?? 1.0;

        _particles.Burst(kind, cx, originY, amount);
        if (_particles.HasActive)
        {
            StartParticleLoop();
        }
    }

    private void StartParticleLoop()
    {
        if (_particleLoopRunning)
        {
            return;
        }

        _particleLoopRunning = true;
        _lastParticleTick = _particleClock.Elapsed.TotalSeconds;
        CompositionTarget.Rendering += OnParticleRendering;
    }

    private void OnParticleRendering(object? sender, EventArgs e)
    {
        var now = _particleClock.Elapsed.TotalSeconds;
        var dt = now - _lastParticleTick;
        _lastParticleTick = now;
        if (dt <= 0)
        {
            return;
        }

        if (dt > 0.05)
        {
            dt = 0.05;
        }

        if (!IsVisible)
        {
            // 窗口隐藏期间直接清空，避免重新显示时残留旧粒子
            _particles.Clear();
        }
        else
        {
            _particles.Update(dt);
        }

        ParticleLayer.InvalidateVisual();
        if (!_particles.HasActive)
        {
            StopParticleLoop();
        }
    }

    private void StopParticleLoop()
    {
        if (!_particleLoopRunning)
        {
            return;
        }

        _particleLoopRunning = false;
        CompositionTarget.Rendering -= OnParticleRendering;
        ParticleLayer.InvalidateVisual();
    }

    private void StopParticles()
    {
        _particles.Clear();
        StopParticleLoop();
    }

    private void PositionInitially(double size)
    {
        if (_settings != null && _settings.Current.RememberPosition &&
            _settings.Current.WindowLeft is double savedLeft &&
            _settings.Current.WindowTop is double savedTop &&
            IsOnVirtualScreen(savedLeft, savedTop, size))
        {
            Left = savedLeft;
            Top = savedTop;
            return;
        }

        PlaceDefaultPosition(size);
    }

    private static bool IsOnVirtualScreen(double left, double top, double size)
    {
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;
        var centerX = left + size / 2.0;
        var centerY = top + size / 2.0;
        return centerX >= virtualLeft + 24 && centerX <= virtualRight - 24 &&
               centerY >= virtualTop + 24 && centerY <= virtualBottom - 24;
    }

    private void PlaceDefaultPosition(double size)
    {
        var area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - size - 20);
        Top = Math.Max(area.Top, area.Bottom - size - 20);
    }

    /// <summary>记录当前窗口位置到设置（仅在开启「记住上次位置」时）。</summary>
    public void SaveWindowPosition()
    {
        if (_settings == null || !_settings.Current.RememberPosition)
        {
            return;
        }

        if (double.IsNaN(Left) || double.IsNaN(Top))
        {
            return;
        }

        var current = _settings.Current;
        if (current.WindowLeft is double oldLeft && current.WindowTop is double oldTop &&
            Math.Abs(oldLeft - Left) < 0.5 && Math.Abs(oldTop - Top) < 0.5)
        {
            return;
        }

        current.WindowLeft = Left;
        current.WindowTop = Top;
        _settings.ApplyChange();
    }

    public void ResetToDefaultPosition()
    {
        var size = _windowSizeApplied > 0 ? _windowSizeApplied : ActualWidth;
        PlaceDefaultPosition(size);
        SaveWindowPosition();
    }

    /// <summary>取当前桌宠窗口中心（虚拟屏幕 DIP 坐标），用于保存自选停靠区。</summary>
    public Point? GetPetCenterDip()
    {
        if (double.IsNaN(Left) || double.IsNaN(Top))
        {
            return null;
        }

        var width = _windowSizeApplied > 0 ? _windowSizeApplied : ActualWidth > 0 ? ActualWidth : Width;
        var height = _windowSizeApplied > 0 ? _windowSizeApplied : ActualHeight > 0 ? ActualHeight : Height;
        if (double.IsNaN(width) || double.IsNaN(height) || width <= 0 || height <= 0)
        {
            return null;
        }

        return new Point(Left + width / 2.0, Top + height / 2.0);
    }

    public void SetLocked(bool locked)
    {
        if (IsLocked == locked)
        {
            return;
        }

        IsLocked = locked;
        if (locked)
        {
            PetMenuPopup.IsOpen = false;
            if (_leftPressed || _dragging)
            {
                _leftPressed = false;
                _dragging = false;
                PetImage.Cursor = Cursors.Hand;
                if (PetImage.IsMouseCaptured)
                {
                    PetImage.ReleaseMouseCapture();
                }

                _viewModel?.SetDragging(false);
                _wander?.OnDragEnd();
                SaveWindowPosition();
            }

            _viewModel?.SetPointerOver(false);
        }

        UpdateClickThrough();
    }

    private void OnPetWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (!_positioned)
        {
            return;
        }

        var newSize = e.NewSize.Width;
        if (Math.Abs(newSize - _windowSizeApplied) < 1.0)
        {
            return;
        }

        // 以桌宠中心为基准缩放窗口，避免调整大小时形象位置跳动
        var delta = newSize - _windowSizeApplied;
        Left -= delta / 2.0;
        Top -= delta / 2.0;
        _windowSizeApplied = newSize;
        SaveWindowPosition();
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F1)
        {
            _settingsViewModel?.OpenSettingsCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnPetMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;

        if (IsLocked)
        {
            return;
        }

        if (PetMenuPopup.IsOpen)
        {
            PetMenuPopup.IsOpen = false;
            return;
        }

        if (_leftPressed || _dragging)
        {
            return;
        }

        _wander?.PauseFor(0.6);
        UpdatePomodoroMenuStatus();
        PetMenuPopup.PlacementTarget = PetImage;
        PetMenuPopup.IsOpen = true;
    }

    private void UpdatePomodoroMenuStatus()
    {
        var pomodoro = _settingsViewModel?.Pomodoro;
        PomodoroMenuStatus.Text = pomodoro == null || pomodoro.PhaseText == "未开始"
            ? ""
            : $"{pomodoro.PhaseText} {pomodoro.TimeText}";
    }

    private void OnPetMenuClosed(object? sender, EventArgs e)
    {
        _wander?.PauseFor(0.4);
    }

    private void OnMenuActionClick(object sender, RoutedEventArgs e)
    {
        // 等命令执行完再关闭菜单
        Dispatcher.BeginInvoke(new Action(() => PetMenuPopup.IsOpen = false), DispatcherPriority.Background);
    }

    private void OnFileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        if (_handlingDrop || _settingsViewModel == null)
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
        {
            return;
        }

        e.Handled = true;
        _handlingDrop = true;
        try
        {
            var imported = false;
            foreach (var file in files)
            {
                if (_settingsViewModel.ImportDroppedFile(file))
                {
                    imported = true;
                }
            }

            if (imported && _settingsViewModel?.ImportSuccessBubbleEnabled != false)
            {
                var text = string.IsNullOrWhiteSpace(_settingsViewModel?.ImportSuccessText)
                    ? "导入成功！"
                    : _settingsViewModel!.ImportSuccessText;
                _viewModel?.ShowBubble(text, Math.Clamp(_settingsViewModel?.BubbleSeconds ?? 2.6, 1.0, 8.0));
            }
        }
        finally
        {
            _handlingDrop = false;
        }
    }

    private void OnInteractMenuClick(object sender, RoutedEventArgs e)
    {
        _viewModel?.StartRandomReaction();
        PetMenuPopup.IsOpen = false;
    }

    private void OnPomodoroMenuClick(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        PomodoroRequested?.Invoke();
    }

    private void OnHideMenuClick(object sender, RoutedEventArgs e)
    {
        PetMenuPopup.IsOpen = false;
        _wander?.PauseFor(0.3);
        Hide();
    }

    private void OnPetMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (IsLocked || _settingsViewModel == null || PetMenuPopup.IsOpen)
        {
            return;
        }

        var delta = e.Delta > 0 ? 10 : -10;
        var next = Math.Clamp(Math.Round((_settingsViewModel.DisplayHeight + delta) / 10) * 10, 100, 400);
        if (Math.Abs(next - _settingsViewModel.DisplayHeight) > 0.01)
        {
            _settingsViewModel.DisplayHeight = next;
            _wander?.PauseFor(0.6);
        }

        e.Handled = true;
    }

    private void OnPetMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (IsLocked)
        {
            return;
        }

        if (PetMenuPopup.IsOpen)
        {
            PetMenuPopup.IsOpen = false;
            return;
        }

        _leftPressed = true;
        _dragging = false;
        _wander?.PauseFor(0.6);
        _dragStartCursor = GetCursorDip();
        _dragStartLeft = Left;
        _dragStartTop = Top;
        PetImage.CaptureMouse();
        e.Handled = true;
    }

    private void OnPetMouseMove(object sender, MouseEventArgs e)
    {
        if (!_leftPressed && !_dragging)
        {
            return;
        }

        if (e.LeftButton != MouseButtonState.Pressed)
        {
            FinishLeftPress();
            return;
        }

        var current = GetCursorDip();
        var dx = current.X - _dragStartCursor.X;
        var dy = current.Y - _dragStartCursor.Y;

        if (!_dragging)
        {
            if (dx * dx + dy * dy < DragThreshold * DragThreshold)
            {
                return;
            }

            _dragging = true;
            _viewModel?.CancelReaction();
            _viewModel?.SetDragging(true);
            _wander?.BeginDrag();
            PetImage.Cursor = Cursors.SizeAll;
        }

        var left = _dragStartLeft + dx;
        var top = _dragStartTop + dy;
        ClampToScreen(ref left, ref top);
        Left = left;
        Top = top;
        e.Handled = true;
    }

    /// <summary>松手结束拖动：停在原地并做落地回弹。</summary>
    private void EndDrag()
    {
        _viewModel?.SetDragging(false);
        _wander?.OnDragEnd();
        _viewModel?.TriggerImpact();
        SaveWindowPosition();
    }

    private void OnPetMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_leftPressed && !_dragging)
        {
            return;
        }

        var wasDragging = _dragging;
        _leftPressed = false;
        _dragging = false;
        PetImage.Cursor = Cursors.Hand;
        if (PetImage.IsMouseCaptured)
        {
            PetImage.ReleaseMouseCapture();
        }

        if (wasDragging)
        {
            EndDrag();
        }
        else
        {
            _viewModel?.StartRandomReaction();
        }

        e.Handled = true;
    }

    private void OnPetLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (!_leftPressed && !_dragging)
        {
            return;
        }

        FinishLeftPress();
    }

    private void FinishLeftPress()
    {
        var wasDragging = _dragging;
        _leftPressed = false;
        _dragging = false;
        PetImage.Cursor = Cursors.Hand;
        if (PetImage.IsMouseCaptured)
        {
            PetImage.ReleaseMouseCapture();
        }

        if (wasDragging)
        {
            EndDrag();
        }
    }

    private Point GetCursorDip()
    {
        var position = Forms.Cursor.Position;
        var dpi = VisualTreeHelper.GetDpi(this);
        return new Point(position.X / dpi.DpiScaleX, position.Y / dpi.DpiScaleY);
    }

    private Point GetCursorRelativeToPet()
    {
        var cursor = GetCursorDip();
        var centerX = Left + ActualWidth / 2.0;
        var centerY = Top + ActualHeight / 2.0;
        return new Point(cursor.X - centerX, cursor.Y - centerY);
    }

    private void ClampToScreen(ref double left, ref double top)
    {
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

        // 允许透明边缘稍微出屏，但保证宠物中心留在屏幕内
        var minLeft = virtualLeft - Width / 2 + 24;
        var maxLeft = virtualRight - Width / 2 - 24;
        var minTop = virtualTop - Height / 2 + 24;
        var maxTop = virtualBottom - Height / 2 - 24;

        left = Math.Clamp(left, minLeft, Math.Max(minLeft, maxLeft));
        top = Math.Clamp(top, minTop, Math.Max(minTop, maxTop));
    }

    private void UpdateClickThrough()
    {
        if (_hwnd == IntPtr.Zero || _viewModel == null)
        {
            return;
        }

        if (!IsVisible)
        {
            _viewModel.SetPointerOver(false);
            SetClickThrough(true);
            return;
        }

        if (IsLocked)
        {
            _viewModel.SetPointerOver(false);
            SetClickThrough(true);
            return;
        }

        if (_leftPressed || _dragging || PetMenuPopup.IsOpen)
        {
            _viewModel.SetPointerOver(false);
            if (_leftPressed || _dragging)
            {
                // 按住期间保持原地不动
                _wander?.PauseFor(0.6);
            }

            SetClickThrough(false);
            return;
        }

        var cursor = Forms.Cursor.Position;
        var local = PointFromScreen(new Point(cursor.X, cursor.Y));
        var overPet = false;

        if (local.X >= 0 && local.Y >= 0 && local.X <= ActualWidth && local.Y <= ActualHeight)
        {
            overPet = _viewModel.HitTest(local, ActualWidth, ActualHeight);
        }

        _viewModel.SetPointerOver(overPet);

        if (overPet)
        {
            // 光标停在宠物上时暂停漫游，方便点击和拖动
            _wander?.PauseFor(0.35);
        }

        SetClickThrough(!overPet);
    }

    private void SetClickThrough(bool value)
    {
        if (_hwnd == IntPtr.Zero || _clickThrough == value)
        {
            return;
        }

        _clickThrough = value;
        var style = GetWindowLongPtr(_hwnd, GwlExStyle).ToInt64();
        if (value)
        {
            style |= WsExTransparent;
        }
        else
        {
            style &= ~WsExTransparent;
        }

        SetWindowLongPtr(_hwnd, GwlExStyle, new IntPtr(style));
    }
}
