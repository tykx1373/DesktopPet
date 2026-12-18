using System.ComponentModel;
using System.Windows;
using DesktopPet.ViewModels;
using Wpf.Ui.Controls;

namespace DesktopPet.Views;

public partial class StatsWindow : FluentWindow
{
    public bool AllowClose { get; set; }

    public StatsWindow(StatsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Closing += OnWindowClosing;
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (AllowClose)
        {
            return;
        }

        e.Cancel = true;
        Hide();
    }
}
