using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>本地专注与健康提醒统计：按天聚合，保留最近 30 天，数据保存在 stats.json 并随备份迁移。</summary>
public sealed class StatsService
{
    private const int KeepDays = 30;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly SettingsService _settings;
    private readonly string _filePath;
    private StatsData _data = new();

    public event Action? Changed;

    public StatsService(SettingsService settings)
    {
        _settings = settings;
        _filePath = settings.Paths.StatsFile;
        Load();
    }

    public void Reload()
    {
        Load();
        Changed?.Invoke();
    }

    public void NotifyChanged() => Changed?.Invoke();

    private void Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                _data = JsonSerializer.Deserialize<StatsData>(json, JsonOptions) ?? new StatsData();
            }
            else
            {
                _data = new StatsData();
            }
        }
        catch
        {
            _data = new StatsData();
        }

        _data.Days ??= new Dictionary<string, DailyStats>(StringComparer.Ordinal);
        foreach (var key in _data.Days.Keys.ToList())
        {
            _data.Days[key] ??= new DailyStats();
            _data.Days[key].Reminders ??= new Dictionary<string, int>(StringComparer.Ordinal);
        }

        // 旧数据裁剪
        var cutoff = DateOnly.FromDateTime(DateTime.Now).AddDays(-(KeepDays - 1));
        foreach (var key in _data.Days.Keys.ToList())
        {
            if (!TryParseKey(key, out var date) || date < cutoff)
            {
                _data.Days.Remove(key);
            }
        }
    }

    public void RecordFocus(int minutes)
    {
        if (!_settings.Current.StatsEnabled || minutes <= 0)
        {
            return;
        }

        var day = Today();
        day.FocusRounds++;
        day.FocusMinutes += minutes;
        Save();
        Changed?.Invoke();
    }

    public void RecordReminder(ReminderDefinition reminder)
    {
        if (!_settings.Current.StatsEnabled)
        {
            return;
        }

        var key = reminder.Category.ToString();
        var day = Today();
        day.Reminders.TryGetValue(key, out var count);
        day.Reminders[key] = count + 1;
        Save();
        Changed?.Invoke();
    }

    public int TodayFocusRounds => Today().FocusRounds;

    public int TodayFocusMinutes => Today().FocusMinutes;

    public int TodayReminderCount(ReminderCategory category)
    {
        return Today().Reminders.TryGetValue(category.ToString(), out var count) ? count : 0;
    }

    public IReadOnlyList<FocusDayStat> GetRecentFocusDays(int days = 7)
    {
        days = Math.Clamp(days, 1, KeepDays);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var list = new List<FocusDayStat>(days);
        for (var i = days - 1; i >= 0; i--)
        {
            var date = today.AddDays(-i);
            var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (_data.Days.TryGetValue(key, out var day))
            {
                list.Add(new FocusDayStat(date, day.FocusRounds, day.FocusMinutes));
            }
            else
            {
                list.Add(new FocusDayStat(date, 0, 0));
            }
        }

        return list;
    }

    public (int Rounds, int Minutes) GetFocusTotals(int days)
    {
        var list = GetRecentFocusDays(days);
        return (list.Sum(d => d.Rounds), list.Sum(d => d.Minutes));
    }

    /// <summary>连续专注天数：今天未开始则从昨天往前数，直到遇到没有专注记录的一天。</summary>
    public int GetFocusStreakDays()
    {
        var date = DateOnly.FromDateTime(DateTime.Now);
        if (GetDay(date).FocusRounds <= 0)
        {
            date = date.AddDays(-1);
        }

        var streak = 0;
        for (var i = 0; i < KeepDays; i++)
        {
            var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (!_data.Days.TryGetValue(key, out var day) || day.FocusRounds <= 0)
            {
                break;
            }

            streak++;
            date = date.AddDays(-1);
        }

        return streak;
    }

    public void ClearAll()
    {
        _data = new StatsData();
        Save();
        Changed?.Invoke();
    }

    private DailyStats Today()
    {
        return GetDay(DateOnly.FromDateTime(DateTime.Now));
    }

    private DailyStats GetDay(DateOnly date)
    {
        var key = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!_data.Days.TryGetValue(key, out var day))
        {
            day = new DailyStats();
            _data.Days[key] = day;
        }

        return day;
    }

    private void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(_filePath, JsonSerializer.Serialize(_data, JsonOptions));
        }
        catch
        {
            // 统计写入失败不影响运行
        }
    }

    private static bool TryParseKey(string key, out DateOnly date)
    {
        return DateOnly.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }
}
