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

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReminderCategory
{
    General,
    Water,
    Sit,
    Eye,
    Stretch,
}

/// <summary>每日提醒生效的星期（位掩码，周一到周日）。</summary>
[Flags]
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WeekdayMask
{
    None = 0,
    Mon = 1,
    Tue = 2,
    Wed = 4,
    Thu = 8,
    Fri = 16,
    Sat = 32,
    Sun = 64,
    Workdays = Mon | Tue | Wed | Thu | Fri,
    Weekend = Sat | Sun,
    All = 127,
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

    /// <summary>用于健康统计分类（喝水 / 久坐 / 护眼 / 拉伸 / 其他）。</summary>
    public ReminderCategory Category { get; set; } = ReminderCategory.General;

    /// <summary>每日提醒生效的星期（默认每天）；间隔提醒忽略此项。</summary>
    public WeekdayMask Weekdays { get; set; } = WeekdayMask.All;

    /// <summary>间隔提醒是否只在指定时段内触发（如工作时段 09:00–18:00）。</summary>
    public bool ActiveHoursEnabled { get; set; }

    public string ActiveStart { get; set; } = "09:00";

    public string ActiveEnd { get; set; } = "18:00";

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
            Category = ReminderCategory.Water,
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
            Category = ReminderCategory.Sit,
        },
    ];

    public static ReminderDefinition? CreatePreset(string key) => key switch
    {
        "preset.eye" => new ReminderDefinition
        {
            Id = "preset.eye",
            Name = "护眼提醒",
            Enabled = false,
            Type = ReminderType.Interval,
            IntervalMinutes = 20,
            Message = "看看远处 20 秒，让眼睛歇一歇～",
            Style = ReminderStyle.General,
            Sound = true,
            Category = ReminderCategory.Eye,
        },
        "preset.stretch" => new ReminderDefinition
        {
            Id = "preset.stretch",
            Name = "肩颈拉伸",
            Enabled = false,
            Type = ReminderType.Interval,
            IntervalMinutes = 45,
            Message = "起来转转肩颈，放松一下吧～",
            Style = ReminderStyle.Stretch,
            Sound = true,
            Category = ReminderCategory.Stretch,
        },
        "preset.breathe" => new ReminderDefinition
        {
            Id = "preset.breathe",
            Name = "深呼吸",
            Enabled = false,
            Type = ReminderType.Interval,
            IntervalMinutes = 60,
            Message = "停下来做几次深呼吸，放松一下～",
            Style = ReminderStyle.Cheer,
            Sound = true,
            Category = ReminderCategory.General,
        },
        "preset.move" => new ReminderDefinition
        {
            Id = "preset.move",
            Name = "起身走动",
            Enabled = false,
            Type = ReminderType.Interval,
            IntervalMinutes = 50,
            Message = "起身走两步，顺便喝口水吧～",
            Style = ReminderStyle.Water,
            Sound = true,
            Category = ReminderCategory.Water,
        },
        "preset.noon" => new ReminderDefinition
        {
            Id = "preset.noon",
            Name = "午间休息",
            Enabled = false,
            Type = ReminderType.Daily,
            TimeText = "12:00",
            Message = "午休时间到，闭眼休息一会儿吧～",
            Style = ReminderStyle.General,
            Sound = true,
            Category = ReminderCategory.General,
        },
        _ => null,
    };
}
