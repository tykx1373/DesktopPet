using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopPet.ViewModels;

/// <summary>素材页中按分组折叠的条目容器。</summary>
public partial class PetGroupViewModel : ObservableObject
{
    public string Name { get; }

    public ObservableCollection<PetOptionViewModel> Items { get; } = [];

    public int Count => Items.Count;

    public string Header => $"{Name}（{Count}）";

    [ObservableProperty]
    private bool _isExpanded = true;

    public string ExpandText => IsExpanded ? "收起" : "展开";

    public PetGroupViewModel(string name)
    {
        Name = name;
    }

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandText));
    }
}

public partial class ReactionGroupViewModel : ObservableObject
{
    public string Name { get; }

    public ObservableCollection<ReactionOptionViewModel> Items { get; } = [];

    public int Count => Items.Count;

    public string Header => $"{Name}（{Count}）";

    [ObservableProperty]
    private bool _isExpanded = true;

    public string ExpandText => IsExpanded ? "收起" : "展开";

    public ReactionGroupViewModel(string name)
    {
        Name = name;
    }

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandText));
    }
}
