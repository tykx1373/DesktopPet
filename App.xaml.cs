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
    private AutoBackupService? _autoBackup;
    private UpdateService? _updates;
    private DispatcherTimer? _startupUpdateTimer;
    private readonly List<ReminderDefinition> _pendingFocusReminders = [];
    private bool _hiddenByFullscreen;
    private bool _petLocked;
    private bool? _gpuAccelerationApplied;
    private string? _themeAppliedKey;
    private TrayIconService? _tray;
    private PetWindow? _petWindow;
    private SettingsWindow? _settingsWindow;
    private PomodoroWindow? _pomodoroWindow;
    private StatsWindow? _statsWindow;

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

        if (e.Args.Contains("--selftest"))
        {
            var ok = SelfTestService.Run(paths);
            LogService.Info(ok ? "自检完成：全部通过" : "自检完成：存在失败项");
            Environment.ExitCode = ok ? 0 : 1;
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

        _settings = new SettingsService(paths);
        _settings.Load();
        ApplyThemeFromSettings();
        _settings.Changed += ApplyGpuAcceleration;
        _settings.Changed += ApplyThemeFromSettings;
        ApplyGpuAcceleration();
        try
        {
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        }
        catch
        {
            // 系统事件订阅失败不影响运行
        }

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
        _autoBackup = new AutoBackupService(_settings, backupService);
        var diagnosticService = new DiagnosticService(_settings, _stats);
        _reminder = new ReminderService(_settings);
        _reminder.ReminderDue += OnReminderDue;
        _petViewModel = new PetViewModel(_library, _settings, _wander, _sound);
        _pomodoro = new PomodoroService(_settings);
        _particleAssets = new ParticleAssetService(_settings);
        var exportService = new AssetExportService(_settings);
        var checkService = new AssetCheckService(_settings);
        var dialogs = new FileDialogService();
        _updates = new UpdateService();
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
            dialogs,
            _updates,
            advancedPackBuilder,
            backupService,
            _pomodoro,
            _particleAssets,
            _sound,
            _stats,
            _reminder,
            exportService,
            checkService,
            _autoBackup,
            diagnosticService,
            ShowSettingsWindow,
            ExitApplication,
            EnsurePetVisibility,
            OnPreviewReminder,
            () => _petWindow?.ResetToDefaultPosition(),
            () => _hotkeys?.ApplyBindings() ?? Array.Empty<string>(),
            () => _petWindow?.GetPetCenterDip(),
            ShowStatsWindow);
        _settingsWindow = new SettingsWindow(_settingsViewModel);
        // 桌宠窗口最先创建，WPF 会把它自动当作 Application.MainWindow；
        // 而 WPF-UI 切换主题时会对 MainWindow 调用 WindowBackgroundManager 施加 DWM 背景/暗色标题栏，
        // 透明分层的桌宠窗口一旦被处理就会变成不透明的主题底色块挡住桌面。
        // 这里把主窗口改为设置窗口（隐藏时也先创建句柄），让 WPF-UI 的主题副作用落在正常窗口上。
        MainWindow = _settingsWindow;
        new System.Windows.Interop.WindowInteropHelper(_settingsWindow).EnsureHandle();
        _pomodoroWindow = new PomodoroWindow(_settingsViewModel.Pomodoro);
        _statsWindow = new StatsWindow(new StatsViewModel(_settings, _stats, dialogs));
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
        _pomodoro.StateChanged += OnPomodoroStateChanged;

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

        if (_settings.Current.AutoCheckUpdate)
        {
            _startupUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _startupUpdateTimer.Tick += OnStartupUpdateTimerTick;
            _startupUpdateTimer.Start();
        }

        if (_settings.Current.AutoBackupEnabled)
        {
            try
            {
                if (_autoBackup?.EnsureToday() == true)
                {
                    LogService.Info("已创建今日自动备份");
                }
            }
            catch (Exception ex)
            {
                LogService.Warn("自动备份失败", ex);
            }
        }

        if (e.Args.Contains("--settings") || _library.Pets.Count == 0)
        {
            ShowSettingsWindow();
        }

        if (e.Args.Contains("--pomodoro"))
        {
            ShowPomodoroWindow();
        }

        if (e.Args.Contains("--stats"))
        {
            ShowStatsWindow();
        }
    }

    private async void OnStartupUpdateTimerTick(object? sender, EventArgs e)
    {
        _startupUpdateTimer?.Stop();
        if (_startupUpdateTimer != null)
        {
            _startupUpdateTimer.Tick -= OnStartupUpdateTimerTick;
            _startupUpdateTimer = null;
        }

        await CheckUpdatesOnStartupAsync();
    }

    private async Task CheckUpdatesOnStartupAsync()
    {
        if (_updates == null || _settings == null)
        {
            return;
        }

        try
        {
            var result = await _updates.CheckAsync();
            if (!result.Success)
            {
                LogService.Info($"启动自动检查更新失败：{result.Message}");
                return;
            }

            if (!result.HasUpdate)
            {
                LogService.Info($"启动自动检查更新：当前已是最新版本 {result.CurrentVersion}");
                return;
            }

            if (string.Equals(_settings.Current.LastNotifiedUpdateVersion, result.LatestVersion, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            LogService.Info($"启动自动检查更新：发现新版本 {result.LatestVersion}（当前 {result.CurrentVersion}）");
            _settings.Current.LastNotifiedUpdateVersion = result.LatestVersion;
            _settings.ApplyChange();
            var releaseUrl = result.ReleaseUrl;
            _tray?.ShowBalloon(
                $"发现新版本 {result.LatestVersion}",
                $"当前版本 {result.CurrentVersion}，点击查看更新说明并下载。",
                () =>
                {
                    try
                    {
                        new ShellService().OpenUrl(releaseUrl);
                    }
                    catch (Exception ex)
                    {
                        LogService.Warn("打开 Release 页面失败", ex);
                    }
                });
        }
        catch (Exception ex)
        {
            LogService.Warn("启动自动检查更新异常", ex);
        }
    }

    private void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (_settings == null || _settings.Current.Theme != AppThemeMode.System)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(() =>
        {
            _themeAppliedKey = null;
            ApplyThemeFromSettings();
        }));
    }

    /// <summary>按设置应用深色 / 浅色 / 跟随系统主题与强调色（即时生效，包含托盘菜单）。</summary>
    private void ApplyThemeFromSettings()
    {
        if (_settings == null)
        {
            return;
        }

        var isLight = ThemeService.ResolveIsLight(_settings.Current.Theme);
        var accent = ThemeService.GetAccentColor(_settings.Current);
        var key = $"{(_settings.Current.Theme)}|{(isLight ? "L" : "D")}|{accent}";
        if (_themeAppliedKey == key)
        {
            return;
        }

        _themeAppliedKey = key;
        var actualLight = ThemeService.Apply(_settings.Current.Theme, _settings.Current.AccentColor);
        _tray?.ApplyTheme(actualLight, accent);
        LogService.Info($"界面主题：{(_settings.Current.Theme == AppThemeMode.System ? $"跟随系统（{(actualLight ? "浅色" : "深色")}）" : (actualLight ? "浅色" : "深色"))}，强调色={_settings.Current.AccentColor}");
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

        if (_pomodoro?.Phase == PomodoroPhase.Focus && _settings != null)
        {
            var mode = _settings.Current.Pomodoro.FocusReminderMode;
            if (mode == FocusReminderMode.Silent)
            {
                LogService.Info($"专注静默跳过提醒：{reminder.Name}（{reminder.Message}）");
                return;
            }

            if (mode == FocusReminderMode.DelayToBreak)
            {
                _pendingFocusReminders.Add(reminder);
                LogService.Info($"专注期间暂存提醒（休息时提示）：{reminder.Name}");
                return;
            }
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

    private void OnPomodoroStateChanged()
    {
        if (_pomodoro == null)
        {
            return;
        }

        if (_pomodoro.Phase == PomodoroPhase.Idle)
        {
            if (_pendingFocusReminders.Count > 0)
            {
                // 延后清理：自然完成且未开启自动休息时，PhaseCompleted 会同步消费暂存提醒；只有重置 / 停止才丢弃
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (_pomodoro?.Phase == PomodoroPhase.Idle && _pendingFocusReminders.Count > 0)
                    {
                        LogService.Info($"番茄钟已重置/停止，丢弃 {_pendingFocusReminders.Count} 条暂存提醒");
                        _pendingFocusReminders.Clear();
                    }
                }));
            }

            return;
        }

        if (_pomodoro.Phase is PomodoroPhase.Break or PomodoroPhase.LongBreak && _pendingFocusReminders.Count > 0)
        {
            // 延后到当前调用栈之后：自然完成时由 PhaseCompleted 合并进完成提示，只有「跳过」会走这里单独补发
            Dispatcher.BeginInvoke(new Action(DeliverPendingFocusReminders));
        }
    }

    private string? TakePendingFocusMessage()
    {
        if (_pendingFocusReminders.Count == 0)
        {
            return null;
        }

        var list = _pendingFocusReminders.ToList();
        _pendingFocusReminders.Clear();
        foreach (var reminder in list)
        {
            _stats?.RecordReminder(reminder);
        }

        var names = list.Select(r => r.Name).Distinct().ToList();
        var namesText = string.Join("、", names);
        LogService.Info($"专注期间暂存的提醒已补发 {list.Count} 条：{namesText}");
        return names.Count == 1
            ? $"专注期间提醒：{names[0]}"
            : $"专注期间有 {names.Count} 条提醒：{namesText}";
    }

    private void DeliverPendingFocusReminders()
    {
        var message = TakePendingFocusMessage();
        if (message == null)
        {
            return;
        }

        DeliverNotice(
            "桌面宠物 · 专注期间提醒",
            message,
            ReminderStyle.General,
            false,
            SoundSlot.Reminder,
            ShowPetFromTrayNotification);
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
            var before = _stats?.TodayFocusRounds ?? 0;
            _stats?.RecordFocus((int)Math.Round(pomodoro?.FocusMinutes ?? 25));
            var message = pomodoro?.FocusDoneMessage ?? "专注完成，休息一下吧～";
            if (pomodoro is { DailyGoalEnabled: true } && _stats != null)
            {
                var goal = Math.Clamp(pomodoro.DailyGoalRounds, 1, 12);
                if (before < goal && _stats.TodayFocusRounds >= goal && !_stats.IsGoalCelebratedToday)
                {
                    _stats.MarkGoalCelebratedToday();
                    message += $" 今日目标 {goal} 轮已达成！";
                    LogService.Info($"番茄钟：达成今日专注目标 {goal} 轮");
                }
            }

            var pending = TakePendingFocusMessage();
            if (pending != null)
            {
                message += "\n" + pending;
            }

            var nextPhase = _pomodoro?.Phase ?? PomodoroPhase.Idle;
            LogService.Info(nextPhase switch
            {
                PomodoroPhase.LongBreak => "番茄钟：专注结束，进入长休息",
                PomodoroPhase.Break => "番茄钟：专注结束，进入休息",
                _ => "番茄钟：专注结束，回到待机",
            });
            DeliverNotice(
                "桌面宠物 · 番茄钟",
                message,
                ReminderStyle.Stretch,
                pomodoro?.SoundEnabled ?? true,
                SoundSlot.Pomodoro,
                ShowPomodoroWindow);
        }
        else
        {
            LogService.Info(finished == PomodoroPhase.LongBreak ? "番茄钟：长休息结束" : "番茄钟：休息结束");
            DeliverNotice(
                "桌面宠物 · 番茄钟",
                pomodoro?.BreakDoneMessage ?? "休息结束，继续加油！",
                ReminderStyle.General,
                pomodoro?.SoundEnabled ?? true,
                SoundSlot.Pomodoro,
                ShowPomodoroWindow);
        }
    }

    private void ShowStatsWindow()
    {
        if (_statsWindow == null)
        {
            return;
        }

        if (!_statsWindow.IsVisible)
        {
            _statsWindow.Show();
        }

        if (_statsWindow.WindowState == WindowState.Minimized)
        {
            _statsWindow.WindowState = WindowState.Normal;
        }

        _statsWindow.Activate();
        _statsWindow.Topmost = true;
        _statsWindow.Topmost = false;
        _statsWindow.Focus();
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

        if (_statsWindow != null)
        {
            _statsWindow.AllowClose = true;
        }

        _petWindow?.SaveWindowPosition();
        _hotkeys?.Dispose();
        _hotkeys = null;
        _wander?.Stop();
        _reminder?.Dispose();
        _reminder = null;
        if (_pomodoro != null)
        {
            _pomodoro.StateChanged -= OnPomodoroStateChanged;
            _pomodoro.PhaseCompleted -= OnPomodoroPhaseCompleted;
        }

        _pomodoro?.Dispose();
        _pomodoro = null;
        _fullscreenWatcher?.Dispose();
        _fullscreenWatcher = null;
        _petViewModel?.Detach();
        if (_settings != null)
        {
            _settings.Changed -= ApplyGpuAcceleration;
            _settings.Changed -= ApplyThemeFromSettings;
        }

        try
        {
            Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }
        catch
        {
            // 忽略反订阅失败
        }

        _startupUpdateTimer?.Stop();
        _startupUpdateTimer = null;

        _tray?.Dispose();
        _tray = null;
        _settings?.Flush();

        // 退出前更新当天自动备份（包含最后一次设置改动）
        if (_settings?.Current.AutoBackupEnabled == true)
        {
            try
            {
                _autoBackup?.Create();
            }
            catch (Exception ex)
            {
                LogService.Warn("退出时自动备份失败", ex);
            }
        }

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
