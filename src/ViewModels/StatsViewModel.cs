using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public sealed record StatsRangeOption(int Days, string Label);

public sealed class StatsBarViewModel
{
    public string Label { get; init; } = "";

    public double Height { get; init; } = 3;

    public double BarWidth { get; init; } = 16;

    public string Tooltip { get; init; } = "";
}

public sealed class ReminderStatRow
{
    public string Name { get; init; } = "";

    public int Count { get; init; }

    public string CountText { get; init; } = "";

    public double SharePercent { get; init; }

    public string ShareText { get; init; } = "";
}

/// <summary>统计详情窗口：近 7 / 30 天趋势、各类提醒占比与 CSV 导出。</summary>
public partial class StatsViewModel : ObservableObject
{
    private readonly SettingsService _settings;
    private readonly StatsService _stats;
    private readonly FileDialogService _dialogs;

    [ObservableProperty]
    private int _rangeDays = 7;

    [ObservableProperty]
    private string _totalSummary = "";

    [ObservableProperty]
    private string _averageSummary = "";

    [ObservableProperty]
    private string _reminderSummary = "";

    [ObservableProperty]
    private string _rangeTitle = "近 7 天";

    [ObservableProperty]
    private int _barColumns = 7;

    [ObservableProperty]
    private string _statusMessage = "";

    public ObservableCollection<StatsBarViewModel> Bars { get; } = [];

    public ObservableCollection<ReminderStatRow> ReminderRows { get; } = [];

    public IReadOnlyList<StatsRangeOption> RangeOptions { get; } =
    [
        new(7, "近 7 天"),
        new(30, "近 30 天"),
    ];

    public StatsViewModel(SettingsService settings, StatsService stats, FileDialogService dialogs)
    {
        _settings = settings;
        _stats = stats;
        _dialogs = dialogs;
        _stats.Changed += Refresh;
        Refresh();
    }

    partial void OnRangeDaysChanged(int value)
    {
        Refresh();
    }

    public void Refresh()
    {
        var days = RangeDays == 30 ? 30 : 7;
        RangeTitle = days == 30 ? "近 30 天" : "近 7 天";
        BarColumns = days == 30 ? 10 : 7;

        var list = _stats.GetRecentDays(days);
        var totalRounds = list.Sum(d => d.FocusRounds);
        var totalMinutes = list.Sum(d => d.FocusMinutes);
        var activeDays = list.Count(d => d.FocusRounds > 0 || d.Reminders.Values.Any(v => v > 0));
        var averageMinutes = days == 0 ? 0 : totalMinutes / (double)days;

        if (!_settings.Current.StatsEnabled)
        {
            StatusMessage = "统计已关闭：当前显示的是之前记录的数据；可在「提醒」页重新开启记录统计";
        }
        else
        {
            StatusMessage = "";
        }

        TotalSummary = $"专注 {totalRounds} 轮 · 共 {totalMinutes} 分钟";
        AverageSummary = string.Create(
            CultureInfo.InvariantCulture,
            $"日均 {averageMinutes:F1} 分钟 · 有记录 {activeDays} 天 · 连续专注 {_stats.GetFocusStreakDays()} 天");

        var totals = _stats.GetReminderTotals(days);
        var all = totals.Values.Sum();
        var water = totals.GetValueOrDefault(ReminderCategory.Water);
        var sit = totals.GetValueOrDefault(ReminderCategory.Sit);
        var eye = totals.GetValueOrDefault(ReminderCategory.Eye);
        var stretch = totals.GetValueOrDefault(ReminderCategory.Stretch);
        var other = totals.GetValueOrDefault(ReminderCategory.General);
        ReminderSummary = $"{RangeTitle}共弹出提醒 {all} 次（喝水 {water} · 久坐 {sit} · 护眼 {eye} · 拉伸 {stretch} · 其他 {other}）";

        ReminderRows.Clear();
        void AddRow(string name, int count)
        {
            var share = all > 0 ? count * 100.0 / all : 0;
            ReminderRows.Add(new ReminderStatRow
            {
                Name = name,
                Count = count,
                CountText = $"{count} 次",
                SharePercent = Math.Round(share, 1),
                ShareText = all > 0 ? $"{share:F0}%" : "—",
            });
        }

        AddRow("喝水", water);
        AddRow("起身 / 久坐", sit);
        AddRow("护眼", eye);
        AddRow("拉伸 / 活动", stretch);
        AddRow("其他", other);

        var maxMinutes = Math.Max(1, list.Max(d => d.FocusMinutes));
        var barWidth = days == 30 ? 8.0 : 16.0;
        Bars.Clear();
        foreach (var day in list)
        {
            var height = day.FocusMinutes <= 0 ? 3.0 : Math.Max(6.0, 56.0 * day.FocusMinutes / maxMinutes);
            var label = days == 30
                ? day.Date.Day.ToString(CultureInfo.InvariantCulture)
                : day.Date.DayOfWeek switch
                {
                    DayOfWeek.Monday => "一",
                    DayOfWeek.Tuesday => "二",
                    DayOfWeek.Wednesday => "三",
                    DayOfWeek.Thursday => "四",
                    DayOfWeek.Friday => "五",
                    DayOfWeek.Saturday => "六",
                    _ => "日",
                };
            Bars.Add(new StatsBarViewModel
            {
                Label = label,
                Height = Math.Round(height, 1),
                BarWidth = barWidth,
                Tooltip = $"{day.Date:MM-dd}：专注 {day.FocusRounds} 轮 · {day.FocusMinutes} 分钟 · 提醒 {day.Reminders.Values.Sum()} 次",
            });
        }
    }

    [RelayCommand]
    private void ExportCsv()
    {
        var path = _dialogs.SaveCsvFile($"DesktopPet-Stats-{DateTime.Now:yyyyMMdd}.csv");
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        try
        {
            var count = _stats.ExportCsv(path, 30);
            StatusMessage = $"已导出统计（最近 {count} 天）：{path}";
            LogService.Info($"导出统计 CSV：{path}，天数={count}");
            MessageBox.Show($"统计已导出到：\n{path}\n\n可直接用 Excel 打开。", "导出统计", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            LogService.Error("导出统计失败", ex);
            StatusMessage = $"导出统计失败：{ex.Message}";
            MessageBox.Show(ex.Message, "导出统计失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
