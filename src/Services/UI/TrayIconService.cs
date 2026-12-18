using System.Drawing;
using System.Windows;
using DesktopPet.ViewModels;
using Forms = System.Windows.Forms;

namespace DesktopPet.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _headerItem;
    private readonly Forms.ToolStripMenuItem _snoozeItem;
    private readonly Forms.ToolStripMenuItem _petMenu;
    private readonly Forms.ToolStripMenuItem _pomodoroItem;
    private readonly Forms.ToolStripMenuItem _pomodoroStatusItem;
    private readonly Forms.ToolStripMenuItem _pomodoroPrimaryItem;
    private readonly Forms.ToolStripMenuItem _pomodoroSkipItem;
    private readonly Forms.ToolStripMenuItem _pomodoroResetItem;
    private readonly Forms.ToolStripMenuItem _wanderItem;
    private readonly Forms.ToolStripMenuItem _muteItem;
    private readonly Forms.ToolStripMenuItem _autoStartItem;
    private readonly Forms.ToolStripMenuItem _lockItem;
    private readonly Font _menuFont;
    private readonly Icon _icon;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly AutoStartService _autoStart;
    private readonly DarkMenuRenderer _renderer;
    private Action? _balloonAction;

    public TrayIconService(
        SettingsViewModel settingsViewModel,
        AutoStartService autoStart,
        Action togglePet,
        Action interact,
        Action showSettings,
        Action showPomodoro,
        Action toggleLock,
        Action exit)
    {
        _settingsViewModel = settingsViewModel;
        _autoStart = autoStart;

        _icon = LoadAppIcon();
        _menuFont = new Font("Microsoft YaHei UI", 9f);
        _renderer = new DarkMenuRenderer();
        _menu = new Forms.ContextMenuStrip();

        _headerItem = CreateItem("桌面宠物");
        _headerItem.Enabled = false;

        _snoozeItem = CreateItem("稍后提醒");
        _snoozeItem.Visible = false;
        _snoozeItem.Click += (_, _) => _settingsViewModel.SnoozeLastReminderCommand.Execute(null);

        var showItem = CreateItem("显示 / 隐藏桌宠");
        showItem.Click += (_, _) => togglePet();

        var interactItem = CreateItem("互动一下");
        interactItem.Click += (_, _) => interact();

        var settingsItem = CreateItem("打开设置…");
        settingsItem.ShortcutKeyDisplayString = "F1";
        settingsItem.Click += (_, _) => showSettings();

        _pomodoroItem = CreateItem("番茄钟");
        _pomodoroStatusItem = CreateItem("未开始");
        _pomodoroStatusItem.Enabled = false;
        _pomodoroPrimaryItem = CreateItem("开始专注");
        _pomodoroPrimaryItem.Click += (_, _) => _settingsViewModel.Pomodoro.PrimaryCommand.Execute(null);
        _pomodoroSkipItem = CreateItem("跳过");
        _pomodoroSkipItem.Click += (_, _) => _settingsViewModel.Pomodoro.SkipCommand.Execute(null);
        _pomodoroResetItem = CreateItem("重置");
        _pomodoroResetItem.Click += (_, _) => _settingsViewModel.Pomodoro.ResetCommand.Execute(null);
        var pomodoroOpenItem = CreateItem("打开番茄钟窗口…");
        pomodoroOpenItem.Click += (_, _) => showPomodoro();
        _pomodoroItem.DropDownItems.AddRange(new Forms.ToolStripItem[]
        {
            _pomodoroStatusItem,
            new Forms.ToolStripSeparator(),
            _pomodoroPrimaryItem,
            _pomodoroSkipItem,
            _pomodoroResetItem,
            new Forms.ToolStripSeparator(),
            pomodoroOpenItem,
        });

        _petMenu = CreateItem("切换形象");

        _wanderItem = CreateItem("自由活动");
        _wanderItem.CheckOnClick = true;
        _wanderItem.Click += (_, _) => _settingsViewModel.WanderEnabled = _wanderItem.Checked;

        _muteItem = CreateItem("静音提醒");
        _muteItem.CheckOnClick = true;
        _muteItem.Click += (_, _) => _settingsViewModel.RemindersMuted = _muteItem.Checked;

        _autoStartItem = CreateItem("开机自启");
        _autoStartItem.CheckOnClick = true;
        _autoStartItem.Click += (_, _) => _settingsViewModel.AutoStart = _autoStartItem.Checked;

        _lockItem = CreateItem("锁定桌宠（鼠标穿透）");
        _lockItem.Click += (_, _) => toggleLock();

        var exitItem = CreateItem("退出");
        exitItem.Tag = "danger";
        exitItem.Click += (_, _) => exit();

        _menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            _headerItem,
            _snoozeItem,
            new Forms.ToolStripSeparator(),
            showItem,
            interactItem,
            settingsItem,
            new Forms.ToolStripSeparator(),
            _pomodoroItem,
            _petMenu,
            new Forms.ToolStripSeparator(),
            _wanderItem,
            _muteItem,
            _autoStartItem,
            _lockItem,
            new Forms.ToolStripSeparator(),
            exitItem,
        });

        ConfigureMenu(_menu);
        if (_petMenu.DropDown is { } petDropDown)
        {
            ConfigureMenu(petDropDown);
        }

        if (_pomodoroItem.DropDown is { } pomodoroDropDown)
        {
            ConfigureMenu(pomodoroDropDown);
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
        _notifyIcon.BalloonTipClicked += (_, _) =>
        {
            var action = _balloonAction;
            _balloonAction = null;
            action?.Invoke();
        };

        SyncMenu();
    }

    /// <summary>显示托盘气泡通知（例如桌宠隐藏时的提醒 / 番茄钟完成），点击气泡可执行回调。</summary>
    public void ShowBalloon(string title, string text, Action? onClick = null)
    {
        try
        {
            _balloonAction = onClick;
            _notifyIcon.BalloonTipTitle = string.IsNullOrWhiteSpace(title) ? "桌面宠物" : title;
            _notifyIcon.BalloonTipText = text ?? "";
            _notifyIcon.BalloonTipIcon = Forms.ToolTipIcon.Info;
            _notifyIcon.ShowBalloonTip(6000);
        }
        catch
        {
            // 托盘气泡通知失败时忽略
        }
    }

    private Forms.ToolStripMenuItem CreateItem(string text)
    {
        return new Forms.ToolStripMenuItem(text)
        {
            Padding = new Forms.Padding(6, 6, 10, 6),
            ForeColor = _renderer.Palette.Text,
        };
    }

    /// <summary>按当前主题（深色 / 浅色）与强调色刷新托盘菜单配色。</summary>
    public void ApplyTheme(bool isLight, System.Windows.Media.Color accent)
    {
        var drawingAccent = System.Drawing.Color.FromArgb(255, accent.R, accent.G, accent.B);
        _renderer.Palette = MenuPalette.Create(isLight, drawingAccent);
        ApplyMenuColors(_menu);
        if (_petMenu.DropDown is { } petDropDown)
        {
            ApplyMenuColors(petDropDown);
        }

        if (_pomodoroItem.DropDown is { } pomodoroDropDown)
        {
            ApplyMenuColors(pomodoroDropDown);
        }

        _menu.Invalidate();
    }

    private void ApplyMenuColors(Forms.ToolStripDropDown menu)
    {
        var palette = _renderer.Palette;
        menu.BackColor = palette.Background;
        menu.ForeColor = palette.Text;
        ApplyItemColors(menu.Items, palette);
    }

    private static void ApplyItemColors(Forms.ToolStripItemCollection items, MenuPalette palette)
    {
        foreach (Forms.ToolStripItem item in items)
        {
            item.ForeColor = palette.Text;
            if (item is Forms.ToolStripMenuItem menuItem)
            {
                if (menuItem.DropDown is { } dropDown)
                {
                    dropDown.BackColor = palette.Background;
                    dropDown.ForeColor = palette.Text;
                }

                ApplyItemColors(menuItem.DropDownItems, palette);
            }
        }
    }

    private void ConfigureMenu(Forms.ToolStripDropDown menu)
    {
        menu.Renderer = _renderer;
        menu.BackColor = _renderer.Palette.Background;
        menu.ForeColor = _renderer.Palette.Text;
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
        _muteItem.Checked = _settingsViewModel.RemindersMuted;
        _autoStartItem.Checked = _settingsViewModel.AutoStart;
        _lockItem.Checked = _settingsViewModel.IsPetLocked;

        var canSnooze = _settingsViewModel.CanSnooze;
        _snoozeItem.Visible = canSnooze;
        _snoozeItem.Enabled = canSnooze;
        if (canSnooze)
        {
            _snoozeItem.Text = _settingsViewModel.SnoozeMenuText;
        }

        var current = _settingsViewModel.Pets.FirstOrDefault(p => p.IsSelected);
        var petName = current == null
            ? ""
            : current.HasBadge ? $"{current.Name}（{current.Badge}）" : current.Name;
        _headerItem.Text = string.IsNullOrEmpty(petName) ? "桌面宠物" : $"桌面宠物 · {petName}";

        var pomodoro = _settingsViewModel.Pomodoro;
        var idle = pomodoro.PhaseText == "未开始";
        _pomodoroStatusItem.Text = idle ? "未开始" : $"{pomodoro.PhaseText} · {pomodoro.TimeText}";
        _pomodoroPrimaryItem.Text = idle ? "开始专注" : pomodoro.PrimaryButtonText;
        _pomodoroSkipItem.Enabled = !idle;
        _pomodoroResetItem.Enabled = !idle;
        _pomodoroItem.Text = idle ? "番茄钟" : $"番茄钟 · {pomodoro.PhaseText}";

        RebuildPetMenu();

        _notifyIcon.Text = string.IsNullOrEmpty(petName)
            ? "桌面宠物"
            : idle
                ? $"桌面宠物 · {petName}"
                : $"桌面宠物 · {petName} · {pomodoro.PhaseText}";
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
            var item = CreateItem(option.HasBadge ? $"{option.Name}（{option.Badge}）" : option.Name);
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
