using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed record ReactionWeightOption(ReactionWeight Value, string Label);

/// <summary>素材页中的单个点击动作：启用 / 停用、出现权重与缩略图。</summary>
public partial class ReactionOptionViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private bool _syncing;

    public string Id { get; }

    public string Name { get; }

    public string DetailText { get; }

    /// <summary>是否为用户单独导入的自定义动作（可导出为素材包）。</summary>
    public bool IsCustom { get; }

    public ImageSource? Preview { get; }

    [ObservableProperty]
    private bool _enabled;

    [ObservableProperty]
    private ReactionWeight _weight;

    public IReadOnlyList<ReactionWeightOption> WeightOptions { get; } =
    [
        new(ReactionWeight.Low, "较少"),
        new(ReactionWeight.Normal, "普通"),
        new(ReactionWeight.High, "常驻"),
    ];

    public ReactionOptionViewModel(
        SettingsService settings,
        string id,
        string name,
        string detailText,
        bool isCustom,
        ImageSource? preview)
    {
        _settings = settings;
        Id = id;
        Name = name;
        DetailText = detailText;
        IsCustom = isCustom;
        Preview = preview;
        _syncing = true;
        _enabled = !settings.Current.DisabledReactionIds.Contains(id);
        _weight = settings.Current.ReactionWeights.TryGetValue(id, out var stored) ? stored : ReactionWeight.Normal;
        _syncing = false;
    }

    partial void OnEnabledChanged(bool value)
    {
        if (_syncing)
        {
            return;
        }

        var list = _settings.Current.DisabledReactionIds;
        var has = list.Contains(Id);
        if (value == !has)
        {
            return;
        }

        if (value)
        {
            list.Remove(Id);
        }
        else if (!has)
        {
            list.Add(Id);
        }

        _settings.ApplyChange();
    }

    partial void OnWeightChanged(ReactionWeight value)
    {
        if (_syncing)
        {
            return;
        }

        var map = _settings.Current.ReactionWeights;
        if (map.TryGetValue(Id, out var current) && current == value)
        {
            return;
        }

        if (value == ReactionWeight.Normal)
        {
            map.Remove(Id);
        }
        else
        {
            map[Id] = value;
        }

        _settings.ApplyChange();
    }
}
