using System.Text.Json.Serialization;

namespace DesktopPet.Models;

/// <summary>专注期间定时提醒的处理方式。</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FocusReminderMode
{
    /// <summary>照常弹出提醒。</summary>
    Normal,

    /// <summary>只记日志，不弹气泡、不响提示音、不计入统计。</summary>
    Silent,

    /// <summary>暂存到专注结束（进入休息）时合并提示一次。</summary>
    DelayToBreak,
}

public sealed class PomodoroSettings
{
    public double FocusMinutes { get; set; } = 25;

    public double BreakMinutes { get; set; } = 5;

    public bool QuietWhileFocus { get; set; } = true;

    public string FocusDoneMessage { get; set; } = "专注完成，休息一下吧～";

    public string BreakDoneMessage { get; set; } = "休息结束，继续加油！";

    public bool SoundEnabled { get; set; } = true;

    /// <summary>每完成 N 轮专注后进入长休息。</summary>
    public bool LongBreakEnabled { get; set; } = true;

    public int LongBreakEveryRounds { get; set; } = 4;

    public int LongBreakMinutes { get; set; } = 15;

    /// <summary>专注自然结束后自动进入休息；关闭后停在未开始状态。</summary>
    public bool AutoStartBreak { get; set; } = true;

    /// <summary>休息自然结束后自动开始下一轮专注；默认关闭，回到未开始状态。</summary>
    public bool AutoStartNextFocus { get; set; }

    /// <summary>今日专注目标轮数（开启后达成时提示一次）。</summary>
    public bool DailyGoalEnabled { get; set; } = true;

    public int DailyGoalRounds { get; set; } = 4;

    /// <summary>专注期间定时提醒的处理方式。</summary>
    public FocusReminderMode FocusReminderMode { get; set; } = FocusReminderMode.Normal;
}
