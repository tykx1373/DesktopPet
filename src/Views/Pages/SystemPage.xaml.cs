using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopPet.ViewModels;

namespace DesktopPet.Views.Pages;

public partial class SystemPage : UserControl
{
    public SystemPage()
    {
        InitializeComponent();
    }

    private void OnHotkeyKeyDown(object sender, KeyEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: HotkeyOptionViewModel item } ||
            DataContext is not SettingsViewModel viewModel)
        {
            return;
        }

        // 录制组合键；单独按修饰键时忽略等待主键
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None)
        {
            e.Handled = true;
            return;
        }

        viewModel.CaptureHotkey(item, key, Keyboard.Modifiers);
        e.Handled = true;
    }
}
