namespace DesktopPet.Models;

public sealed class DailyStats
{
    public int FocusRounds { get; set; }

    public int FocusMinutes { get; set; }

    public Dictionary<string, int> Reminders { get; set; } = new(StringComparer.Ordinal);

    /// <summary>当日专注目标达成提示是否已展示过。</summary>
    public bool GoalCelebrated { get; set; }
}

public sealed class StatsData
{
    public int Version { get; set; } = 1;

    public Dictionary<string, DailyStats> Days { get; set; } = new(StringComparer.Ordinal);
}

public sealed record FocusDayStat(DateOnly Date, int Rounds, int Minutes);

/// <summary>某一天的完整统计（专注 + 各分类提醒次数）。</summary>
public sealed record StatsDay(
    DateOnly Date,
    int FocusRounds,
    int FocusMinutes,
    IReadOnlyDictionary<ReminderCategory, int> Reminders);
