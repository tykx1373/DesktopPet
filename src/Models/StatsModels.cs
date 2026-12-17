namespace DesktopPet.Models;

public sealed class DailyStats
{
    public int FocusRounds { get; set; }

    public int FocusMinutes { get; set; }

    public Dictionary<string, int> Reminders { get; set; } = new(StringComparer.Ordinal);
}

public sealed class StatsData
{
    public int Version { get; set; } = 1;

    public Dictionary<string, DailyStats> Days { get; set; } = new(StringComparer.Ordinal);
}

public sealed record FocusDayStat(DateOnly Date, int Rounds, int Minutes);
