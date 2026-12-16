using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DesktopPet.ViewModels;

public partial class PetOptionViewModel : ObservableObject
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required string Group { get; init; }

    public required string Meta { get; init; }

    public required ImageSource Preview { get; init; }

    [ObservableProperty]
    private bool _isSelected;
}
