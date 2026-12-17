using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopPet.Core;
using DesktopPet.Models;
using DesktopPet.Services;
using DesktopPet.ViewModels;
using DesktopPet.Views;
using Wpf.Ui.Appearance;

namespace DesktopPet;

public partial class App : Application
{
    private SingleInstanceService? _singleInstance;
    private SettingsService? _settings;
    private SpriteLibrary? _library;
    private SoundService? _sound;
    private AutoStartService? _autoStart;
    private WanderService? _wander;
    private PetViewModel? _petViewModel;
    private SettingsViewModel? _settingsViewModel;
    private ReminderService? _reminder;
    private PomodoroService? _pomodoro;
    private StatsService? _stats;
    private HotkeyService? _hotkeys;
    private ParticleAssetService? _particleAssets;
    private FullscreenWatcherService? _fullscreenWatcher;
    private bool _hiddenByFullscreen;
    private bool _petLocked;
    private bool? _gpuAccelerationApplied;
    private TrayIconService? _tray;
    private PetWindow? _petWindow;
    private SettingsWindow? _settingsWindow;
    private PomodoroWindow? _pomodoroWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var paths = new AppPaths();
        LogService.Initialize(paths);
        RegisterGlobalExceptionHandlers();

        LogService.Info($"启动参数：{string.Join(' ', e.Args)}");

