using System.Windows;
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
    private ParticleAssetService? _particleAssets;
    private FullscreenWatcherService? _fullscreenWatcher;
    private bool _hiddenByFullscreen;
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
        _petViewModel = new PetViewModel(_library, _settings, _wander, _sound);
        _pomodoro = new PomodoroService(_settings);
        _particleAssets = new ParticleAssetService(_settings);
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
            ShowSettingsWindow,
            ExitApplication,
            EnsurePetVisibility,
            OnPreviewReminder);
        _settingsWindow = new SettingsWindow(_settingsViewModel);
        _pomodoroWindow = new PomodoroWindow(_settingsViewModel.Pomodoro);
        _petWindow.PomodoroRequested = ShowPomodoroWindow;
        _petWindow.Attach(_petViewModel, _settingsViewModel, _wander, _particleAssets);
        _petViewModel.VisibilityGuard = () => _petWindow.IsVisible;
        _petViewModel.AutoInteractGuard = () =>
            _petWindow.IsVisible &&
            !(_settingsWindow?.IsVisible ?? false) &&
            !_petWindow.IsContextMenuOpen &&
            !(_pomodoro?.IsQuietFocus ?? false);
        _petViewModel.NextPetRequested = RotateToNextPet;

        _reminder = new ReminderService(_settings);
        _reminder.ReminderDue += OnReminderDue;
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

        _fullscreenWatcher?.Refresh();

        _tray = new TrayIconService(
            _settingsViewModel,
            _autoStart,
            TogglePetVisibility,
            InteractWithPet,
            ShowSettingsWindow,
            ShowPomodoroWindow,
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

    private void OnReminderDue(ReminderDefinition reminder)
    {
        LogService.Info($"触发提醒：{reminder.Name}（{reminder.Message}）");
        _petViewModel?.NotifyReminder(reminder.Message, reminder.Style, reminder.Sound);
    }

    private void OnPreviewReminder(ReminderDefinition reminder)
    {
        LogService.Info($"测试提醒：{reminder.Name}（{reminder.Message}）");
        _petViewModel?.NotifyReminder(reminder.Message, reminder.Style, reminder.Sound);
    }

    private void OnPomodoroPhaseCompleted(PomodoroPhase finished)
    {
        var pomodoro = _settings?.Current.Pomodoro;
        if (finished == PomodoroPhase.Focus)
        {
            LogService.Info("番茄钟：专注结束，进入休息");
            _petViewModel?.NotifyReminder(
                pomodoro?.FocusDoneMessage ?? "专注完成，休息一下吧～",
                ReminderStyle.Stretch,
                pomodoro?.SoundEnabled ?? true);
        }
        else
        {
            LogService.Info("番茄钟：休息结束");
            _petViewModel?.NotifyReminder(
                pomodoro?.BreakDoneMessage ?? "休息结束，继续加油！",
                ReminderStyle.General,
                pomodoro?.SoundEnabled ?? true);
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

        _wander?.Stop();
        _reminder?.Dispose();
        _reminder = null;
        _pomodoro?.Dispose();
        _pomodoro = null;
        _fullscreenWatcher?.Dispose();
        _fullscreenWatcher = null;
        _petViewModel?.Detach();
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
