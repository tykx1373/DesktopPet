using System.Drawing;
using System.Windows;
using DesktopPet.ViewModels;
using Forms = System.Windows.Forms;

namespace DesktopPet.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _petMenu;
    private readonly Forms.ToolStripMenuItem _wanderItem;
    private readonly Forms.ToolStripMenuItem _autoStartItem;
    private readonly Font _menuFont;
    private readonly Icon _icon;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly AutoStartService _autoStart;

    public TrayIconService(
        SettingsViewModel settingsViewModel,
        AutoStartService autoStart,
        Action togglePet,
        Action showSettings,
        Action exit)
    {
        _settingsViewModel = settingsViewModel;
        _autoStart = autoStart;

        _icon = LoadAppIcon();
        _menuFont = new Font("Microsoft YaHei UI", 9f);
        var renderer = new DarkMenuRenderer();
        _menu = new Forms.ContextMenuStrip();

        var showItem = CreateItem("显示 / 隐藏桌宠");
        showItem.Click += (_, _) => togglePet();

        var settingsItem = CreateItem("打开设置");
        settingsItem.Click += (_, _) => showSettings();

        _petMenu = CreateItem("切换形象");

        _wanderItem = CreateItem("自由活动");
        _wanderItem.CheckOnClick = true;
        _wanderItem.Click += (_, _) => _settingsViewModel.WanderEnabled = _wanderItem.Checked;

        _autoStartItem = CreateItem("开机自启");
        _autoStartItem.CheckOnClick = true;
        _autoStartItem.Click += (_, _) => _settingsViewModel.AutoStart = _autoStartItem.Checked;

        var exitItem = CreateItem("退出");
        exitItem.Tag = "danger";
        exitItem.Click += (_, _) => exit();

        _menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            showItem,
            settingsItem,
            new Forms.ToolStripSeparator(),
            _petMenu,
            _wanderItem,
            _autoStartItem,
            new Forms.ToolStripSeparator(),
            exitItem,
        });

        ConfigureMenu(_menu, renderer);
        if (_petMenu.DropDown is { } petDropDown)
        {
            ConfigureMenu(petDropDown, renderer);
        }

        _menu.Opening += (_, _) => SyncMenu();

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "桌面宠物",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        _notifyIcon.DoubleClick += (_, _) => showSettings();

        SyncMenu();
    }

    private Forms.ToolStripMenuItem CreateItem(string text)
    {
        return new Forms.ToolStripMenuItem(text)
        {
            Padding = new Forms.Padding(6, 6, 10, 6),
            ForeColor = DarkMenuRenderer.Text,
        };
    }

    private void ConfigureMenu(Forms.ToolStripDropDown menu, Forms.ToolStripRenderer renderer)
    {
        menu.Renderer = renderer;
        menu.BackColor = DarkMenuRenderer.Background;
        menu.ForeColor = DarkMenuRenderer.Text;
        menu.Font = _menuFont;
        menu.Padding = new Forms.Padding(6);
        menu.DropShadowEnabled = true;
        menu.Opened += (_, _) => ApplyRoundedRegion(menu);
        menu.Resize += (_, _) => ApplyRoundedRegion(menu);
    }

    private static void ApplyRoundedRegion(Forms.ToolStripDropDown menu)
    {
        if (menu.Width <= 0 || menu.Height <= 0)
        {
            return;
        }

        using var path = DarkMenuRenderer.RoundedRect(new Rectangle(0, 0, menu.Width, menu.Height), 10);
        var old = menu.Region;
        menu.Region = new Region(path);
        old?.Dispose();
    }

    private void SyncMenu()
    {
        _wanderItem.Checked = _settingsViewModel.WanderEnabled;
        _autoStartItem.Checked = _settingsViewModel.AutoStart;
        RebuildPetMenu();

        var current = _settingsViewModel.Pets.FirstOrDefault(p => p.IsSelected)?.Name;
        _notifyIcon.Text = string.IsNullOrEmpty(current) ? "桌面宠物" : $"桌面宠物 · {current}";
    }

    private void RebuildPetMenu()
    {
        _petMenu.DropDownItems.Clear();
        string? lastGroup = null;
        foreach (var option in _settingsViewModel.Pets)
        {
            if (lastGroup != null && option.Group != lastGroup)
            {
                _petMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            }

            lastGroup = option.Group;
            var id = option.Id;
            var item = CreateItem(option.Name);
            item.Checked = option.IsSelected;
            item.Click += (_, _) => _settingsViewModel.SelectPetCommand.Execute(id);
            _petMenu.DropDownItems.Add(item);
        }
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var info = Application.GetResourceStream(new Uri("pack://application:,,,/assets/app.ico", UriKind.Absolute));
            if (info != null)
            {
                using var stream = info.Stream;
                return new Icon(stream);
            }
        }
        catch
        {
            // 资源图标加载失败时回退系统图标
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _menuFont.Dispose();
        _icon.Dispose();
    }
}
