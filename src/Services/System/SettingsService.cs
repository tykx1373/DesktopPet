using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using DesktopPet.Core;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly DispatcherTimer _saveTimer;
    private bool _dirty;

    public AppPaths Paths { get; }

    public AppSettings Current { get; private set; } = new();

    public string FilePath => Paths.SettingsFile;

    public event Action? Changed;

    public SettingsService(AppPaths? paths = null)
    {
        Paths = paths ?? new AppPaths();
        _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(350),
        };
        _saveTimer.Tick += (_, _) => Flush();
    }

    public void Load()
    {
        var migrated = false;
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                if (!HasJsonProperty(json, "Reminders"))
                {
                    migrated = MigrateLegacyReminders(json);
                }
                else if (Current.SchemaVersion < 2)
                {
                    UpgradeToSchema2();
                    migrated = true;
                }
                else if (Current.SchemaVersion < 3)
                {
                    UpgradeToSchema3();
                    migrated = true;
                }
                else if (Current.SchemaVersion < 4)
                {
                    UpgradeToSchema4();
                    migrated = true;
                }
            }
            else
            {
                Current = new AppSettings { SchemaVersion = 4 };
            }
        }
        catch (Exception ex)
        {
            LogService.Warn("读取配置文件失败，已改用默认设置", ex);
            BackupCorruptSettings();
            Current = new AppSettings { SchemaVersion = 4 };
        }

        Clamp();

        if (migrated)
        {
            _dirty = true;
            _saveTimer.Stop();
            _saveTimer.Start();
        }
    }

    private void BackupCorruptSettings()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                File.Copy(FilePath, FilePath + ".corrupt", overwrite: true);
            }
        }
        catch
        {
            // 忽略备份失败
        }
    }

    /// <summary>v2：内置喝水 / 久坐提醒默认开启（仍可在提醒列表关闭）；后续新增字段沿用已有配置。</summary>
    private void UpgradeToSchema2()
    {
        Current.SchemaVersion = 2;
        foreach (var reminder in Current.Reminders)
        {
            if (reminder.Id is "builtin.water" or "builtin.sit")
            {
                reminder.Enabled = true;
            }
        }

        UpgradeToSchema3();
    }

    /// <summary>v3：新增统计、音效、快捷键、位置记忆等设置，旧配置沿用默认值。</summary>
    private void UpgradeToSchema3()
    {
        Current.SchemaVersion = 3;
        UpgradeToSchema4();
    }

    /// <summary>v4：新增提醒排程（星期 / 工作时段）、番茄钟扩展、自动备份、主题与动作权重等设置，旧配置沿用默认值。</summary>
    private void UpgradeToSchema4()
    {
        Current.SchemaVersion = 4;
    }

    public void ApplyChange()
    {
        Clamp();
        Changed?.Invoke();

        // 拖动滑块时合并磁盘写入，避免每次数值变化都同步写文件导致卡顿
        _dirty = true;
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Flush()
    {
        _saveTimer.Stop();
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        Save();
    }

    private void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch
        {
            // 配置保存失败不影响桌宠运行
        }
    }

    private void Clamp()
    {
        Current.WanderSpeed = Math.Clamp(Current.WanderSpeed, 60, 400);
        Current.DisplayHeight = Math.Clamp(Current.DisplayHeight, 100, 400);
        Current.Fps = Math.Clamp(Current.Fps, 8, 30);
        Current.AutoDockDelaySeconds = Math.Clamp(Current.AutoDockDelaySeconds, 3, 120);
        Current.AutoRotateSeconds = Math.Clamp(Current.AutoRotateSeconds, 5, 120);
        Current.ParticleAmount = Math.Clamp(Current.ParticleAmount, 0.5, 2.0);
        Current.BubbleChance = Math.Clamp(Current.BubbleChance, 0, 100);
        Current.BubbleSeconds = Math.Clamp(Current.BubbleSeconds, 1.0, 8.0);
        Current.BubbleLines ??= [];
        Current.ImportSuccessText ??= "";
        if (Current.ImportSuccessText.Length > 30)
        {
            Current.ImportSuccessText = Current.ImportSuccessText[..30];
        }

        Current.SelectedPetId ??= "";
        Current.RemovedReactionIds ??= [];
        Current.DisabledReactionIds ??= [];
        Current.ReactionWeights ??= new Dictionary<string, ReactionWeight>(StringComparer.Ordinal);
        foreach (var key in Current.ReactionWeights.Keys.ToList())
        {
            if (!Enum.IsDefined(Current.ReactionWeights[key]))
            {
                Current.ReactionWeights[key] = ReactionWeight.Normal;
            }
        }

        if (!Enum.IsDefined(Current.Theme))
        {
            Current.Theme = AppThemeMode.Dark;
        }

        Current.AccentColor = NormalizeAccent(Current.AccentColor);
        Current.AutoBackupKeepCount = Math.Clamp(Current.AutoBackupKeepCount <= 0 ? 5 : Current.AutoBackupKeepCount, 1, 20);
        Current.LastNotifiedUpdateVersion ??= "";

        Current.Pomodoro ??= new PomodoroSettings();
        Current.Pomodoro.FocusMinutes = Math.Clamp(Current.Pomodoro.FocusMinutes, 5, 90);
        Current.Pomodoro.BreakMinutes = Math.Clamp(Current.Pomodoro.BreakMinutes, 1, 30);
        Current.Pomodoro.LongBreakEveryRounds = Math.Clamp(Current.Pomodoro.LongBreakEveryRounds <= 0 ? 4 : Current.Pomodoro.LongBreakEveryRounds, 2, 8);
        Current.Pomodoro.LongBreakMinutes = Math.Clamp(Current.Pomodoro.LongBreakMinutes <= 0 ? 15 : Current.Pomodoro.LongBreakMinutes, 5, 45);
        Current.Pomodoro.DailyGoalRounds = Math.Clamp(Current.Pomodoro.DailyGoalRounds <= 0 ? 4 : Current.Pomodoro.DailyGoalRounds, 1, 12);
        if (!Enum.IsDefined(Current.Pomodoro.FocusReminderMode))
        {
            Current.Pomodoro.FocusReminderMode = FocusReminderMode.Normal;
        }
        Current.Pomodoro.FocusDoneMessage ??= "";
        Current.Pomodoro.BreakDoneMessage ??= "";
        if (Current.Pomodoro.FocusDoneMessage.Length > 40)
        {
            Current.Pomodoro.FocusDoneMessage = Current.Pomodoro.FocusDoneMessage[..40];
        }

        if (Current.Pomodoro.BreakDoneMessage.Length > 40)
        {
            Current.Pomodoro.BreakDoneMessage = Current.Pomodoro.BreakDoneMessage[..40];
        }

        Current.Reminders ??= ReminderDefinition.CreateDefaults();
        if (Current.Reminders.Count > 20)
        {
            Current.Reminders.RemoveRange(20, Current.Reminders.Count - 20);
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var reminder in Current.Reminders)
        {
            if (string.IsNullOrWhiteSpace(reminder.Id) || !ids.Add(reminder.Id))
            {
                reminder.Id = "reminder-" + Guid.NewGuid().ToString("N")[..8];
                ids.Add(reminder.Id);
            }

            reminder.Name ??= "";
            if (reminder.Name.Length > 20)
            {
                reminder.Name = reminder.Name[..20];
            }

            reminder.Message ??= "";
            if (reminder.Message.Length > 80)
            {
                reminder.Message = reminder.Message[..80];
            }

            reminder.IntervalMinutes = Math.Clamp(
                reminder.IntervalMinutes > 0 ? reminder.IntervalMinutes : 30,
                1,
                240);
            reminder.TimeText = string.IsNullOrWhiteSpace(reminder.TimeText)
                ? "09:00"
                : reminder.TimeText.Trim();
            if (reminder.Weekdays == WeekdayMask.None)
            {
                // 至少保留一天，避免每日提醒永远不触发
                reminder.Weekdays = WeekdayMask.All;
            }

            reminder.ActiveStart = NormalizeTimeText(reminder.ActiveStart, "09:00");
            reminder.ActiveEnd = NormalizeTimeText(reminder.ActiveEnd, "18:00");

            // 旧配置中内置提醒没有分类字段，按 ID 补全；自定义清空由数据版本决定
            if (reminder.Id == "builtin.water")
            {
                reminder.Category = ReminderCategory.Water;
            }
            else if (reminder.Id == "builtin.sit")
            {
                reminder.Category = ReminderCategory.Sit;
            }
            else if (reminder.Id == "preset.eye")
            {
                reminder.Category = ReminderCategory.Eye;
            }
            else if (reminder.Id == "preset.stretch")
            {
                reminder.Category = ReminderCategory.Stretch;
            }
        }

        Current.SnoozeMinutes = Math.Clamp(Math.Round(Current.SnoozeMinutes <= 0 ? 5 : Current.SnoozeMinutes), 1, 30);
        if (Current.DockAreaX is double dockX && (double.IsNaN(dockX) || double.IsInfinity(dockX)))
        {
            Current.DockAreaX = null;
        }

        if (Current.DockAreaY is double dockY && (double.IsNaN(dockY) || double.IsInfinity(dockY)))
        {
            Current.DockAreaY = null;
        }

        Current.QuietStart = NormalizeTimeText(Current.QuietStart, "23:00");
        Current.QuietEnd = NormalizeTimeText(Current.QuietEnd, "08:00");

        Current.Sounds ??= new SoundSettings();
        Current.Sounds.MasterVolume = Math.Clamp(Current.Sounds.MasterVolume, 0, 100);
        ClampSoundSlot(Current.Sounds.Click ??= new SoundSlotSettings { Enabled = false });
        ClampSoundSlot(Current.Sounds.Reminder ??= new SoundSlotSettings());
        ClampSoundSlot(Current.Sounds.Pomodoro ??= new SoundSlotSettings());

        Current.Hotkeys ??= new HotkeySettings();
        ClampHotkey(Current.Hotkeys.TogglePet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+P" });
        ClampHotkey(Current.Hotkeys.NextPet ??= new HotkeyBinding { Gesture = "Ctrl+Alt+N" });
        ClampHotkey(Current.Hotkeys.PomodoroToggle ??= new HotkeyBinding { Gesture = "Ctrl+Alt+Space" });
        ClampHotkey(Current.Hotkeys.MuteReminders ??= new HotkeyBinding { Gesture = "Ctrl+Alt+M" });
        ClampHotkey(Current.Hotkeys.ToggleLock ??= new HotkeyBinding { Gesture = "Ctrl+Alt+L" });
    }

    private static void ClampSoundSlot(SoundSlotSettings slot)
    {
        slot.Volume = Math.Clamp(slot.Volume, 0, 100);
    }

    private static string NormalizeAccent(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return "#60A5FA";
        }

        var text = hex.Trim();
        if (!text.StartsWith('#'))
        {
            text = "#" + text;
        }

        if (text.Length == 4)
        {
            // #RGB -> #RRGGBB
            text = $"#{text[1]}{text[1]}{text[2]}{text[2]}{text[3]}{text[3]}";
        }

        return text.Length == 7 && text[1..].All(Uri.IsHexDigit) ? text.ToUpperInvariant() : "#60A5FA";
    }

    private static void ClampHotkey(HotkeyBinding binding)
    {
        binding.Gesture ??= "";
        if (binding.Gesture.Length > 40)
        {
            binding.Gesture = binding.Gesture[..40];
        }
    }

    private static string NormalizeTimeText(string? text, string fallback)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return fallback;
        }

        var trimmed = text.Trim();
        return trimmed.Length > 5 ? trimmed[..5] : trimmed;
    }

    private static bool HasJsonProperty(string json, string name)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            return doc.RootElement.TryGetProperty(name, out _);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>旧版只有喝水 / 久坐两项开关与间隔，迁移到新的提醒列表。</summary>
    private bool MigrateLegacyReminders(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            var root = doc.RootElement;
            var waterInterval = GetDouble(root, "WaterIntervalMinutes", 45);
            var sitInterval = GetDouble(root, "SitIntervalMinutes", 60);

            Current.Reminders = ReminderDefinition.CreateDefaults();
            var water = Current.Reminders.FirstOrDefault(r => r.Id == "builtin.water");
            if (water != null)
            {
                water.IntervalMinutes = Math.Clamp(waterInterval > 0 ? waterInterval : 45, 1, 240);
            }

            var sit = Current.Reminders.FirstOrDefault(r => r.Id == "builtin.sit");
            if (sit != null)
            {
                sit.IntervalMinutes = Math.Clamp(sitInterval > 0 ? sitInterval : 60, 1, 240);
            }

            // 新版本内置健康提醒默认开启（旧版的喝水 / 久坐开关默认关闭且很少有人手动开过）
            Current.SchemaVersion = 4;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static double GetDouble(JsonElement root, string name, double fallback)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase) &&
                property.Value.ValueKind == JsonValueKind.Number &&
                property.Value.TryGetDouble(out var value))
            {
                return value;
            }
        }

        return fallback;
    }
}
