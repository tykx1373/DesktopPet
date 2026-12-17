using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using DesktopPet.ViewModels;
using DesktopPet.Views.Pages;
using Wpf.Ui.Controls;

namespace DesktopPet.Views;

public partial class SettingsWindow : FluentWindow
{
    private readonly Dictionary<string, UserControl> _pages = new();

    public bool AllowClose { get; set; }

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        _pages["pet"] = new PetPage();
        _pages["appearance"] = new AppearancePage();
        _pages["interaction"] = new InteractionPage();
        _pages["reminder"] = new ReminderPage();
        _pages["custom"] = new CustomPage();
        _pages["system"] = new SystemPage();
        _pages["about"] = new AboutPage();

        var startKey = viewModel.HasPets ? "pet" : "custom";
        PageHost.Content = _pages[startKey];

        Loaded += (_, _) =>
        {
            foreach (var menuItem in AllNavItems())
            {
                if (menuItem is NavigationViewItem item && (item.Tag as string) == startKey)
                {
                    item.IsActive = true;
                    break;
                }
            }
        };
        Closing += OnWindowClosing;
    }

    private void OnNavSelectionChanged(NavigationView sender, RoutedEventArgs e)
    {
        if (sender.SelectedItem is NavigationViewItem item &&
            item.Tag is string key &&
            _pages.TryGetValue(key, out var page))
        {
            PageHost.Content = page;
        }
    }

    private void OnNavItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not NavigationViewItem clicked || clicked.Tag is not string key || !_pages.TryGetValue(key, out var page))
        {
            return;
        }

        foreach (var menuItem in AllNavItems())
        {
            if (menuItem is NavigationViewItem item)
            {
                item.IsActive = ReferenceEquals(item, clicked);
            }
        }

        PageHost.Content = page;
    }

    private IEnumerable<object> AllNavItems()
    {
        foreach (var item in Nav.MenuItems)
        {
            yield return item;
        }

        foreach (var item in Nav.FooterMenuItems)
        {
            yield return item;
        }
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
