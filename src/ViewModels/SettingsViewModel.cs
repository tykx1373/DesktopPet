using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed record ReminderTypeOption(ReminderType Value, string Label);

public sealed record ReminderStyleOption(ReminderStyle Value, string Label);

public sealed record SnoozeOption(double Value, string Label);

public sealed record KeepCountOption(int Value, string Label);

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly AutoStartService _autoStartService;
    private readonly PetLibraryManager _manager;
    private readonly SpriteLibrary _library;
    private readonly ShellService _shell;
    private readonly FileDialogService _dialogs;
    private readonly UpdateService _updates;
    private readonly AdvancedPackBuilder _advancedPackBuilder;
    private readonly BackupService _backupService;
    private readonly PomodoroService _pomodoroService;
    private readonly ParticleAssetService _particleAssets;
    private readonly SoundService _soundService;
    private readonly StatsService _statsService;
    private readonly ReminderService _reminderService;
    private readonly AssetExportService _exportService;
    private readonly AssetCheckService _checkService;
    private readonly AutoBackupService _autoBackupService;
    private readonly DiagnosticService _diagnosticService;
    private readonly Action _openSettings;
    private readonly Action _exit;
    private readonly Action? _onAssetsChanged;
    private readonly Action<ReminderDefinition>? _previewReminder;
    private readonly Action? _resetPetPosition;
    private readonly Func<IReadOnlyList<string>>? _reloadHotkeys;
    private readonly Func<Point?>? _captureDockArea;
    private readonly Action? _openStats;

    [ObservableProperty]
    private bool _wanderEnabled;

    [ObservableProperty]
    private double _wanderSpeed;

    [ObservableProperty]
    private double _displayHeight;

    [ObservableProperty]
    private double _fps;

    [ObservableProperty]
    private bool _gpuAccelerationEnabled;

    [ObservableProperty]
    private bool _autoStart;

    [ObservableProperty]
    private bool _soundEnabled;

    [ObservableProperty]
    private bool _particlesEnabled;

    [ObservableProperty]
    private double _particleAmount;

    [ObservableProperty]
    private bool _autoInteractEnabled;

    [ObservableProperty]
    private bool _autoRotateEnabled;

    [ObservableProperty]
    private bool _autoDockEnabled;

    [ObservableProperty]
    private bool _hideOnFullscreenEnabled;

    [ObservableProperty]
    private double _autoDockDelaySeconds;

    [ObservableProperty]
    private bool _bubbleEnabled;

    [ObservableProperty]
    private string _bubbleLinesText = "";

    [ObservableProperty]
    private double _bubbleChance;

    [ObservableProperty]
    private double _bubbleSeconds;

    [ObservableProperty]
    private bool _importSuccessBubbleEnabled;

    [ObservableProperty]
    private string _importSuccessText = "";

    [ObservableProperty]
    private double _autoRotateSeconds;

    [ObservableProperty]
    private bool _rememberPosition;

    [ObservableProperty]
    private bool _lookFollowEnabled;

    [ObservableProperty]
    private bool _edgeActionEnabled;

    [ObservableProperty]
    private bool _statsEnabled;

    [ObservableProperty]
    private bool _remindersMuted;

    [ObservableProperty]
    private bool _trayNotifyWhenHidden;

    [ObservableProperty]
    private double _snoozeMinutes;

    [ObservableProperty]
    private bool _quietHoursEnabled;

    [ObservableProperty]
    private string _quietStart = "23:00";

    [ObservableProperty]
    private string _quietEnd = "08:00";

    [ObservableProperty]
    private bool _isPetLocked;

    [ObservableProperty]
    private bool _autoBackupEnabled;

    [ObservableProperty]
    private int _autoBackupKeepCount = 5;

    [ObservableProperty]
    private string _backupSummary = "";

    [ObservableProperty]
    private bool _autoCheckUpdate;

    [ObservableProperty]
    private AppThemeMode _themeMode;

    [ObservableProperty]
    private string _accentColor = ThemeService.DefaultAccentHex;

    [ObservableProperty]
    private double _masterVolume = 100;

    [ObservableProperty]
    private string _assetSearchText = "";

    [ObservableProperty]
    private bool _packsExpanded = true;

    [ObservableProperty]
    private int _todayWaterCount;

    [ObservableProperty]
    private int _todaySitCount;

    [ObservableProperty]
    private int _todayEyeCount;

    [ObservableProperty]
    private int _todayStretchCount;

    private string _selectedPetId;

    [ObservableProperty]
    private string _statusMessage = "";

    public string SelectedPetId
    {
        get => _selectedPetId;
        set
        {
            if (_selectedPetId == value)
            {
                return;
            }

            _selectedPetId = value;
            OnPropertyChanged();
            foreach (var option in Pets)
            {
                option.IsSelected = option.Id == value;
            }

            _settings.Current.SelectedPetId = value;
            _settings.ApplyChange();
            RefreshReactionGroups();
            OnPropertyChanged(nameof(CurrentPetName));
        }
    }

    public ObservableCollection<PetOptionViewModel> Pets { get; } = [];

    public ObservableCollection<PetGroupViewModel> CustomPetGroups { get; } = [];

    public ObservableCollection<ReactionGroupViewModel> ReactionGroups { get; } = [];

    public ObservableCollection<PackOptionViewModel> Packs { get; } = [];

    public ObservableCollection<ReminderOptionViewModel> Reminders { get; } = [];

    public ObservableCollection<ParticleOptionViewModel> ParticleOptions { get; } = [];

    public ObservableCollection<SoundSlotViewModel> SoundSlots { get; } = [];

    public ObservableCollection<HotkeyOptionViewModel> Hotkeys { get; } = [];

    public ObservableCollection<AccentOptionViewModel> AccentOptions { get; } = [];

    public PomodoroViewModel Pomodoro { get; }

    public IReadOnlyList<KeepCountOption> KeepCountOptions { get; } =
    [
        new(3, "3 份"),
        new(5, "5 份"),
        new(7, "7 份"),
        new(10, "10 份"),
        new(15, "15 份"),
        new(20, "20 份"),
    ];

    public IReadOnlyList<ThemeModeOption> ThemeModeOptions { get; } =
    [
        new(AppThemeMode.Dark, "深色"),
        new(AppThemeMode.Light, "浅色"),
        new(AppThemeMode.System, "跟随系统"),
    ];

    public IReadOnlyList<SnoozeOption> SnoozeOptions { get; } =
    [
        new(5, "5 分钟"),
        new(10, "10 分钟"),
        new(15, "15 分钟"),
    ];

    public string PacksExpandText => PacksExpanded ? "收起" : "展开";

    /// <summary>自动归位模式二选一（供 RadioButton 绑定）。</summary>
    public bool DockEdgeSelected
    {
        get => _settings.Current.DockMode == DockMode.Edge;
        set
        {
            if (value)
            {
                SetDockMode(DockMode.Edge);
            }
        }
    }

    public bool DockCustomSelected
    {
        get => _settings.Current.DockMode == DockMode.Custom;
        set
        {
            if (value)
            {
                SetDockMode(DockMode.Custom);
            }
        }
    }

    public bool IsCustomDockMode => _settings.Current.DockMode == DockMode.Custom;

    public string DockAreaStatus => BuildDockAreaStatus();

    public bool CanSnooze => _reminderService.CanSnooze;

    public string SnoozeMenuText => _reminderService.SnoozeMenuText;

    public IReadOnlyList<ReminderTypeOption> ReminderTypeOptions { get; } =
    [
        new(ReminderType.Interval, "间隔重复"),
        new(ReminderType.Daily, "每日定时"),
    ];

    public IReadOnlyList<ReminderStyleOption> ReminderStyleOptions { get; } =
    [
        new(ReminderStyle.General, "通用 · 星星"),
        new(ReminderStyle.Water, "喝水 · 水滴"),
        new(ReminderStyle.Stretch, "久坐 · 音符"),
        new(ReminderStyle.Cheer, "开心 · 爱心"),
    ];

    public bool HasPets => _library.Pets.Count > 0;

    public bool IsParticleKindEnabled(ParticleKind kind) => ParticleOptionViewModel.GetEnabled(_settings.Current, kind);

    public string CurrentPetName
    {
        get
        {
            var pet = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
            return pet?.Name ?? "";
        }
    }

    public bool HasRemovedReactions => _settings.Current.RemovedReactionIds.Count > 0;

    public const string RepositoryUrl = "https://github.com/tykx1373/DesktopPet";

    public const string FeedbackUrl = "https://github.com/tykx1373/DesktopPet/issues/new";

    public const string ChangelogUrl = "https://github.com/tykx1373/DesktopPet/blob/main/CHANGELOG.md";

    public const string ReadmeUrl = "https://github.com/tykx1373/DesktopPet/blob/main/docs/usage.md";

    [ObservableProperty]
    private bool _isCheckingUpdates;

    public string VersionText =>
        $"版本 {typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.13.1"}";

    public string SettingsPath => _settings.FilePath;

    public string LogPath => LogService.LogDirectory ?? "";

    public SettingsViewModel(
        SettingsService settings,
        AutoStartService autoStart,
        PetLibraryManager manager,
        ShellService shell,
        FileDialogService dialogs,
        UpdateService updates,
        AdvancedPackBuilder advancedPackBuilder,
        BackupService backupService,
        PomodoroService pomodoroService,
        ParticleAssetService particleAssets,
        SoundService soundService,
        StatsService statsService,
        ReminderService reminderService,
        AssetExportService exportService,
        AssetCheckService checkService,
        AutoBackupService autoBackupService,
        DiagnosticService diagnosticService,
        Action openSettings,
        Action exit,
        Action? onAssetsChanged = null,
        Action<ReminderDefinition>? previewReminder = null,
        Action? resetPetPosition = null,
        Func<IReadOnlyList<string>>? reloadHotkeys = null,
        Func<Point?>? captureDockArea = null,
        Action? openStats = null)
    {
        _settings = settings;
        _autoStartService = autoStart;
        _manager = manager;
        _library = manager.Library;
        _shell = shell;
        _dialogs = dialogs;
        _updates = updates;
        _advancedPackBuilder = advancedPackBuilder;
        _backupService = backupService;
        _pomodoroService = pomodoroService;
        _particleAssets = particleAssets;
        _soundService = soundService;
        _statsService = statsService;
        _reminderService = reminderService;
        _exportService = exportService;
        _checkService = checkService;
        _autoBackupService = autoBackupService;
        _diagnosticService = diagnosticService;
        _openSettings = openSettings;
        _exit = exit;
        _onAssetsChanged = onAssetsChanged;
        _previewReminder = previewReminder;
        _resetPetPosition = resetPetPosition;
        _reloadHotkeys = reloadHotkeys;
        _captureDockArea = captureDockArea;
        _openStats = openStats;

        _wanderEnabled = settings.Current.WanderEnabled;
        _wanderSpeed = settings.Current.WanderSpeed;
        _displayHeight = settings.Current.DisplayHeight;
        _fps = settings.Current.Fps;
        _gpuAccelerationEnabled = settings.Current.GpuAccelerationEnabled;
        _autoStart = autoStart.IsEnabled();
        _soundEnabled = settings.Current.SoundEnabled;
        _particlesEnabled = settings.Current.ParticlesEnabled;
        _particleAmount = settings.Current.ParticleAmount;
        _autoInteractEnabled = settings.Current.AutoInteractEnabled;
        _autoRotateEnabled = settings.Current.AutoRotateEnabled;
        _autoRotateSeconds = settings.Current.AutoRotateSeconds;
        _autoDockEnabled = settings.Current.AutoDockEnabled;
        _hideOnFullscreenEnabled = settings.Current.HideOnFullscreenEnabled;
        _autoDockDelaySeconds = settings.Current.AutoDockDelaySeconds;
        _bubbleEnabled = settings.Current.BubbleEnabled;
        _bubbleLinesText = string.Join(Environment.NewLine, settings.Current.BubbleLines ?? []);
        _bubbleChance = settings.Current.BubbleChance;
        _bubbleSeconds = settings.Current.BubbleSeconds;
        _importSuccessBubbleEnabled = settings.Current.ImportSuccessBubbleEnabled;
        _importSuccessText = settings.Current.ImportSuccessText;
        _rememberPosition = settings.Current.RememberPosition;
        _lookFollowEnabled = settings.Current.LookFollowEnabled;
        _edgeActionEnabled = settings.Current.EdgeActionEnabled;
        _statsEnabled = settings.Current.StatsEnabled;
        _remindersMuted = settings.Current.RemindersMuted;
        _trayNotifyWhenHidden = settings.Current.TrayNotifyWhenHidden;
        _snoozeMinutes = settings.Current.SnoozeMinutes;
        _quietHoursEnabled = settings.Current.QuietHoursEnabled;
        _quietStart = settings.Current.QuietStart;
        _quietEnd = settings.Current.QuietEnd;
        _autoBackupEnabled = settings.Current.AutoBackupEnabled;
        _autoBackupKeepCount = Math.Clamp(settings.Current.AutoBackupKeepCount, 1, 20);
        _autoCheckUpdate = settings.Current.AutoCheckUpdate;
        _themeMode = settings.Current.Theme;
        _accentColor = settings.Current.AccentColor;
        _masterVolume = Math.Clamp(settings.Current.Sounds.MasterVolume, 0, 100);

        Pomodoro = new PomodoroViewModel(settings, pomodoroService, statsService, openStats);
        BuildParticleOptions();
        BuildSoundSlots();
        BuildHotkeys();
        BuildAccentOptions();
        RefreshBackupSummary();
        _statsService.Changed += RefreshStats;
        RefreshStats();

        foreach (var definition in settings.Current.Reminders)
        {
            Reminders.Add(new ReminderOptionViewModel(settings, definition));
        }

        var savedPetId = PetIdMigration.Normalize(settings.Current.SelectedPetId);
        if (savedPetId != settings.Current.SelectedPetId)
        {
            settings.Current.SelectedPetId = savedPetId;
            settings.ApplyChange();
        }

        var current = _library.Pets.FirstOrDefault(p => p.Id == savedPetId) ?? _library.Pets.FirstOrDefault();
        _selectedPetId = current?.Id ?? savedPetId;
        RebuildCollections();
    }

    private void BuildParticleOptions()
    {
        ParticleOptions.Clear();
        ParticleOptions.Add(new ParticleOptionViewModel(_settings, _particleAssets, ParticleKind.Heart, "点击爱心", "点击触发行变时头顶冒出"));
        ParticleOptions.Add(new ParticleOptionViewModel(_settings, _particleAssets, ParticleKind.Sparkle, "星星火花", "随机动作时爆开"));
        ParticleOptions.Add(new ParticleOptionViewModel(_settings, _particleAssets, ParticleKind.Droplet, "喝水水滴", "喝水风格提醒时洒出"));
        ParticleOptions.Add(new ParticleOptionViewModel(_settings, _particleAssets, ParticleKind.Note, "久坐音符", "久坐 / 拉伸风格提醒时飘起"));
    }

    private void BuildSoundSlots()
    {
        SoundSlots.Clear();
        SoundSlots.Add(new SoundSlotViewModel(_settings, _soundService, SoundSlot.Click));
        SoundSlots.Add(new SoundSlotViewModel(_settings, _soundService, SoundSlot.Reminder));
        SoundSlots.Add(new SoundSlotViewModel(_settings, _soundService, SoundSlot.Pomodoro));
    }

    private void BuildAccentOptions()
    {
        AccentOptions.Clear();
        foreach (var accent in ThemeService.Accents)
        {
            AccentOptions.Add(new AccentOptionViewModel(accent)
            {
                IsSelected = string.Equals(accent.Hex, AccentColor, StringComparison.OrdinalIgnoreCase),
            });
        }
    }

    private void RefreshAccentSelection()
    {
        foreach (var option in AccentOptions)
        {
            option.IsSelected = string.Equals(option.Hex, AccentColor, StringComparison.OrdinalIgnoreCase);
        }
    }

    private void RefreshBackupSummary()
    {
        BackupSummary = AutoBackupFormatter.Summary(_autoBackupService.List());
    }

    private void BuildHotkeys()
    {
        Hotkeys.Clear();
        Hotkeys.Add(new HotkeyOptionViewModel(_settings, HotkeyAction.TogglePet, "toggle-pet", "显示 / 隐藏桌宠", "切换桌宠显示与隐藏状态", OnHotkeyChanged));
        Hotkeys.Add(new HotkeyOptionViewModel(_settings, HotkeyAction.NextPet, "next-pet", "切换到下一个形象", "按当前排序轮播到下一个形象", OnHotkeyChanged));
        Hotkeys.Add(new HotkeyOptionViewModel(_settings, HotkeyAction.PomodoroToggle, "pomodoro", "番茄钟开始 / 暂停", "未开始时开始专注，进行中暂停或继续", OnHotkeyChanged));
        Hotkeys.Add(new HotkeyOptionViewModel(_settings, HotkeyAction.MuteReminders, "mute", "提醒静音开关", "切换全局静音提醒（仍会记录到日志）", OnHotkeyChanged));
        Hotkeys.Add(new HotkeyOptionViewModel(_settings, HotkeyAction.ToggleLock, "lock", "锁定 / 解锁桌宠", "锁定后桌宠鼠标穿透，只能从托盘或快捷键解除", OnHotkeyChanged));
    }

    private void OnHotkeyChanged(HotkeyOptionViewModel item)
    {
        var errors = _reloadHotkeys?.Invoke() ?? [];
        if (errors.Count > 0)
        {
            StatusMessage = $"快捷键注册失败（按键被占用或无效）：{string.Join("、", errors)}";
            LogService.Warn($"全局快捷键注册失败：{string.Join("、", errors)}");
        }
        else
        {
            StatusMessage = item.Enabled
                ? $"已更新快捷键：{item.Title} = {item.GestureDisplay}"
                : $"已关闭快捷键：{item.Title}";
        }
    }

    private void RebuildCollections()
    {
        var current = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
        if (current != null && current.Id != _selectedPetId)
        {
            _selectedPetId = current.Id;
            _settings.Current.SelectedPetId = current.Id;
            OnPropertyChanged(nameof(SelectedPetId));
        }

        Pets.Clear();
        foreach (var pet in _library.Pets)
        {
            var option = new PetOptionViewModel
            {
                Id = pet.Id,
                Name = pet.Name,
                Group = pet.Group,
                Badge = pet.Badge,
                Meta = pet.IdleFrames.Count > 1 ? $"{pet.IdleFrames.Count} 帧动画" : "静态形象",
                Preview = pet.PreviewImage,
                IsSelected = pet.Id == _selectedPetId,
            };
            Pets.Add(option);
        }

        RefreshAssetLists();
        OnPropertyChanged(nameof(CurrentPetName));
        OnPropertyChanged(nameof(HasRemovedReactions));
        OnPropertyChanged(nameof(HasPets));
    }

    private void RefreshAssetLists()
    {
        RefreshPacks();
        RefreshCustomPetGroups();
        RefreshReactionGroups();
    }

    private bool MatchesSearch(params string?[] fields)
    {
        var query = AssetSearchText.Trim();
        if (query.Length == 0)
        {
            return true;
        }

        foreach (var field in fields)
        {
            if (!string.IsNullOrEmpty(field) && field.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void RefreshPacks()
    {
        Packs.Clear();
        foreach (var (manifest, _) in _manager.LoadPacks())
        {
            var reactionCount = manifest.Pets.Sum(p => p.Reactions.Count);
            var detail = $"v{manifest.Version}";
            if (!string.IsNullOrWhiteSpace(manifest.Author))
            {
                detail += $" · {manifest.Author}";
            }

            detail += $" · {manifest.Pets.Count} 个形象 / {reactionCount} 个动作";
            if (!string.IsNullOrWhiteSpace(manifest.Description))
            {
                detail += $" · {manifest.Description}";
            }

            var name = string.IsNullOrWhiteSpace(manifest.Name) ? manifest.Id : manifest.Name;
            if (!MatchesSearch(name, manifest.Id, manifest.Author, manifest.Description, manifest.Version))
            {
                continue;
            }

            Packs.Add(new PackOptionViewModel
            {
                Id = manifest.Id,
                Name = name,
                DetailText = detail,
            });
        }
    }

    private void RefreshCustomPetGroups()
    {
        CustomPetGroups.Clear();
        var groups = new Dictionary<string, PetGroupViewModel>(StringComparer.Ordinal);
        foreach (var pet in _library.Pets)
        {
            if (pet.Group != "自定义")
            {
                continue;
            }

            var meta = pet.IdleFrames.Count > 1 ? $"{pet.IdleFrames.Count} 帧动画" : "静态形象";
            if (!MatchesSearch(pet.Name, pet.Id, pet.Group, meta))
            {
                continue;
            }

            var groupName = string.IsNullOrWhiteSpace(pet.Group) ? "自定义" : pet.Group;
            if (!groups.TryGetValue(groupName, out var group))
            {
                group = new PetGroupViewModel(groupName);
                groups[groupName] = group;
                CustomPetGroups.Add(group);
            }

            group.Items.Add(new PetOptionViewModel
            {
                Id = pet.Id,
                Name = string.IsNullOrWhiteSpace(pet.Name) ? pet.Id : pet.Name,
                Group = pet.Group,
                Badge = pet.Badge,
                Meta = meta,
                Preview = pet.PreviewImage,
                IsSelected = pet.Id == _selectedPetId,
            });
        }
    }

    private void RefreshReactionGroups()
    {
        ReactionGroups.Clear();
        var pet = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
        if (pet == null)
        {
            return;
        }

        var expandGroups = !string.IsNullOrWhiteSpace(AssetSearchText);
        var builtinGroup = new ReactionGroupViewModel("内置动作", expandGroups);
        var customGroup = new ReactionGroupViewModel("自定义动作", expandGroups);
        foreach (var reaction in pet.Reactions)
        {
            var isCustom = IsCustomReactionId(reaction.Id);
            var kind = reaction.OverrideFrames == null && reaction.OverrideSequence == null
                ? "动作效果"
                : reaction.OverrideFrames is { Count: 1 } && reaction.OverrideSequence == null
                    ? "静态图片"
                    : reaction.OverrideSequence != null
                        ? $"动图 · {reaction.OverrideSequence.FrameCount} 帧"
                        : $"动图 · {reaction.OverrideFrames?.Count ?? 0} 帧";
            var detail = $"{(isCustom ? "自定义" : "内置")} · {kind}";
            if (!MatchesSearch(reaction.Name, reaction.Id, detail))
            {
                continue;
            }

            System.Windows.Media.ImageSource? preview = null;
            try
            {
                preview = reaction.OverrideFrames is { Count: > 0 } frames
                    ? frames[0].Image
                    : reaction.OverrideSequence?.LoadFrame(0)?.Image;
            }
            catch
            {
                // 缩略图读取失败时回退到形象预览
            }

            preview ??= pet.PreviewImage;
            var target = isCustom ? customGroup : builtinGroup;
            target.Items.Add(new ReactionOptionViewModel(_settings, reaction.Id, reaction.Name, detail, isCustom, preview));
        }

        if (builtinGroup.Count > 0)
        {
            ReactionGroups.Add(builtinGroup);
        }

        if (customGroup.Count > 0)
        {
            ReactionGroups.Add(customGroup);
        }
    }

    partial void OnWanderEnabledChanged(bool value)
    {
        _settings.Current.WanderEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnWanderSpeedChanged(double value)
    {
        _settings.Current.WanderSpeed = value;
        _settings.ApplyChange();
    }

    partial void OnDisplayHeightChanged(double value)
    {
        _settings.Current.DisplayHeight = value;
        _settings.ApplyChange();
    }

    partial void OnFpsChanged(double value)
    {
        _settings.Current.Fps = value;
        _settings.ApplyChange();
    }

    partial void OnGpuAccelerationEnabledChanged(bool value)
    {
        if (_settings.Current.GpuAccelerationEnabled == value)
        {
            return;
        }

        _settings.Current.GpuAccelerationEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnAutoStartChanged(bool value)
    {
        _autoStartService.SetEnabled(value);
    }

    partial void OnSoundEnabledChanged(bool value)
    {
        _settings.Current.SoundEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnParticlesEnabledChanged(bool value)
    {
        _settings.Current.ParticlesEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnAutoInteractEnabledChanged(bool value)
    {
        _settings.Current.AutoInteractEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnAutoRotateEnabledChanged(bool value)
    {
        _settings.Current.AutoRotateEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnAutoDockEnabledChanged(bool value)
    {
        _settings.Current.AutoDockEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnHideOnFullscreenEnabledChanged(bool value)
    {
        _settings.Current.HideOnFullscreenEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnAutoDockDelaySecondsChanged(double value)
    {
        _settings.Current.AutoDockDelaySeconds = value;
        _settings.ApplyChange();
    }

    partial void OnBubbleEnabledChanged(bool value)
    {
        _settings.Current.BubbleEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnBubbleLinesTextChanged(string value)
    {
        _settings.Current.BubbleLines = value
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        _settings.ApplyChange();
    }

    partial void OnBubbleChanceChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 0, 100);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _bubbleChance = clamped;
            OnPropertyChanged(nameof(BubbleChance));
        }

        if (Math.Abs(_settings.Current.BubbleChance - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.BubbleChance = clamped;
        _settings.ApplyChange();
    }

    partial void OnBubbleSecondsChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value, 1), 1.0, 8.0);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _bubbleSeconds = clamped;
            OnPropertyChanged(nameof(BubbleSeconds));
        }

        if (Math.Abs(_settings.Current.BubbleSeconds - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.BubbleSeconds = clamped;
        _settings.ApplyChange();
    }

    partial void OnImportSuccessBubbleEnabledChanged(bool value)
    {
        if (_settings.Current.ImportSuccessBubbleEnabled == value)
        {
            return;
        }

        _settings.Current.ImportSuccessBubbleEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnImportSuccessTextChanged(string value)
    {
        value ??= "";
        if (value.Length > 30)
        {
            value = value[..30];
            _importSuccessText = value;
            OnPropertyChanged(nameof(ImportSuccessText));
        }

        if (_settings.Current.ImportSuccessText == value)
        {
            return;
        }

        _settings.Current.ImportSuccessText = value;
        _settings.ApplyChange();
    }

    partial void OnAutoRotateSecondsChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 5, 120);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _autoRotateSeconds = clamped;
            OnPropertyChanged(nameof(AutoRotateSeconds));
        }

        if (Math.Abs(_settings.Current.AutoRotateSeconds - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.AutoRotateSeconds = clamped;
        _settings.ApplyChange();
    }

    partial void OnParticleAmountChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value, 1), 0.5, 2.0);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _particleAmount = clamped;
            OnPropertyChanged(nameof(ParticleAmount));
        }

        if (Math.Abs(_settings.Current.ParticleAmount - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.ParticleAmount = clamped;
        _settings.ApplyChange();
    }

    partial void OnRememberPositionChanged(bool value)
    {
        if (_settings.Current.RememberPosition == value)
        {
            return;
        }

        _settings.Current.RememberPosition = value;
        _settings.ApplyChange();
    }

    partial void OnLookFollowEnabledChanged(bool value)
    {
        if (_settings.Current.LookFollowEnabled == value)
        {
            return;
        }

        _settings.Current.LookFollowEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnEdgeActionEnabledChanged(bool value)
    {
        if (_settings.Current.EdgeActionEnabled == value)
        {
            return;
        }

        _settings.Current.EdgeActionEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnStatsEnabledChanged(bool value)
    {
        if (_settings.Current.StatsEnabled == value)
        {
            return;
        }

        _settings.Current.StatsEnabled = value;
        _settings.ApplyChange();
        _statsService.NotifyChanged();
    }

    partial void OnRemindersMutedChanged(bool value)
    {
        if (_settings.Current.RemindersMuted == value)
        {
            return;
        }

        _settings.Current.RemindersMuted = value;
        _settings.ApplyChange();
    }

    partial void OnTrayNotifyWhenHiddenChanged(bool value)
    {
        if (_settings.Current.TrayNotifyWhenHidden == value)
        {
            return;
        }

        _settings.Current.TrayNotifyWhenHidden = value;
        _settings.ApplyChange();
    }

    partial void OnSnoozeMinutesChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value <= 0 ? 5 : value), 1, 30);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _snoozeMinutes = clamped;
            OnPropertyChanged(nameof(SnoozeMinutes));
        }

        if (Math.Abs(_settings.Current.SnoozeMinutes - clamped) <= 0.001)
        {
            return;
        }

        _settings.Current.SnoozeMinutes = clamped;
        _settings.ApplyChange();
    }

    partial void OnQuietHoursEnabledChanged(bool value)
    {
        if (_settings.Current.QuietHoursEnabled == value)
        {
            return;
        }

        _settings.Current.QuietHoursEnabled = value;
        _settings.ApplyChange();
    }

    partial void OnQuietStartChanged(string value)
    {
        value ??= "";
        if (value.Length > 5)
        {
            value = value[..5];
            _quietStart = value;
            OnPropertyChanged(nameof(QuietStart));
        }

        if (_settings.Current.QuietStart == value)
        {
            return;
        }

        _settings.Current.QuietStart = value;
        _settings.ApplyChange();
    }

    partial void OnQuietEndChanged(string value)
    {
        value ??= "";
        if (value.Length > 5)
        {
            value = value[..5];
            _quietEnd = value;
            OnPropertyChanged(nameof(QuietEnd));
        }

        if (_settings.Current.QuietEnd == value)
        {
            return;
        }

        _settings.Current.QuietEnd = value;
        _settings.ApplyChange();
    }

    partial void OnAutoBackupEnabledChanged(bool value)
    {
        if (_settings.Current.AutoBackupEnabled == value)
        {
            return;
        }

        _settings.Current.AutoBackupEnabled = value;
        _settings.ApplyChange();
        RefreshBackupSummary();
    }

    partial void OnAutoBackupKeepCountChanged(int value)
    {
        var clamped = Math.Clamp(value, 1, 20);
        if (clamped != value)
        {
            AutoBackupKeepCount = clamped;
            return;
        }

        if (_settings.Current.AutoBackupKeepCount == clamped)
        {
            return;
        }

        _settings.Current.AutoBackupKeepCount = clamped;
        _settings.ApplyChange();
        _autoBackupService.Prune();
        RefreshBackupSummary();
    }

    partial void OnAutoCheckUpdateChanged(bool value)
    {
        if (_settings.Current.AutoCheckUpdate == value)
        {
            return;
        }

        _settings.Current.AutoCheckUpdate = value;
        _settings.ApplyChange();
    }

    partial void OnThemeModeChanged(AppThemeMode value)
    {
        if (_settings.Current.Theme == value)
        {
            return;
        }

        _settings.Current.Theme = value;
        _settings.ApplyChange();
    }

    partial void OnAccentColorChanged(string value)
    {
        if (string.Equals(_settings.Current.AccentColor, value, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _settings.Current.AccentColor = value;
        _settings.ApplyChange();
        RefreshAccentSelection();
    }

    partial void OnMasterVolumeChanged(double value)
    {
        var clamped = Math.Clamp(Math.Round(value), 0, 100);
        if (Math.Abs(clamped - value) > 0.001)
        {
            _masterVolume = clamped;
            OnPropertyChanged(nameof(MasterVolume));
        }

        var sounds = _settings.Current.Sounds;
        if (Math.Abs(sounds.MasterVolume - clamped) <= 0.001)
        {
            return;
        }

        sounds.MasterVolume = clamped;
        _settings.ApplyChange();
    }

    [RelayCommand]
    private void SetAccent(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return;
        }

        AccentColor = hex.Trim().ToUpperInvariant();
    }

    [RelayCommand]
    private async Task ExportStatsCsv()
    {
        var path = _dialogs.SaveCsvFile($"DesktopPet-Stats-{DateTime.Now:yyyyMMdd}.csv");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var count = _statsService.ExportCsv(path, 30);
            StatusMessage = $"已导出统计（最近 {count} 天）：{path}";
            LogService.Info($"导出统计 CSV：{path}，天数={count}");
            MessageBox.Show($"统计已导出到：\n{path}\n\n可直接用 Excel 打开。", "导出统计", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出统计失败", ex);
        }
    }

    [RelayCommand]
    private void OpenStats()
    {
        _openStats?.Invoke();
    }

    [RelayCommand]
    private void BackupNow()
    {
        try
        {
            var path = _autoBackupService.Create();
            RefreshBackupSummary();
            StatusMessage = $"已创建自动备份：{Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            ShowError("创建自动备份失败", ex);
        }
    }

    [RelayCommand]
    private void OpenBackupFolder()
    {
        OpenFolderSafe(() => _autoBackupService.BackupDirectory);
    }

    [RelayCommand]
    private void RestoreAutoBackup()
    {
        var latest = _autoBackupService.Latest;
        var path = _dialogs.PickBackupFile(_autoBackupService.BackupDirectory);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (latest != null && Path.GetFullPath(path) == Path.GetFullPath(latest.Path))
        {
            var confirmLatest = MessageBox.Show(
                $"确定从最近的自动备份恢复吗？\n备份时间：{latest.TimeText}\n\n恢复会覆盖当前设置与统计（自动备份不包含素材）。",
                "恢复自动备份",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirmLatest != MessageBoxResult.Yes)
            {
                return;
            }
        }

        RestoreBackupFromPath(path);
    }

    [RelayCommand]
    private void ExportSettingsOnly()
    {
        var defaultName = $"DesktopPet-Settings-{DateTime.Now:yyyyMMdd-HHmm}.zip";
        var path = _dialogs.SaveZipFile(defaultName, "导出设置（轻量）");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            _backupService.ExportSettingsOnly(path);
            StatusMessage = $"已导出设置（轻量）：{path}";
            LogService.Info($"导出轻量设置：{path}");
            MessageBox.Show($"已导出设置与统计（不含素材）：\n{path}", "导出设置", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出设置失败", ex);
        }
    }

    [RelayCommand]
    private void ExportDiagnostic()
    {
        var defaultName = $"DesktopPet-Diag-{DateTime.Now:yyyyMMdd-HHmm}.zip";
        var path = _dialogs.SaveZipFile(defaultName, "导出诊断包");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            _diagnosticService.Export(path);
            StatusMessage = $"已导出诊断包：{path}";
            MessageBox.Show($"诊断包已导出到：\n{path}\n\n包含最近日志、脱敏后的设置与统计摘要，可直接附在问题反馈中。", "导出诊断包", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出诊断包失败", ex);
        }
    }

    partial void OnAssetSearchTextChanged(string value)
    {
        RefreshAssetLists();
        OnPropertyChanged(nameof(HasAssetSearch));
    }

    public bool HasAssetSearch => !string.IsNullOrWhiteSpace(AssetSearchText);

    [RelayCommand]
    private void ClearAssetSearch()
    {
        AssetSearchText = "";
    }

    partial void OnPacksExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(PacksExpandText));
    }

    private void RefreshStats()
    {
        TodayWaterCount = _statsService.TodayReminderCount(ReminderCategory.Water);
        TodaySitCount = _statsService.TodayReminderCount(ReminderCategory.Sit);
        TodayEyeCount = _statsService.TodayReminderCount(ReminderCategory.Eye);
        TodayStretchCount = _statsService.TodayReminderCount(ReminderCategory.Stretch);
    }

    [RelayCommand]
    private void SnoozeLastReminder()
    {
        if (!_reminderService.SnoozeLast())
        {
            StatusMessage = "当前没有可稍后提醒的提醒";
            return;
        }

        var minutes = Math.Clamp(Math.Round(_settings.Current.SnoozeMinutes), 1, 30);
        StatusMessage = $"已设置稍后提醒：{minutes:F0} 分钟后再次提醒";
        LogService.Info($"稍后提醒：{minutes:F0} 分钟后");
    }

    [RelayCommand]
    private void AddPresetReminder(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        var preset = ReminderDefinition.CreatePreset(key);
        if (preset == null)
        {
            return;
        }

        var existing = _settings.Current.Reminders.FirstOrDefault(r => r.Id == preset.Id);
        if (existing != null)
        {
            StatusMessage = $"已存在提醒：{existing.Name}，可直接在列表中修改";
            return;
        }

        if (_settings.Current.Reminders.Count >= 20)
        {
            StatusMessage = "最多添加 20 条提醒";
            return;
        }

        _settings.Current.Reminders.Add(preset);
        Reminders.Add(new ReminderOptionViewModel(_settings, preset) { IsExpanded = true });
        _settings.ApplyChange();
        StatusMessage = $"已添加提醒：{preset.Name}（默认关闭，打开开关并设置间隔后生效）";
    }

    [RelayCommand]
    private void TogglePacks()
    {
        PacksExpanded = !PacksExpanded;
    }

    [RelayCommand]
    private void ClearStats()
    {
        var confirm = MessageBox.Show(
            "确定清空所有专注与提醒统计吗？该操作不可恢复。",
            "清空统计",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _statsService.ClearAll();
        StatusMessage = "已清空专注与提醒统计";
        LogService.Info("已清空统计");
    }

    [RelayCommand]
    private void ResetPosition()
    {
        _resetPetPosition?.Invoke();
        StatusMessage = "已将桌宠移回默认位置";
    }

    private void SetDockMode(DockMode mode)
    {
        var current = _settings.Current;
        if (current.DockMode == mode)
        {
            return;
        }

        current.DockMode = mode;
        _settings.ApplyChange();
        NotifyDockProperties();
        StatusMessage = mode == DockMode.Edge
            ? "自动归位方式已切换为：贴屏幕边缘"
            : HasSavedDockArea()
                ? "自动归位方式已切换为：自选停靠区"
                : "自动归位方式已切换为：自选停靠区（请先把桌宠拖到目标位置，再点击「以当前位置为停靠区」）";
        LogService.Info($"自动归位方式切换为：{mode}");
    }

    private void NotifyDockProperties()
    {
        OnPropertyChanged(nameof(DockEdgeSelected));
        OnPropertyChanged(nameof(DockCustomSelected));
        OnPropertyChanged(nameof(IsCustomDockMode));
        OnPropertyChanged(nameof(DockAreaStatus));
    }

    private bool HasSavedDockArea()
    {
        return _settings.Current.DockAreaX is double x && _settings.Current.DockAreaY is double y &&
               !double.IsNaN(x) && !double.IsNaN(y) && !double.IsInfinity(x) && !double.IsInfinity(y);
    }

    private static bool IsDockAreaOnVirtualScreen(double x, double y)
    {
        var vLeft = SystemParameters.VirtualScreenLeft;
        var vTop = SystemParameters.VirtualScreenTop;
        var vRight = vLeft + SystemParameters.VirtualScreenWidth;
        var vBottom = vTop + SystemParameters.VirtualScreenHeight;
        return x >= vLeft + 24 && x <= vRight - 24 && y >= vTop + 24 && y <= vBottom - 24;
    }

    private string BuildDockAreaStatus()
    {
        if (!HasSavedDockArea())
        {
            return "尚未设置停靠区：先把桌宠拖到想要停留的位置，再点击下方按钮保存；未设置时不会自动归位。";
        }

        var x = _settings.Current.DockAreaX!.Value;
        var y = _settings.Current.DockAreaY!.Value;
        if (!IsDockAreaOnVirtualScreen(x, y))
        {
            return $"已保存的停靠区 ({x:F0}, {y:F0}) 不在当前屏幕范围内（可能更换了显示器），请重新设置。";
        }

        return $"当前停靠区：桌宠中心 ({x:F0}, {y:F0})。待机后会自动回到这里；开启自由活动时只在停靠区内小范围活动。";
    }

    [RelayCommand]
    private void SetDockArea()
    {
        var point = _captureDockArea?.Invoke();
        if (point is not Point center)
        {
            StatusMessage = "无法获取桌宠当前位置，请确认桌宠窗口已正常创建";
            return;
        }

        var s = _settings.Current;
        s.DockMode = DockMode.Custom;
        s.DockAreaX = Math.Round(center.X, 1);
        s.DockAreaY = Math.Round(center.Y, 1);
        _settings.ApplyChange();
        NotifyDockProperties();
        StatusMessage = $"已保存自选停靠区：桌宠中心 ({center.X:F0}, {center.Y:F0})，待机后会自动回到这里";
        LogService.Info($"设置自选停靠区：center=({center.X:F0}, {center.Y:F0})");
    }

    [RelayCommand]
    private void ClearDockArea()
    {
        var s = _settings.Current;
        s.DockAreaX = null;
        s.DockAreaY = null;
        _settings.ApplyChange();
        NotifyDockProperties();
        StatusMessage = "已清除自选停靠区，请重新拖到目标位置后设置";
        LogService.Info("已清除自选停靠区");
    }

    [RelayCommand]
    private void PreviewSound(SoundSlotViewModel? slot)
    {
        if (slot == null)
        {
            return;
        }

        _soundService.PreviewSlot(slot.Slot);
        StatusMessage = $"试听：{slot.Title}";
    }

    [RelayCommand]
    private void ImportSound(SoundSlotViewModel? slot)
    {
        if (slot == null)
        {
            return;
        }

        var path = _dialogs.PickAudioFile();
        if (path == null)
        {
            return;
        }

        try
        {
            _soundService.Stop();
            _soundService.Assets.Import(slot.Slot, path);
            slot.Refresh();
            StatusMessage = $"已导入{slot.Title}：{Path.GetFileName(path)}";
            LogService.Info($"导入自定义音效：{slot.Title}，文件={Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            ShowError("导入音频失败", ex);
        }
    }

    [RelayCommand]
    private void ResetSound(SoundSlotViewModel? slot)
    {
        if (slot == null)
        {
            return;
        }

        _soundService.Stop();
        _soundService.Assets.Reset(slot.Slot);
        slot.Refresh();
        StatusMessage = $"已恢复默认：{slot.Title}";
        LogService.Info($"恢复默认音效：{slot.Title}");
    }

    public void CaptureHotkey(HotkeyOptionViewModel item, Key key, ModifierKeys modifiers)
    {
        if (!HotkeyService.TryBuildGesture(modifiers, key, out var gesture))
        {
            StatusMessage = "快捷键需至少包含 Ctrl / Alt / Shift / Win 之一，且不支持该按键";
            return;
        }

        item.SetGesture(gesture, true);
    }

    [RelayCommand]
    private void ClearHotkey(HotkeyOptionViewModel? item)
    {
        if (item == null)
        {
            return;
        }

        item.SetGesture("", false);
    }

    [RelayCommand]
    private void ExportCustomPet(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var pet = _library.Pets.FirstOrDefault(p => p.Id == id && p.Group == "自定义");
        if (pet == null)
        {
            StatusMessage = "只能导出单独导入的自定义形象";
            return;
        }

        var path = _dialogs.SaveZipFile($"{SanitizeFileName(pet.Name)}-PetPack.zip");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var result = _exportService.ExportCustomPet(id, path);
            StatusMessage = $"已导出素材包：{result.Name}（含 {result.ReactionCount} 个动作）";
            LogService.Info($"导出自定义形象：id={id}，zip={path}，动作={result.ReactionCount}");
            MessageBox.Show($"素材包已导出到：\n{path}\n\n可在任意电脑的「素材」页重新导入。", "导出素材包", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出素材包失败", ex);
        }
    }

    [RelayCommand]
    private void ExportCustomReaction(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var pet = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
        var reaction = pet?.Reactions.FirstOrDefault(r => r.Id == id);
        if (reaction == null || !IsCustomReactionId(reaction.Id))
        {
            StatusMessage = "只能导出单独导入的自定义动作";
            return;
        }

        var path = _dialogs.SaveZipFile($"{SanitizeFileName(reaction.Name)}-Action.zip");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var result = _exportService.ExportCustomReaction(id, path);
            StatusMessage = $"已导出动作素材包：{result.Name}";
            LogService.Info($"导出自定义动作：id={id}，zip={path}");
            MessageBox.Show($"动作素材包已导出到：\n{path}\n\n若目标是内置 / 素材包形象，导入时需电脑上已有同一形象；若目标是自定义形象，导出包会附带其基础帧。", "导出动作", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出动作失败", ex);
        }
    }

    [RelayCommand]
    private void CheckAssets()
    {
        AssetCheckReport report;
        try
        {
            report = _checkService.Check();
        }
        catch (Exception ex)
        {
            ShowError("检查素材失败", ex);
            return;
        }

        var sb = new StringBuilder();
        if (report.Issues.Count == 0)
        {
            sb.AppendLine("未发现损坏或缺帧的素材。");
        }
        else
        {
            sb.AppendLine($"发现 {report.Issues.Count} 个问题：");
            foreach (var issue in report.Issues.Take(12))
            {
                sb.AppendLine($"· {issue.Location}：{issue.Message}");
            }

            if (report.Issues.Count > 12)
            {
                sb.AppendLine($"… 其余 {report.Issues.Count - 12} 项详见运行日志");
            }
        }

        sb.AppendLine($"缓存占用：{FormatSize(report.CacheBytes)}");
        LogService.Info($"素材检查：问题={report.Issues.Count}，可清理目录={report.DeletableCount}，缓存={FormatSize(report.CacheBytes)}");

        if (!report.HasCleanable)
        {
            MessageBox.Show(sb.ToString(), "检查素材", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusMessage = report.Issues.Count == 0 ? "素材检查通过" : $"素材检查发现 {report.Issues.Count} 个问题（无自动清理项）";
            return;
        }

        sb.AppendLine();
        sb.AppendLine("是否清理损坏 / 孤立的素材目录并清空缓存？（不会删除正常的素材包、自定义形象与动作）");
        var confirm = MessageBox.Show(sb.ToString(), "检查素材", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            StatusMessage = "已取消清理素材";
            return;
        }

        var deleted = _checkService.Clean(report);
        _manager.Initialize();
        _settings.ApplyChange();
        RebuildCollections();
        _onAssetsChanged?.Invoke();
        StatusMessage = $"已清理 {deleted} 个无效目录并清空缓存";
        LogService.Info($"素材清理完成：删除目录={deleted}");
    }

    private static bool IsCustomReactionId(string id)
    {
        return id.StartsWith("custom-react-", StringComparison.Ordinal) ||
               id.StartsWith("custom.", StringComparison.Ordinal);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = string.Concat(name.Select(ch => invalid.Contains(ch) ? '_' : ch)).Trim();
        return string.IsNullOrEmpty(cleaned) ? "DesktopPet" : cleaned;
    }

    private static string FormatSize(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:F1} KB";
        }

        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }

    [RelayCommand]
    private void AddReminder()
    {
        if (_settings.Current.Reminders.Count >= 20)
        {
            StatusMessage = "最多添加 20 条提醒";
            return;
        }

        var definition = new ReminderDefinition
        {
            Name = "新提醒",
            Enabled = false,
            Type = ReminderType.Interval,
            IntervalMinutes = 30,
            TimeText = "09:00",
            Message = "休息一下吧～",
            Style = ReminderStyle.General,
            Sound = true,
        };
        _settings.Current.Reminders.Add(definition);
        var option = new ReminderOptionViewModel(_settings, definition) { IsExpanded = true };
        Reminders.Add(option);
        _settings.ApplyChange();
        StatusMessage = "已添加提醒，打开开关并设置时间后生效";
    }

    [RelayCommand]
    private void DeleteReminder(ReminderOptionViewModel? option)
    {
        if (option == null)
        {
            return;
        }

        _settings.Current.Reminders.Remove(option.Definition);
        Reminders.Remove(option);
        _settings.ApplyChange();
        StatusMessage = $"已删除提醒：{option.Name}";
    }

    [RelayCommand]
    private void TestReminder(ReminderOptionViewModel? option)
    {
        if (option == null)
        {
            return;
        }

        _previewReminder?.Invoke(option.Definition);
        StatusMessage = $"已测试提醒：{option.Name}";
    }

    [RelayCommand]
    private void ImportParticleImage(ParticleOptionViewModel? option)
    {
        if (option == null)
        {
            return;
        }

        var path = _dialogs.PickImageFile();
        if (path == null)
        {
            return;
        }

        try
        {
            _particleAssets.ImportImage(option.Kind, path);
            option.RefreshPreview();
            StatusMessage = $"已导入自定义粒子：{option.Name}";
            LogService.Info($"导入自定义粒子：{option.Kind}，文件={Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            ShowError("导入粒子图片失败", ex);
        }
    }

    [RelayCommand]
    private void ResetParticleImage(ParticleOptionViewModel? option)
    {
        if (option == null)
        {
            return;
        }

        _particleAssets.ResetImage(option.Kind);
        option.RefreshPreview();
        StatusMessage = $"已恢复内置粒子：{option.Name}";
    }

    [RelayCommand]
    private void SelectPet(string? id)
    {
        if (string.IsNullOrEmpty(id) || !Pets.Any(p => p.Id == id))
        {
            return;
        }

        SelectedPetId = id;
    }

    [RelayCommand]
    private void SetDisplayHeight(string? value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            DisplayHeight = Math.Clamp(parsed, 100, 400);
        }
    }

    [RelayCommand]
    private void SetFps(string? value)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            Fps = Math.Clamp(parsed, 8, 30);
        }
    }

    [RelayCommand]
    private void ImportPack()
    {
        var path = _dialogs.PickZipFile();
        if (path == null)
        {
            return;
        }

        ImportPackFromPath(path);
    }

    public bool ImportPackFromPath(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到素材包文件", path);
            }

            var info = PackService.TryReadPackInfo(path);
            if (info != null && !string.IsNullOrWhiteSpace(info.Id))
            {
                var existing = _manager.LoadPacks().FirstOrDefault(p => p.Manifest.Id == info.Id);
                if (existing.Manifest != null)
                {
                    var oldVersion = string.IsNullOrWhiteSpace(existing.Manifest.Version) ? "?" : existing.Manifest.Version;
                    var newVersion = string.IsNullOrWhiteSpace(info.Version) ? "?" : info.Version;
                    var oldName = string.IsNullOrWhiteSpace(existing.Manifest.Name) ? info.Id : existing.Manifest.Name;
                    var newName = string.IsNullOrWhiteSpace(info.Name) ? oldName : info.Name;
                    string prompt;
                    if (TryParseVersion(newVersion, out var nv) && TryParseVersion(oldVersion, out var ov) && nv > ov)
                    {
                        prompt = $"检测到素材包「{newName}」有新版本：v{oldVersion} → v{newVersion}。\n\n是否用新版本覆盖导入？";
                    }
                    else if (TryParseVersion(newVersion, out nv) && TryParseVersion(oldVersion, out ov) && nv < ov)
                    {
                        prompt = $"已安装素材包「{oldName}」v{oldVersion}，压缩包版本为 v{newVersion}（更低）。\n\n继续导入会覆盖现有版本，是否继续？";
                    }
                    else
                    {
                        prompt = $"已安装相同 ID 的素材包「{oldName}」（现有 v{oldVersion}，压缩包 v{newVersion}）。\n\n继续导入会覆盖现有版本，是否继续？";
                    }

                    var confirm = MessageBox.Show(prompt, "素材包版本检查", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (confirm != MessageBoxResult.Yes)
                    {
                        StatusMessage = "已取消导入素材包";
                        LogService.Info($"取消导入素材包：id={info.Id}，现有 v{oldVersion}，压缩包 v{newVersion}");
                        return false;
                    }
                }
            }

            var packId = _manager.ImportPack(path);
            _settings.ApplyChange();
            RebuildCollections();
            var name = Packs.FirstOrDefault(p => p.Id == packId)?.Name ?? "素材包";
            var versionText = info != null && !string.IsNullOrWhiteSpace(info.Version) ? $"（v{info.Version}）" : "";
            StatusMessage = $"已导入素材包：{name}{versionText}";
            LogService.Info($"导入素材包（界面流程）：id={packId}，版本={info?.Version ?? "未知"}，文件={Path.GetFileName(path)}");
            _onAssetsChanged?.Invoke();
            return true;
        }
        catch (Exception ex)
        {
            ShowError("导入素材包失败", ex);
            return false;
        }
    }

    private static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return Version.TryParse(text.Trim().TrimStart('v', 'V'), out version!);
    }

    public bool RunAdvancedImport(AdvancedPackRequest request)
    {
        try
        {
            var result = _advancedPackBuilder.Build(request);
            _settings.ApplyChange();
            RebuildCollections();
            StatusMessage = result.ZipPath == null
                ? $"已高级导入形象：{result.PackName}（{result.FrameCount} 张基础帧，{result.ReactionCount} 个动作）"
                : $"已高级导入形象：{result.PackName}，并导出素材包：{result.ZipPath}";
            LogService.Info($"高级导入完成：pack={result.PackId}，名称={result.PackName}，基础帧={result.FrameCount}，动作={result.ReactionCount}，zip={result.ZipPath ?? "无"}");
            _onAssetsChanged?.Invoke();
            return true;
        }
        catch (Exception ex)
        {
            ShowError("高级导入失败", ex);
            return false;
        }
    }

    [RelayCommand]
    private void DeletePack(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var pack = Packs.FirstOrDefault(p => p.Id == id);
        if (pack == null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"确定删除素材包「{pack.Name}」吗？\n其中的形象和动作将一并移除。",
            "删除素材包",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        _manager.DeletePack(id);
        _settings.ApplyChange();
        RebuildCollections();
        StatusMessage = $"已删除素材包：{pack.Name}";
        _onAssetsChanged?.Invoke();
    }

    [RelayCommand]
    private void ImportPet()
    {
        var path = _dialogs.PickImageFile();
        if (path == null)
        {
            return;
        }

        ImportPetFromPath(path);
    }

    [RelayCommand]
    private void ImportPets()
    {
        var paths = _dialogs.PickImageFiles();
        if (paths == null || paths.Length == 0)
        {
            return;
        }

        ImportPetsFromPaths(paths);
    }

    public bool ImportPetsFromPaths(IEnumerable<string> paths)
    {
        var ok = 0;
        var failed = 0;
        string? firstId = null;
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                failed++;
                continue;
            }

            try
            {
                var id = _manager.ImportPet(path);
                firstId ??= id;
                ok++;
            }
            catch (Exception ex)
            {
                failed++;
                LogService.Warn($"批量导入形象失败：文件={Path.GetFileName(path)}，原因={ex.Message}");
            }
        }

        if (ok == 0)
        {
            StatusMessage = failed > 0 ? $"批量导入失败：{failed} 个文件无法导入（详见日志）" : "没有可导入的文件";
            if (failed > 0)
            {
                MessageBox.Show("选中的文件都无法作为自定义形象导入，请确认是有效的 PNG / JPG / BMP / GIF 图片。", "批量导入形象", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return false;
        }

        if (firstId != null)
        {
            _selectedPetId = firstId;
            _settings.Current.SelectedPetId = firstId;
            OnPropertyChanged(nameof(SelectedPetId));
        }

        _settings.ApplyChange();
        RebuildCollections();
        _onAssetsChanged?.Invoke();
        StatusMessage = failed == 0
            ? $"已批量导入 {ok} 个自定义形象"
            : $"已导入 {ok} 个自定义形象，{failed} 个失败（详见日志）";
        LogService.Info($"批量导入自定义形象：成功={ok}，失败={failed}");
        return true;
    }

    public bool ImportPetFromPath(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("找不到图片或 GIF 文件", path);
            }

            var id = _manager.ImportPet(path);
            _selectedPetId = id;
            _settings.Current.SelectedPetId = id;
            OnPropertyChanged(nameof(SelectedPetId));
            _settings.ApplyChange();
            RebuildCollections();
            var name = _library.Pets.FirstOrDefault(p => p.Id == id)?.Name ?? "自定义形象";
            StatusMessage = $"已导入自定义形象：{name}";
            _onAssetsChanged?.Invoke();
            return true;
        }
        catch (Exception ex)
        {
            ShowError("导入形象失败", ex);
            return false;
        }
    }

    public bool ImportDroppedFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return false;
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".zip")
        {
            return ImportPackFromPath(path);
        }

        if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif")
        {
            return ImportPetFromPath(path);
        }

        return false;
    }

    [RelayCommand]
    private void ImportReaction()
    {
        if (_library.Pets.Count == 0)
        {
            MessageBox.Show("请先导入素材包或自定义形象，再为其添加点击动作。", "导入动作", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var path = _dialogs.PickImageFile();
        if (path == null)
        {
            return;
        }

        try
        {
            var petName = CurrentPetName;
            _manager.ImportReaction(path, _selectedPetId);
            _settings.ApplyChange();
            RebuildCollections();
            StatusMessage = $"已为「{petName}」导入自定义动作";
            _onAssetsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            ShowError("导入动作失败", ex);
        }
    }

    [RelayCommand]
    private void ImportReactions()
    {
        if (_library.Pets.Count == 0)
        {
            MessageBox.Show("请先导入素材包或自定义形象，再为其添加点击动作。", "批量导入动作", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var paths = _dialogs.PickImageFiles();
        if (paths == null || paths.Length == 0)
        {
            return;
        }

        ImportReactionsFromPaths(paths);
    }

    [RelayCommand]
    private void ImportReactionFolder()
    {
        if (_library.Pets.Count == 0)
        {
            MessageBox.Show("请先导入素材包或自定义形象，再为其添加点击动作。", "从文件夹导入动作", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var folder = _dialogs.PickFolder("选择包含动作图片 / GIF 的文件夹（只取该文件夹内的图片）");
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        try
        {
            var files = Directory.GetFiles(folder)
                .Where(f => IsImageFile(f))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (files.Length == 0)
            {
                StatusMessage = "该文件夹内没有 PNG / JPG / BMP / GIF 图片";
                return;
            }

            ImportReactionsFromPaths(files);
        }
        catch (Exception ex)
        {
            ShowError("读取动作文件夹失败", ex);
        }
    }

    private static bool IsImageFile(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif";
    }

    public bool ImportReactionsFromPaths(IEnumerable<string> paths)
    {
        var ok = 0;
        var failed = 0;
        var petName = CurrentPetName;
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                failed++;
                continue;
            }

            try
            {
                _manager.ImportReaction(path, _selectedPetId);
                ok++;
            }
            catch (Exception ex)
            {
                failed++;
                LogService.Warn($"批量导入动作失败：文件={Path.GetFileName(path)}，原因={ex.Message}");
            }
        }

        if (ok == 0)
        {
            StatusMessage = failed > 0 ? $"批量导入动作失败：{failed} 个文件无法导入（详见日志）" : "没有可导入的文件";
            if (failed > 0)
            {
                MessageBox.Show("选中的文件都无法作为动作导入，请确认是有效的 PNG / JPG / BMP / GIF 图片。", "批量导入动作", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return false;
        }

        _settings.ApplyChange();
        RebuildCollections();
        _onAssetsChanged?.Invoke();
        StatusMessage = failed == 0
            ? $"已为「{petName}」导入 {ok} 个自定义动作"
            : $"已为「{petName}」导入 {ok} 个动作，{failed} 个失败（详见日志）";
        LogService.Info($"批量导入自定义动作：目标形象={_selectedPetId}，成功={ok}，失败={failed}");
        return true;
    }

    [RelayCommand]
    private void DeleteReaction(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var pet = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
        var reaction = pet?.Reactions.FirstOrDefault(r => r.Id == id);
        if (reaction == null)
        {
            return;
        }

        var isCustom = IsCustomReactionId(id);
        _manager.RemoveReaction(id);
        _settings.Current.DisabledReactionIds.Remove(id);
        _settings.Current.ReactionWeights.Remove(id);
        _settings.ApplyChange();
        RebuildCollections();
        StatusMessage = isCustom
            ? $"已删除自定义动作：{reaction.Name}"
            : $"已删除内置动作：{reaction.Name}，可用「恢复默认动作」找回";
        _onAssetsChanged?.Invoke();
    }

    [RelayCommand]
    private void RestoreReactions()
    {
        if (_settings.Current.RemovedReactionIds.Count == 0)
        {
            return;
        }

        _manager.RestoreRemovedReactions();
        _settings.ApplyChange();
        RebuildCollections();
        StatusMessage = "已恢复默认动作";
        _onAssetsChanged?.Invoke();
    }

    [RelayCommand]
    private void DeletePet(string? id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        var pet = _library.Pets.FirstOrDefault(p => p.Id == id);
        if (pet == null || pet.Group != "自定义")
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"确定删除自定义形象「{pet.Name}」吗？\n删除后不可恢复。",
            "删除形象",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        var fallbackId = _selectedPetId == id
            ? _library.Pets.FirstOrDefault(p => p.Id != id)?.Id ?? _selectedPetId
            : _selectedPetId;
        _manager.DeletePet(id);
        if (fallbackId != _selectedPetId)
        {
            _selectedPetId = fallbackId;
            _settings.Current.SelectedPetId = fallbackId;
            OnPropertyChanged(nameof(SelectedPetId));
        }

        _settings.ApplyChange();
        RebuildCollections();
        StatusMessage = $"已删除自定义形象：{pet.Name}";
        _onAssetsChanged?.Invoke();
    }

    [RelayCommand]
    private void OpenPackFolder(string? id)
    {
        OpenFolderSafe(() => _manager.GetPackDirectory(id));
    }

    [RelayCommand]
    private void OpenPetFolder(string? id)
    {
        OpenFolderSafe(() => _manager.GetPetDirectory(id));
    }

    [RelayCommand]
    private void OpenReactionFolder(string? id)
    {
        OpenFolderSafe(() => _manager.GetReactionDirectory(_selectedPetId, id ?? ""));
    }

    private void OpenFolderSafe(Func<string?> pathProvider)
    {
        var path = pathProvider();
        if (string.IsNullOrWhiteSpace(path))
        {
            StatusMessage = "该资源没有独立的文件夹";
            return;
        }

        try
        {
            _shell.OpenFolder(path);
        }
        catch (Exception ex)
        {
            ShowError("打开文件夹失败", ex);
        }
    }

    private static void ShowError(string title, Exception ex)
    {
        LogService.Error($"{title}：{ex.Message}", ex);
        MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    [RelayCommand]
    private void ExportBackup()
    {
        var defaultName = $"DesktopPet-Backup-{DateTime.Now:yyyyMMdd-HHmm}.zip";
        var path = _dialogs.SaveZipFile(defaultName);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            _backupService.Export(path);
            StatusMessage = $"已导出备份：{path}";
            LogService.Info($"导出备份：{path}");
            MessageBox.Show($"备份已导出到：\n{path}", "导出备份", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("导出备份失败", ex);
        }
    }

    [RelayCommand]
    private void RestoreBackup()
    {
        var path = _dialogs.PickBackupFile();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var confirm = MessageBox.Show(
            "恢复备份会覆盖当前设置，以及备份中同名的素材包和自定义素材（备份中没有的内容会保留）。\n\n是否继续？",
            "恢复备份",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        RestoreBackupFromPath(path);
    }

    private void RestoreBackupFromPath(string path)
    {
        try
        {
            var result = _backupService.Restore(path);
            _settings.Load();
            _manager.Initialize();
            _soundService.Stop();
            _statsService.Reload();
            SyncFromSettings();
            RebuildCollections();
            _settings.ApplyChange();
            _onAssetsChanged?.Invoke();
            StatusMessage = $"已从备份恢复：素材包文件 {result.PackFiles} 个，自定义素材文件 {result.CustomFiles} 个";
            LogService.Info($"恢复备份完成：{path}，设置={result.HasSettings}，素材包文件={result.PackFiles}，自定义文件={result.CustomFiles}");
            MessageBox.Show("备份已恢复，设置与素材已重新加载。", "恢复备份", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowError("恢复备份失败", ex);
        }
    }

    private void SyncFromSettings()
    {
        var s = _settings.Current;
        WanderEnabled = s.WanderEnabled;
        WanderSpeed = s.WanderSpeed;
        DisplayHeight = s.DisplayHeight;
        Fps = s.Fps;
        GpuAccelerationEnabled = s.GpuAccelerationEnabled;
        SoundEnabled = s.SoundEnabled;
        ParticlesEnabled = s.ParticlesEnabled;
        ParticleAmount = s.ParticleAmount;
        AutoInteractEnabled = s.AutoInteractEnabled;
        AutoRotateEnabled = s.AutoRotateEnabled;
        AutoRotateSeconds = s.AutoRotateSeconds;
        AutoDockEnabled = s.AutoDockEnabled;
        HideOnFullscreenEnabled = s.HideOnFullscreenEnabled;
        AutoDockDelaySeconds = s.AutoDockDelaySeconds;
        BubbleEnabled = s.BubbleEnabled;
        BubbleLinesText = string.Join(Environment.NewLine, s.BubbleLines ?? []);
        BubbleChance = s.BubbleChance;
        BubbleSeconds = s.BubbleSeconds;
        ImportSuccessBubbleEnabled = s.ImportSuccessBubbleEnabled;
        ImportSuccessText = s.ImportSuccessText;
        RememberPosition = s.RememberPosition;
        LookFollowEnabled = s.LookFollowEnabled;
        EdgeActionEnabled = s.EdgeActionEnabled;
        StatsEnabled = s.StatsEnabled;
        RemindersMuted = s.RemindersMuted;
        TrayNotifyWhenHidden = s.TrayNotifyWhenHidden;
        SnoozeMinutes = s.SnoozeMinutes;
        QuietHoursEnabled = s.QuietHoursEnabled;
        QuietStart = s.QuietStart;
        QuietEnd = s.QuietEnd;
        AutoBackupEnabled = s.AutoBackupEnabled;
        AutoBackupKeepCount = Math.Clamp(s.AutoBackupKeepCount <= 0 ? 5 : s.AutoBackupKeepCount, 1, 20);
        AutoCheckUpdate = s.AutoCheckUpdate;
        ThemeMode = s.Theme;
        AccentColor = s.AccentColor;
        MasterVolume = Math.Clamp(s.Sounds.MasterVolume, 0, 100);
        AutoStart = _autoStartService.IsEnabled();
        RefreshBackupSummary();
        RefreshAccentSelection();

        Reminders.Clear();
        foreach (var definition in s.Reminders)
        {
            Reminders.Add(new ReminderOptionViewModel(_settings, definition));
        }

        foreach (var option in ParticleOptions)
        {
            option.SyncFromSettings();
        }

        foreach (var slot in SoundSlots)
        {
            slot.SyncFromSettings();
        }

        foreach (var hotkey in Hotkeys)
        {
            hotkey.SyncFromSettings();
        }

        _reloadHotkeys?.Invoke();
        NotifyDockProperties();
        Pomodoro.SyncFromSettings();
        RefreshStats();

        var current = _library.Pets.FirstOrDefault(p => p.Id == s.SelectedPetId) ?? _library.Pets.FirstOrDefault();
        _selectedPetId = current?.Id ?? s.SelectedPetId;
        s.SelectedPetId = _selectedPetId;
        OnPropertyChanged(nameof(SelectedPetId));
    }

    [RelayCommand]
    private void OpenConfigFolder()
    {
        try
        {
            if (File.Exists(_settings.FilePath))
            {
                _shell.OpenFolder(_settings.FilePath);
            }
            else
            {
                _shell.OpenFolder(_settings.Paths.DataDirectory);
            }
        }
        catch
        {
            // 打开资源管理器失败时忽略
        }
    }

    [RelayCommand]
    private void OpenLogFolder()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(LogService.LogDirectory))
            {
                _shell.OpenFolder(LogService.LogDirectory);
            }
        }
        catch (Exception ex)
        {
            ShowError("打开日志文件夹失败", ex);
        }
    }

    [RelayCommand]
    private void OpenRepository()
    {
        OpenUrl(RepositoryUrl);
    }

    [RelayCommand]
    private void OpenChangelog()
    {
        OpenUrl(ChangelogUrl);
    }

    [RelayCommand]
    private void OpenReadme()
    {
        OpenUrl(ReadmeUrl);
    }

    [RelayCommand]
    private async Task CheckForUpdates()
    {
        if (IsCheckingUpdates)
        {
            return;
        }

        IsCheckingUpdates = true;
        try
        {
            var result = await _updates.CheckAsync();
            if (!result.Success)
            {
                LogService.Warn($"检查更新失败：{result.Message}");
                MessageBox.Show(result.Message, "检查更新", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!result.HasUpdate)
            {
                LogService.Info($"检查更新：当前已是最新版本 {result.CurrentVersion}");
                MessageBox.Show(result.Message, "检查更新", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            LogService.Info($"检查更新：发现新版本 {result.LatestVersion}（当前 {result.CurrentVersion}）");

            var notes = result.Notes.Trim();
            if (notes.Length > 600)
            {
                notes = notes[..600] + "\n…";
            }

            var text = $"发现新版本 {result.LatestVersion}（当前版本 {result.CurrentVersion}）。";
            if (!string.IsNullOrEmpty(notes))
            {
                text += $"\n\n更新说明：\n{notes}";
            }

            text += "\n\n是否打开 Release 页面下载？";
            var answer = MessageBox.Show(
                text,
                "检查更新",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);
            if (answer == MessageBoxResult.Yes)
            {
                OpenUrl(result.ReleaseUrl);
            }
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    [RelayCommand]
    private void OpenFeedback()
    {
        OpenUrl(FeedbackUrl);
    }

    private void OpenUrl(string url)
    {
        try
        {
            _shell.OpenUrl(url);
        }
        catch (Exception ex)
        {
            ShowError("打开链接失败", ex);
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        _openSettings();
    }

    [RelayCommand]
    private void Exit()
    {
        _exit();
    }
}
