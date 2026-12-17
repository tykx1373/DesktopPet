using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

/// <summary>某一类粒子的开关与自定义图片状态。</summary>
public partial class ParticleOptionViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly ParticleAssetService _assets;

    public ParticleKind Kind { get; }

    public string Name { get; }

    public string Hint { get; }

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private bool _hasCustomImage;

    [ObservableProperty]
    private ImageSource? _preview;

    public ParticleOptionViewModel(
        SettingsService settings,
        ParticleAssetService assets,
        ParticleKind kind,
        string name,
        string hint)
    {
        _settings = settings;
        _assets = assets;
        Kind = kind;
        Name = name;
        Hint = hint;
        _enabled = GetEnabled(settings.Current, kind);
        RefreshPreview();
    }

    public static bool GetEnabled(AppSettings settings, ParticleKind kind) => kind switch
    {
        ParticleKind.Heart => settings.ParticleHeartEnabled,
        ParticleKind.Sparkle => settings.ParticleSparkleEnabled,
        ParticleKind.Droplet => settings.ParticleDropletEnabled,
        ParticleKind.Note => settings.ParticleNoteEnabled,
        _ => true,
    };

    private static void SetEnabled(AppSettings settings, ParticleKind kind, bool value)
    {
        switch (kind)
        {
            case ParticleKind.Heart:
                settings.ParticleHeartEnabled = value;
                break;
            case ParticleKind.Sparkle:
                settings.ParticleSparkleEnabled = value;
                break;
            case ParticleKind.Droplet:
                settings.ParticleDropletEnabled = value;
                break;
            case ParticleKind.Note:
                settings.ParticleNoteEnabled = value;
                break;
        }
    }

    private bool _syncing;

    partial void OnEnabledChanged(bool value)
    {
        if (_syncing)
        {
            return;
        }

        SetEnabled(_settings.Current, Kind, value);
        _settings.ApplyChange();
    }

    public void RefreshPreview()
    {
        HasCustomImage = _assets.HasCustomImage(Kind);
        Preview = _assets.GetImage(Kind);
    }

    /// <summary>从设置重新读取开关（用于备份恢复后），不再触发写回。</summary>
    public void SyncFromSettings()
    {
        _syncing = true;
        try
        {
            Enabled = GetEnabled(_settings.Current, Kind);
        }
        finally
        {
            _syncing = false;
        }

        RefreshPreview();
    }
}
