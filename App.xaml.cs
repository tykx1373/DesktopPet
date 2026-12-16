using System.Windows;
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
    private TrayIconService? _tray;
    private PetWindow? _petWindow;
    private SettingsWindow? _settingsWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Contains("--clear-autostart"))
        {
            new AutoStartService().SetEnabled(false);
            Shutdown();
            return;
        }

        _singleInstance = new SingleInstanceService();
        if (!_singleInstance.IsFirstInstance)
        {
            // 已有实例在运行：唤醒它并打开设置窗口，本次启动直接退出
            _singleInstance.NotifyExistingInstance();
            _singleInstance.Dispose();
            _singleInstance = null;
            Shutdown();
            return;
        }

        _singleInstance.ActivationRequested += OnActivationRequested;

        ApplicationThemeManager.Apply(ApplicationTheme.Dark);

        _settings = new SettingsService();
        _settings.Load();
        _autoStart = new AutoStartService();

        var customAssets = new CustomAssetService(_settings);
        var packService = new PackService(_settings);
        _library = new SpriteLibrary(customAssets, packService);
        var libraryManager = new PetLibraryManager(_settings, _library, customAssets, packService);
        libraryManager.Initialize();

        _petWindow = new PetWindow();
        _wander = new WanderService(_petWindow, _settings);
        _sound = new SoundService(_settings);
        _petViewModel = new PetViewModel(_library, _settings, _wander, _sound);
        _settingsViewModel = new SettingsViewModel(
            _settings,
            _autoStart,
            libraryManager,
            new ShellService(),
            new FileDialogService(),
            new UpdateService(),
            ShowSettingsWindow,
            ExitApplication,
            EnsurePetVisibility);
        _settingsWindow = new SettingsWindow(_settingsViewModel);
        _petWindow.Attach(_petViewModel, _settingsViewModel, _wander);
        _petViewModel.AutoInteractGuard = () =>
            _petWindow.IsVisible &&
            !(_settingsWindow?.IsVisible ?? false) &&
            !_petWindow.IsContextMenuOpen;

        _wander.AdditionalPause = () =>
            !_petWindow.IsVisible ||
            (_settingsWindow?.IsVisible ?? false) ||
            _petWindow.IsContextMenuOpen;

        if (_library.Pets.Count > 0)
        {
            _petWindow.Show();
        }

        _tray = new TrayIconService(
            _settingsViewModel,
            _autoStart,
            TogglePetVisibility,
            ShowSettingsWindow,
            ExitApplication);

        if (e.Args.Contains("--settings") || _library.Pets.Count == 0)
        {
            ShowSettingsWindow();
        }
    }

    private void EnsurePetVisibility()
    {
        if (_library == null || _petWindow == null)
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

    private void ExitApplication()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.AllowClose = true;
        }

        _wander?.Stop();
        _petViewModel?.Detach();
        _tray?.Dispose();
        _tray = null;
        _settings?.Flush();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_singleInstance != null)
        {
            _singleInstance.ActivationRequested -= OnActivationRequested;
            _singleInstance.Dispose();
            _singleInstance = null;
        }

        _tray?.Dispose();
        _tray = null;
        _wander?.Stop();
        _petViewModel?.Detach();
        _sound?.Dispose();
        _sound = null;
        _settings?.Flush();
        base.OnExit(e);
    }
}
