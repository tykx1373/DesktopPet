using System.Text.Json.Serialization;

namespace DesktopPet.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReminderType
{
    Interval,
    Daily,
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReminderStyle
{
    General,
    Water,
    Stretch,
    Cheer,
}

/// <summary>一条可自定义的提醒：间隔重复或每日定时，自带气泡台词、动作/粒子风格与提示音开关。</summary>
public sealed class ReminderDefinition
{
    public string Id { get; set; } = "reminder-" + Guid.NewGuid().ToString("N")[..8];

    public string Name { get; set; } = "提醒";

    public bool Enabled { get; set; }

    public ReminderType Type { get; set; } = ReminderType.Interval;

    public double IntervalMinutes { get; set; } = 30;

    public string TimeText { get; set; } = "09:00";

    public string Message { get; set; } = "休息一下吧～";

    public ReminderStyle Style { get; set; } = ReminderStyle.General;

    public bool Sound { get; set; } = true;

    public static List<ReminderDefinition> CreateDefaults() =>
    [
        new()
        {
            Id = "builtin.water",
            Name = "喝水提醒",
            Enabled = true,
            Type = ReminderType.Interval,
            IntervalMinutes = 45,
            Message = "该喝水啦，补充点水分吧！",
            Style = ReminderStyle.Water,
            Sound = true,
        },
        new()
        {
            Id = "builtin.sit",
            Name = "久坐提醒",
            Enabled = true,
            Type = ReminderType.Interval,
            IntervalMinutes = 60,
            Message = "坐太久啦，起来活动一下吧！",
            Style = ReminderStyle.Stretch,
            Sound = true,
        },
    ];
}
