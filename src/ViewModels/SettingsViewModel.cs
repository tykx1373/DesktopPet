using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly AutoStartService _autoStartService;
    private readonly PetLibraryManager _manager;
    private readonly SpriteLibrary _library;
    private readonly ShellService _shell;
    private readonly FileDialogService _dialogs;
    private readonly UpdateService _updates;
    private readonly Action _openSettings;
    private readonly Action _exit;
    private readonly Action? _onAssetsChanged;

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
    private bool _autoInteractEnabled;

    [ObservableProperty]
    private bool _autoRotateEnabled;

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

    public bool HasPets => _library.Pets.Count > 0;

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
        $"版本 {typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3) ?? "1.9.0"}";

    public string SettingsPath => _settings.FilePath;

    public string LogPath => LogService.LogDirectory ?? "";

    public SettingsViewModel(
        SettingsService settings,
        AutoStartService autoStart,
        PetLibraryManager manager,
        ShellService shell,
        FileDialogService dialogs,
        UpdateService updates,
        Action openSettings,
        Action exit,
        Action? onAssetsChanged = null)
    {
        _settings = settings;
        _autoStartService = autoStart;
        _manager = manager;
        _library = manager.Library;
        _shell = shell;
        _dialogs = dialogs;
        _updates = updates;
        _openSettings = openSettings;
        _exit = exit;
        _onAssetsChanged = onAssetsChanged;

        _wanderEnabled = settings.Current.WanderEnabled;
        _wanderSpeed = settings.Current.WanderSpeed;
        _displayHeight = settings.Current.DisplayHeight;
        _fps = settings.Current.Fps;
        _autoStart = autoStart.IsEnabled();
        _soundEnabled = settings.Current.SoundEnabled;
        _autoInteractEnabled = settings.Current.AutoInteractEnabled;
        _autoRotateEnabled = settings.Current.AutoRotateEnabled;

        var current = _library.Pets.FirstOrDefault(p => p.Id == settings.Current.SelectedPetId) ?? _library.Pets.FirstOrDefault();
        _selectedPetId = current?.Id ?? settings.Current.SelectedPetId;
        RebuildCollections();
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

        try
        {
            var packId = _manager.ImportPack(path);
            _settings.ApplyChange();
            RebuildCollections();
            var name = Packs.FirstOrDefault(p => p.Id == packId)?.Name ?? "素材包";
            StatusMessage = $"已导入素材包：{name}";
            _onAssetsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            ShowError("导入素材包失败", ex);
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

        try
        {
            var id = _manager.ImportPet(path);
            _selectedPetId = id;
            _settings.Current.SelectedPetId = id;
            OnPropertyChanged(nameof(SelectedPetId));
            _settings.ApplyChange();
            RebuildCollections();
            var name = _library.Pets.FirstOrDefault(p => p.Id == id)?.Name ?? "自定义形象";
            StatusMessage = $"已导入自定义形象：{name}";
            _onAssetsChanged?.Invoke();
        }
        catch (Exception ex)
        {
            ShowError("导入形象失败", ex);
        }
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