        if (e.Args.Contains("--clear-autostart"))
        {
            new AutoStartService().SetEnabled(false);
            LogService.Info("已清除开机自启项");
            Shutdown();
            return;
        }

        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.IsFirstInstance)
        {
            // 已有实例在运行：唤醒它并打开设置窗口，本次启动直接退出
            LogService.Info("检测到已有实例，转发激活请求后退出");
            _singleInstance.NotifyExistingInstance();
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        _singleInstance.ActivationRequested += OnActivationRequested;

        ApplicationThemeManager.Apply(ApplicationTheme.Dark);

        _settings = new SettingsService(paths);
        _settings.Load();
        _settings.Changed += ApplyGpuAcceleration;
        ApplyGpuAcceleration();
        _autoStart = new AutoStartService();

        var customAssets = new CustomAssetService(_settings);
        var packService = new PackService(_settings);
        var advancedPackBuilder = new AdvancedPackBuilder(_settings, customAssets);
        var backupService = new BackupService(_settings);
        var builtInAssets = new BuiltInAssetService(_settings.Paths);
        _library = new SpriteLibrary(customAssets, packService, builtInAssets);
        var libraryManager = new PetLibraryManager(_settings, _library, customAssets, packService);
        libraryManager.Initialize();
        LogService.Info($"初始化完成：形象 {_library.Pets.Count} 个，素材包 {libraryManager.LoadPacks().Count} 个，当前形象={_settings.Current.SelectedPetId}");

        _petWindow = new PetWindow();
        _wander = new WanderService(_petWindow, _settings);
        _sound = new SoundService(_settings);
        _stats = new StatsService(_settings);
        _reminder = new ReminderService(_settings);
        _reminder.ReminderDue += OnReminderDue;
        _petViewModel = new PetViewModel(_library, _settings, _wander, _sound);
        _pomodoro = new PomodoroService(_settings);
        _particleAssets = new ParticleAssetService(_settings);
        var exportService = new AssetExportService(_settings);
        var checkService = new AssetCheckService(_settings);
        _hotkeys = new HotkeyService(_settings)
        {
            TogglePet = TogglePetVisibility,
            NextPet = RotateToNextPet,
            PomodoroToggle = TogglePomodoroFromHotkey,
            MuteReminders = ToggleMuteReminders,
            ToggleLock = () => SetPetLocked(!_petLocked),
        };
        _settingsViewModel = new SettingsViewModel(
            _settings,
            _autoStart,
            libraryManager,
            new ShellService(),
            new FileDialogService(),
            new UpdateService(),
            advancedPackBuilder,
            backupService,
            _pomodoro,
            _particleAssets,
            _sound,
            _stats,
            _reminder,
            exportService,
            checkService,
            ShowSettingsWindow,
            ExitApplication,
            EnsurePetVisibility,
            OnPreviewReminder,
            () => _petWindow?.ResetToDefaultPosition(),
            () => _hotkeys?.ApplyBindings() ?? Array.Empty<string>(),
            () => _petWindow?.GetPetCenterDip());
        _settingsWindow = new SettingsWindow(_settingsViewModel);
        _pomodoroWindow = new PomodoroWindow(_settingsViewModel.Pomodoro);
        _petWindow.PomodoroRequested = ShowPomodoroWindow;
        _petWindow.Attach(_petViewModel, _settingsViewModel, _wander, _particleAssets, _settings);
        _petViewModel.VisibilityGuard = () => _petWindow.IsVisible;
        _petViewModel.AutoInteractGuard = () =>
            _petWindow.IsVisible &&
            !(_settingsWindow?.IsVisible ?? false) &&
            !_petWindow.IsContextMenuOpen &&
            !(_pomodoro?.IsQuietFocus ?? false);
        _petViewModel.NextPetRequested = RotateToNextPet;

        _pomodoro.PhaseCompleted += OnPomodoroPhaseCompleted;

        _fullscreenWatcher = new FullscreenWatcherService(_settings);
        _fullscreenWatcher.FullscreenChanged += OnFullscreenChanged;

        _wander.AdditionalPause = () =>
            !_petWindow.IsVisible ||
            (_settingsWindow?.IsVisible ?? false) ||
            (_petWindow?.IsContextMenuOpen ?? false) ||
            (_pomodoro?.IsQuietFocus ?? false);

        if (_library.Pets.Count > 0)
        {
            _petWindow.Show();
        }

        _hotkeys?.Attach(_petWindow);
        _fullscreenWatcher?.Refresh();

        _tray = new TrayIconService(
            _settingsViewModel,
            _autoStart,
            TogglePetVisibility,
            InteractWithPet,
            ShowSettingsWindow,
            ShowPomodoroWindow,
            () => SetPetLocked(!_petLocked),
            ExitApplication);

        if (e.Args.Contains("--settings") || _library.Pets.Count == 0)
        {
            ShowSettingsWindow();
        }

        if (e.Args.Contains("--pomodoro"))
        {
            ShowPomodoroWindow();
        }
    }

    private bool DeliverNotice(
        string title,
        string message,
        ReminderStyle style,
        bool playSound,
        SoundSlot slot,
        Action? onClick)
    {
        if (_hiddenByFullscreen || (_fullscreenWatcher?.IsFullscreen ?? false))
        {
            LogService.Info($"全屏自动隐藏期间跳过通知：{title}");
            return false;
        }

        if (_petWindow?.IsVisible == true)
        {
            _petViewModel?.NotifyReminder(message, style, playSound, slot);
            return true;
        }

        if (_settings?.Current.TrayNotifyWhenHidden ?? true)
        {
            _tray?.ShowBalloon(title, message, onClick);
            if (playSound)
            {
                _sound?.PlaySlot(slot);
            }

            LogService.Info($"桌宠隐藏，已改用托盘气泡通知：{title}");
            return true;
        }

        LogService.Info($"桌宠已隐藏且关闭托盘气泡通知，跳过：{title}");
        return false;
    }

    private void ShowPetFromTrayNotification()
    {
        if (_petWindow == null || _library == null || _library.Pets.Count == 0)
        {
            return;
        }

        if (_hiddenByFullscreen || (_fullscreenWatcher?.IsFullscreen ?? false))
        {
            return;
        }

        _hiddenByFullscreen = false;
        if (!_petWindow.IsVisible)
        {
            _petWindow.Show();
            _petWindow.Topmost = true;
        }

        _wander?.PauseFor(0.4);
    }

    private void OnReminderDue(ReminderDefinition reminder, ReminderTriggerInfo info)
    {
        if (info.Suppressed)
        {
            LogService.Info($"提醒已跳过（静音/免打扰时段）：{reminder.Name}（{reminder.Message}）");
            return;
        }

        LogService.Info(info.IsSnooze
            ? $"稍后提醒触发：{reminder.Name}（{reminder.Message}）"
            : $"触发提醒：{reminder.Name}（{reminder.Message}）");
        var delivered = DeliverNotice(
            $"桌面宠物 · {reminder.Name}",
            reminder.Message,
            reminder.Style,
            reminder.Sound,
            SoundSlot.Reminder,
            ShowPetFromTrayNotification);
        if (!delivered)
        {
            return;
        }

        _stats?.RecordReminder(reminder);
    }

    private void OnPreviewReminder(ReminderDefinition reminder)
    {
        LogService.Info($"测试提醒：{reminder.Name}（{reminder.Message}）");
        _petViewModel?.NotifyReminder(reminder.Message, reminder.Style, reminder.Sound, SoundSlot.Reminder);
    }

    /// <summary>按设置允许或禁用 GPU 加速；可在运行中即时切换（Default 使用硬件合成，关闭时强制 SoftwareOnly）。</summary>
    private void ApplyGpuAcceleration()
    {
        if (_settings == null)
        {
            return;
        }

        var enabled = _settings.Current.GpuAccelerationEnabled;
        if (_gpuAccelerationApplied == enabled)
        {
            return;
        }

        _gpuAccelerationApplied = enabled;
        if (enabled)
        {
            RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.Default;
            var renderTier = RenderCapability.Tier >> 16;
            LogService.Info(renderTier > 0
                ? $"图形渲染：WPF 硬件加速已启用（Tier {renderTier}）"
                : "图形渲染：当前环境未检测到可用硬件加速，WPF 将回退软件合成");
        }
        else
        {
            RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
            LogService.Info("图形渲染：已关闭 GPU 加速，强制软件渲染");
        }
    }

    private void TogglePomodoroFromHotkey()
    {
        if (_pomodoro == null)
        {
            return;
        }

        if (_pomodoro.Phase == PomodoroPhase.Idle)
        {
            _pomodoro.Start();
        }
        else if (_pomodoro.IsPaused)
        {
            _pomodoro.Resume();
        }
        else
        {
            _pomodoro.Pause();
        }
    }

    private void ToggleMuteReminders()
    {
        if (_settingsViewModel == null)
        {
            return;
        }

        _settingsViewModel.RemindersMuted = !_settingsViewModel.RemindersMuted;
        LogService.Info(_settingsViewModel.RemindersMuted ? "已开启提醒全局静音" : "已关闭提醒全局静音");
    }

    private void SetPetLocked(bool locked)
    {
        _petLocked = locked;
        _petWindow?.SetLocked(locked);
        if (_settingsViewModel != null)
        {
            _settingsViewModel.IsPetLocked = locked;
        }

        LogService.Info(locked ? "已锁定桌宠（鼠标穿透）" : "已解除桌宠锁定");
    }

    private void OnPomodoroPhaseCompleted(PomodoroPhase finished)
    {
        var pomodoro = _settings?.Current.Pomodoro;
        if (finished == PomodoroPhase.Focus)
        {
            LogService.Info("番茄钟：专注结束，进入休息");
            DeliverNotice(
                "桌面宠物 · 番茄钟",
                pomodoro?.FocusDoneMessage ?? "专注完成，休息一下吧～",
                ReminderStyle.Stretch,
                pomodoro?.SoundEnabled ?? true,
                SoundSlot.Pomodoro,
                ShowPomodoroWindow);
            _stats?.RecordFocus((int)Math.Round(pomodoro?.FocusMinutes ?? 25));
        }
        else
        {
            LogService.Info("番茄钟：休息结束");
            DeliverNotice(
                "桌面宠物 · 番茄钟",
                pomodoro?.BreakDoneMessage ?? "休息结束，继续加油！",
                ReminderStyle.General,
                pomodoro?.SoundEnabled ?? true,
                SoundSlot.Pomodoro,
                ShowPomodoroWindow);
        }
    }

    private void OnFullscreenChanged(bool fullscreen)
    {
        if (fullscreen)
        {
            if (_petWindow != null && _petWindow.IsVisible)
            {
                _hiddenByFullscreen = true;
                _petWindow.Hide();
                LogService.Info("检测到前台全屏应用，自动隐藏桌宠");
            }
            return;
        }

        if (_hiddenByFullscreen)
        {
            _hiddenByFullscreen = false;
            EnsurePetVisibility();
            _wander?.PauseFor(0.3);
            LogService.Info("退出全屏应用，恢复显示桌宠");
        }
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogService.Error("界面线程未处理异常", e.Exception);
        e.Handled = true;
        try
        {
            MessageBox.Show(
                "程序遇到了一点问题，已记录到日志。\n可在「设置 → 系统 → 打开日志文件夹」查看日志。",
                "桌面宠物",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch
        {
            // 提示失败时忽略
        }
    }

    private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        var exception = e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString() ?? "未知异常");
        LogService.Error($"应用域未处理异常（即将终止={e.IsTerminating}）", exception);
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogService.Warn("后台任务未观察异常", e.Exception);
        e.SetObserved();
    }

    private void RotateToNextPet()
    {
        if (_settingsViewModel == null || _settingsViewModel.Pets.Count < 2)
        {
            return;
        }

        var pets = _settingsViewModel.Pets;
        var index = -1;
        for (var i = 0; i < pets.Count; i++)
        {
            if (pets[i].Id == _settingsViewModel.SelectedPetId)
            {
                index = i;
                break;
            }
        }

        var next = pets[(index + 1) % pets.Count];
        _settingsViewModel.SelectedPetId = next.Id;
    }

    private void EnsurePetVisibility()
    {
        if (_library == null || _petWindow == null)
        {
            return;
        }

        if (_hiddenByFullscreen || (_fullscreenWatcher?.IsFullscreen ?? false))
        {
            return;
        }

        if (_library.Pets.Count > 0)
        {
            if (!_petWindow.IsVisible)
            {
                _petWindow.Show();
                _petWindow.Topmost = true;
            }
        }
        else if (_petWindow.IsVisible)
        {
            _petWindow.Hide();
        }
    }

    private void OnActivationRequested()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_petWindow != null && !_petWindow.IsVisible)
            {
                _petWindow.Show();
                _petWindow.Topmost = true;
            }

            ShowSettingsWindow();
        }));
    }

    private void TogglePetVisibility()
    {
        if (_petWindow == null)
        {
            return;
        }

        if (_library != null && _library.Pets.Count == 0)
        {
            ShowSettingsWindow();
            return;
        }

        _hiddenByFullscreen = false;
        if (_petWindow.IsVisible)
        {
            _petWindow.Hide();
        }
        else
        {
            _petWindow.Show();
            _petWindow.Topmost = true;
        }
    }

    private void ShowSettingsWindow()
    {
        if (_settingsWindow == null)
        {
            return;
        }

        if (!_settingsWindow.IsVisible)
        {
            _settingsWindow.Show();
        }

        if (_settingsWindow.WindowState == WindowState.Minimized)
        {
            _settingsWindow.WindowState = WindowState.Normal;
        }

        _settingsWindow.Activate();
        // 被其他置顶窗口遮挡时，切换一次 Topmost 把设置窗口提到最前
        _settingsWindow.Topmost = true;
        _settingsWindow.Topmost = false;
        _settingsWindow.Focus();
    }

    private void InteractWithPet()
    {
        if (_petWindow == null || _library == null || _library.Pets.Count == 0)
        {
            return;
        }

        _hiddenByFullscreen = false;
        if (!_petWindow.IsVisible)
        {
            _petWindow.Show();
            _petWindow.Topmost = true;
        }

        _petViewModel?.StartRandomReaction();
    }

    private void ShowPomodoroWindow()
    {
        if (_pomodoroWindow == null)
        {
            return;
        }

        if (!_pomodoroWindow.IsVisible)
        {
            _pomodoroWindow.Show();
        }

        if (_pomodoroWindow.WindowState == WindowState.Minimized)
        {
            _pomodoroWindow.WindowState = WindowState.Normal;
        }

        _pomodoroWindow.Activate();
        // 被其他置顶窗口遮挡时，切换一次 Topmost 把番茄钟窗口提到最前
        _pomodoroWindow.Topmost = true;
        _pomodoroWindow.Topmost = false;
        _pomodoroWindow.Focus();
    }

    private void ExitApplication()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.AllowClose = true;
        }

        if (_pomodoroWindow != null)
        {
            _pomodoroWindow.AllowClose = true;
        }

        _petWindow?.SaveWindowPosition();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _wander?.Stop();
        _reminder?.Dispose();
        _reminder = null;
        _pomodoro?.Dispose();
        _pomodoro = null;
        _fullscreenWatcher?.Dispose();
        _fullscreenWatcher = null;
        _petViewModel?.Detach();
        if (_settings != null)
        {
            _settings.Changed -= ApplyGpuAcceleration;
        }

        _tray?.Dispose();
        _tray = null;
        _settings?.Flush();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogService.Info("应用退出");
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;

        if (_singleInstance != null)
        {
            _singleInstance.ActivationRequested -= OnActivationRequested;
            _singleInstance.Dispose();
            _singleInstance = null;
        }

        _tray?.Dispose();
        _tray = null;
        _petWindow?.SaveWindowPosition();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _wander?.Stop();
        _pomodoro?.Dispose();
        _pomodoro = null;
        _petViewModel?.Detach();
        _sound?.Dispose();
        _sound = null;
        _settings?.Flush();
        base.OnExit(e);
    }
}
