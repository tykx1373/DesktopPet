using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed record ReminderTypeOption(ReminderType Value, string Label);

public sealed record ReminderStyleOption(ReminderStyle Value, string Label);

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
    private readonly Action _openSettings;
    private readonly Action _exit;
    private readonly Action? _onAssetsChanged;
    private readonly Action<ReminderDefinition>? _previewReminder;

    [ObservableProperty]
    private bool _wanderEnabled;

    [ObservableProperty]
    private double _wanderSpeed;

    [ObservableProperty]
    private double _displayHeight;

    [ObservableProperty]
    private double _fps;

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
            RefreshReactions();
            OnPropertyChanged(nameof(CurrentPetName));
        }
    }

    public ObservableCollection<PetOptionViewModel> Pets { get; } = [];

    public ObservableCollection<PetOptionViewModel> CustomPets { get; } = [];

    public ObservableCollection<ReactionOptionViewModel> Reactions { get; } = [];

    public ObservableCollection<PackOptionViewModel> Packs { get; } = [];

    public ObservableCollection<ReminderOptionViewModel> Reminders { get; } = [];

    public ObservableCollection<ParticleOptionViewModel> ParticleOptions { get; } = [];

    public PomodoroViewModel Pomodoro { get; }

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

    public const string ReadmeUrl = "https://github.com/tykx1373/DesktopPet#readme";

    [ObservableProperty]
    private bool _isCheckingUpdates;

    public string VersionText =>
        $"版本 {typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.11.0"}";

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
        Action openSettings,
        Action exit,
        Action? onAssetsChanged = null,
        Action<ReminderDefinition>? previewReminder = null)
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
        _openSettings = openSettings;
        _exit = exit;
        _onAssetsChanged = onAssetsChanged;
        _previewReminder = previewReminder;

        _wanderEnabled = settings.Current.WanderEnabled;
        _wanderSpeed = settings.Current.WanderSpeed;
        _displayHeight = settings.Current.DisplayHeight;
        _fps = settings.Current.Fps;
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
        Pomodoro = new PomodoroViewModel(settings, pomodoroService);
        BuildParticleOptions();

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
        CustomPets.Clear();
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
            if (pet.Group == "自定义")
            {
                CustomPets.Add(option);
            }
        }

        RefreshReactions();
        RefreshPacks();
        OnPropertyChanged(nameof(CurrentPetName));
        OnPropertyChanged(nameof(HasRemovedReactions));
        OnPropertyChanged(nameof(HasPets));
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

            Packs.Add(new PackOptionViewModel
            {
                Id = manifest.Id,
                Name = string.IsNullOrWhiteSpace(manifest.Name) ? manifest.Id : manifest.Name,
                DetailText = detail,
            });
        }
    }

    private void RefreshReactions()
    {
        Reactions.Clear();
        var pet = _library.Pets.FirstOrDefault(p => p.Id == _selectedPetId) ?? _library.Pets.FirstOrDefault();
        if (pet == null)
        {
            return;
        }

        foreach (var reaction in pet.Reactions)
        {
            var isCustom = reaction.Id.StartsWith("custom.", StringComparison.Ordinal);
            var kind = reaction.OverrideFrames == null && reaction.OverrideSequence == null
                ? "动作效果"
                : reaction.OverrideFrames is { Count: 1 } && reaction.OverrideSequence == null
                    ? "静态图片"
                    : reaction.OverrideSequence != null
                        ? $"动图 · {reaction.OverrideSequence.FrameCount} 帧"
                        : $"动图 · {reaction.OverrideFrames?.Count ?? 0} 帧";
            Reactions.Add(new ReactionOptionViewModel
            {
                Id = reaction.Id,
                Name = reaction.Name,
                DetailText = $"{(isCustom ? "自定义" : "内置")} · {kind}",
            });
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

        var isCustom = id.StartsWith("custom.", StringComparison.Ordinal);
        _manager.RemoveReaction(id);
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

        try
        {
            var result = _backupService.Restore(path);
            _settings.Load();
            _manager.Initialize();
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
        AutoStart = _autoStartService.IsEnabled();

        Reminders.Clear();
        foreach (var definition in s.Reminders)
        {
            Reminders.Add(new ReminderOptionViewModel(_settings, definition));
        }

        foreach (var option in ParticleOptions)
        {
            option.SyncFromSettings();
        }

        Pomodoro.SyncFromSettings();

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
