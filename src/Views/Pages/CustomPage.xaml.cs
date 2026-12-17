using System.Windows;
using System.Windows.Controls;
using DesktopPet.ViewModels;

namespace DesktopPet.Views.Pages;

public partial class CustomPage : UserControl
{
    private bool _handlingDrop;

    public CustomPage()
    {
        InitializeComponent();
    }

    private void OnFileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnFileDrop(object sender, DragEventArgs e)
    {
        if (_handlingDrop || DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
        {
            return;
        }

        e.Handled = true;
        _handlingDrop = true;
        try
        {
            foreach (var file in files)
            {
                viewModel.ImportDroppedFile(file);
            }
        }
        finally
        {
            _handlingDrop = false;
        }
    }

    private void OnPetGroupToggleClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PetGroupViewModel group })
        {
            group.IsExpanded = !group.IsExpanded;
        }
    }

    private void OnReactionGroupToggleClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: ReactionGroupViewModel group })
        {
            group.IsExpanded = !group.IsExpanded;
        }
    }

    private void OnAdvancedImportClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        var dialog = new AdvancedImportWindow
        {
            Owner = Window.GetWindow(this),
        };
        if (dialog.ShowDialog() == true && dialog.Result != null)
        {
            viewModel.RunAdvancedImport(dialog.Result);
        }
    }
}
