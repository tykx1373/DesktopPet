using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed record ThemeModeOption(Models.AppThemeMode Value, string Label);

/// <summary>外观页的强调色色块。</summary>
public partial class AccentOptionViewModel : ObservableObject
{
    public string Hex { get; }

    public string Name { get; }

    public Brush Swatch { get; }

    [ObservableProperty]
    private bool _isSelected;

    public AccentOptionViewModel(AccentOption option)
    {
        Hex = option.Hex;
        Name = option.Name;
        var brush = new SolidColorBrush(option.Color);
        brush.Freeze();
        Swatch = brush;
    }
}
