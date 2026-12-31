using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopPet.ViewModels;

/// <summary>素材页中按分组折叠的条目容器。</summary>
public partial class PetGroupViewModel : ObservableObject
{
    public string Name { get; }

    public ObservableCollection<PetOptionViewModel> Items { get; } = [];

    public int Count => Items.Count;

    public string Header => $"{Name}（{Count}）";

    public string CountText => $"{Count} 项";

    [ObservableProperty]
    private bool _isExpanded = true;

    public string ExpandText => IsExpanded ? "收起" : "展开";

    public string ChevronGlyph => IsExpanded ? "▾" : "▸";

    public PetGroupViewModel(string name)
    {
        Name = name;
        Items.CollectionChanged += OnItemsChanged;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(CountText));
    }

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandText));
        OnPropertyChanged(nameof(ChevronGlyph));
    }
}

public partial class ReactionGroupViewModel : ObservableObject
{
    public string Name { get; }

    public ObservableCollection<ReactionOptionViewModel> Items { get; } = [];

    public int Count => Items.Count;

    public int EnabledCount => Items.Count(item => item.Enabled);

    public string Header => $"{Name}（{Count}）";

    public string CountText => $"{Count} 项";

    public string SummaryText => $"{EnabledCount}/{Count} 已启用";

    [ObservableProperty]
    private bool _isExpanded;

    public string ExpandText => IsExpanded ? "收起" : "展开";

    public string ChevronGlyph => IsExpanded ? "▾" : "▸";

    public ReactionGroupViewModel(string name, bool initiallyExpanded = false)
    {
        Name = name;
        _isExpanded = initiallyExpanded;
        Items.CollectionChanged += OnItemsChanged;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
        {
            foreach (ReactionOptionViewModel item in e.OldItems)
            {
                item.PropertyChanged -= OnItemPropertyChanged;
            }
        }

        if (e.NewItems != null)
        {
            foreach (ReactionOptionViewModel item in e.NewItems)
            {
                item.PropertyChanged += OnItemPropertyChanged;
            }
        }

        RaiseSummaryChanged();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ReactionOptionViewModel.Enabled))
        {
            RaiseSummaryChanged();
        }
    }

    private void RaiseSummaryChanged()
    {
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(EnabledCount));
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(SummaryText));
    }

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(ExpandText));
        OnPropertyChanged(nameof(ChevronGlyph));
    }
}
