using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopPet.ViewModels;

public partial class PetOptionViewModel : ObservableObject
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Group { get; init; }

    /// <summary>区分标签（如「含音效」），为空时不显示。</summary>
    public string? Badge { get; init; }

    public bool HasBadge => !string.IsNullOrWhiteSpace(Badge);

    public required string Meta { get; init; }

    public required ImageSource Preview { get; init; }

    [ObservableProperty]
    private bool _isSelected;
}
