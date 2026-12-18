using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using DesktopPet.Core;
using DesktopPet.Models;
using DesktopPet.ViewModels;

namespace DesktopPet.Services;

/// <summary>
/// 命令行自检（--selftest）：在临时目录里跑一遍配置迁移、提醒排程、统计、备份、诊断包等核心逻辑，
/// 结果写入日志与 %TEMP%\DesktopPet-selftest.txt，全部通过返回 true。
/// </summary>
public static class SelfTestService
{
    public static bool Run(AppPaths realPaths)
    {
        var lines = new List<string>();
        var failed = 0;

        void Check(string name, bool ok, string detail = "")
        {
            if (!ok)
            {
                failed++;
            }

            var line = $"[{(ok ? "PASS" : "FAIL")}] {name}{(detail.Length > 0 ? " - " + detail : "")}";
            lines.Add(line);
            if (ok)
            {
                LogService.Info($"自检 {line}");
            }
            else
            {
                LogService.Warn($"自检 {line}");
            }
        }

        var root = Path.Combine(Path.GetTempPath(), "DesktopPetSelfTest_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            // 1. 配置迁移 v3 -> v4 与默认值
            var paths = new AppPaths(root);
            Directory.CreateDirectory(paths.DataDirectory);
            File.WriteAllText(paths.SettingsFile, """
            {"SchemaVersion":3,"WanderEnabled":false,"DisplayHeight":180,"AccentColor":"#zzz",
             "Reminders":[{"Id":"builtin.water","Name":"喝水","Enabled":false,"Type":"Interval","IntervalMinutes":45,"TimeText":"09:00","Message":"喝水","Style":"Water","Sound":true,"Category":"Water"}],
             "Sounds":{"Click":{"Enabled":false,"Volume":70},"Reminder":{"Enabled":true,"Volume":80},"Pomodoro":{"Enabled":true,"Volume":80}}}
            """);
            var settings = new SettingsService(paths);
            settings.Load();
            Check("v3 配置升级到 Schema v4", settings.Current.SchemaVersion == 4, $"Schema={settings.Current.SchemaVersion}");
            Check("主题默认深色", settings.Current.Theme == AppThemeMode.Dark);
            Check("无效强调色被纠正", settings.Current.AccentColor == "#60A5FA", settings.Current.AccentColor);
            Check("总音量默认 100", Math.Abs(settings.Current.Sounds.MasterVolume - 100) < 0.01);
            Check("自动备份默认开启且保留 5 份", settings.Current.AutoBackupEnabled && settings.Current.AutoBackupKeepCount == 5);
            Check("长休息默认开启（4 轮 / 15 分钟）", settings.Current.Pomodoro.LongBreakEnabled && settings.Current.Pomodoro.LongBreakEveryRounds == 4 && settings.Current.Pomodoro.LongBreakMinutes == 15);
            Check("每日目标默认 4 轮", settings.Current.Pomodoro.DailyGoalEnabled && settings.Current.Pomodoro.DailyGoalRounds == 4);
            Check("专注期间提醒默认正常", settings.Current.Pomodoro.FocusReminderMode == FocusReminderMode.Normal);
            Check("提醒星期默认每天 / 工作时段关闭", settings.Current.Reminders[0].Weekdays == WeekdayMask.All && !settings.Current.Reminders[0].ActiveHoursEnabled);

            // 2. 提醒排程
            var wed = new DateTime(2026, 12, 16, 10, 0, 0); // 周三
            var workdays = ReminderService.ComputeNextDaily(wed, new TimeOnly(9, 0), WeekdayMask.Workdays);
            Check("工作日 09:00：周三已过时顺延到周四", workdays == new DateTime(2026, 12, 17, 9, 0, 0), workdays.ToString("yyyy-MM-dd HH:mm"));
            var sameDay = ReminderService.ComputeNextDaily(wed, new TimeOnly(18, 30), WeekdayMask.Workdays);
            Check("工作日 18:30：当天未到取当天", sameDay == new DateTime(2026, 12, 16, 18, 30, 0), sameDay.ToString("yyyy-MM-dd HH:mm"));
            var weekend = ReminderService.ComputeNextDaily(wed, new TimeOnly(9, 0), WeekdayMask.Weekend);
            Check("周末 09:00：周三时应顺延到周六", weekend == new DateTime(2026, 12, 19, 9, 0, 0), weekend.ToString("yyyy-MM-dd HH:mm"));
            var dailyAll = ReminderService.ComputeNextDaily(wed, new TimeOnly(9, 0), WeekdayMask.All);
            Check("每天 09:00：顺延到次日", dailyAll == new DateTime(2026, 12, 17, 9, 0, 0), dailyAll.ToString("yyyy-MM-dd HH:mm"));

            var activeReminder = new ReminderDefinition { Type = ReminderType.Interval, IntervalMinutes = 60, ActiveHoursEnabled = true, ActiveStart = "09:00", ActiveEnd = "18:00" };
            Check("工作时段内不变", ReminderService.AdjustToActiveHours(new DateTime(2026, 12, 16, 10, 0, 0), activeReminder) == new DateTime(2026, 12, 16, 10, 0, 0));
            Check("早于开始对齐到当天开始", ReminderService.AdjustToActiveHours(new DateTime(2026, 12, 16, 8, 0, 0), activeReminder) == new DateTime(2026, 12, 16, 9, 0, 0));
            Check("晚于结束对齐到次日开始", ReminderService.AdjustToActiveHours(new DateTime(2026, 12, 16, 19, 0, 0), activeReminder) == new DateTime(2026, 12, 17, 9, 0, 0));
            var overnight = new ReminderDefinition { Type = ReminderType.Interval, IntervalMinutes = 60, ActiveHoursEnabled = true, ActiveStart = "22:00", ActiveEnd = "06:00" };
            Check("跨夜工作时段：23:00 在时段内", ReminderService.IsWithinActiveHours(overnight, new DateTime(2026, 12, 16, 23, 0, 0)));
            Check("跨夜工作时段：12:00 对齐到 22:00", ReminderService.AdjustToActiveHours(new DateTime(2026, 12, 16, 12, 0, 0), overnight) == new DateTime(2026, 12, 16, 22, 0, 0));
            Check("免打扰跨夜判断", BuildQuietCheck());

            // 3. 番茄钟长休息判断
            var pomodoro = new PomodoroService(settings);
            var cycleField = typeof(PomodoroService).GetField("_completedFocusInCycle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            cycleField.SetValue(pomodoro, 2);
            var third = pomodoro.ShouldTakeLongBreak(); // 第 3 轮完成前：下一轮是第 3 轮
            cycleField.SetValue(pomodoro, 3);
            var fourth = pomodoro.ShouldTakeLongBreak(); // 第 4 轮完成：进入长休息
            cycleField.SetValue(pomodoro, 7);
            var eighth = pomodoro.ShouldTakeLongBreak();
            Check("长休息：第 3 轮后不进长休息、第 4 / 8 轮后进入", !third && fourth && eighth, $"third={third} fourth={fourth} eighth={eighth}");
            pomodoro.Dispose();

            // 4. 统计与 CSV
            var stats = new StatsService(settings);
            stats.RecordFocus(25);
            stats.RecordFocus(20);
            stats.RecordReminder(settings.Current.Reminders[0]);
            stats.RecordReminder(settings.Current.Reminders[0]);
            var goalBefore = stats.IsGoalCelebratedToday;
            stats.MarkGoalCelebratedToday();
            Check("统计今日专注", stats.TodayFocusRounds == 2 && stats.TodayFocusMinutes == 45, $"{stats.TodayFocusRounds} 轮 / {stats.TodayFocusMinutes} 分钟");
            Check("统计今日提醒", stats.TodayReminderCount(ReminderCategory.Water) == 2);
            Check("目标达成标记", !goalBefore && stats.IsGoalCelebratedToday);
            var csvPath = Path.Combine(root, "stats.csv");
            var csvDays = stats.ExportCsv(csvPath, 7);
            var csvBytes = File.ReadAllBytes(csvPath);
            var csvText = Encoding.UTF8.GetString(csvBytes).TrimStart('\uFEFF');
            var csvLines = csvText.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Check("导出 CSV 带 BOM 且行数正确", csvDays == 7 && csvBytes.Length > 3 && csvBytes[0] == 0xEF && csvBytes[1] == 0xBB && csvBytes[2] == 0xBF && csvLines.Length == 8, $"days={csvDays} lines={csvLines.Length}");
            Check("CSV 表头正确", csvLines[0].StartsWith("日期,专注轮数,专注分钟,喝水,久坐,护眼,拉伸,其他", StringComparison.Ordinal));
            var todayRow = csvLines[^1];
            Check("CSV 今日行包含 2 轮 / 45 分钟 / 2 次喝水", todayRow.Contains(",2,45,2,", StringComparison.Ordinal), todayRow.Trim());
            stats.Reload();
            Check("统计重载后一致", stats.TodayFocusRounds == 2 && stats.TodayFocusMinutes == 45);
            var days30 = stats.GetRecentDays(30);
            var totals = stats.GetReminderTotals(7);
            Check("最近 30 天完整数据与分类汇总", days30.Count == 30 && totals.GetValueOrDefault(ReminderCategory.Water) == 2, $"days={days30.Count} water={totals.GetValueOrDefault(ReminderCategory.Water)}");

            // 5. 轻量备份 / 自动备份轮换 / 恢复
            settings.Flush();
            var backup = new BackupService(settings);
            var lightZip = Path.Combine(root, "light.zip");
            backup.ExportSettingsOnly(lightZip);
            using (var zip = ZipFile.OpenRead(lightZip))
            {
                var names = zip.Entries.Select(e => e.FullName).ToList();
                Check("轻量备份只含设置与统计", names.Contains("settings.json") && names.Contains("stats.json") && names.Contains("backup.json") && !names.Any(n => n.StartsWith("packs/") || n.StartsWith("custom/")), string.Join(",", names));
            }

            var autoBackup = new AutoBackupService(settings, backup);
            // 预先放入 6 个旧日期文件，验证保留份数裁剪
            Directory.CreateDirectory(autoBackup.BackupDirectory);
            for (var i = 1; i <= 6; i++)
            {
                File.WriteAllText(Path.Combine(autoBackup.BackupDirectory, $"auto-2026010{i}.zip"), "old");
                File.SetLastWriteTime(Path.Combine(autoBackup.BackupDirectory, $"auto-2026010{i}.zip"), new DateTime(2026, 1, i));
            }

            settings.Current.AutoBackupKeepCount = 5;
            autoBackup.Create();
            var list = autoBackup.List();
            Check("自动备份创建当天一份并裁剪到保留份数", File.Exists(autoBackup.TodayPath) && list.Count == 5, $"count={list.Count}");
            var ensureAgain = autoBackup.EnsureToday();
            Check("当天已有自动备份时不重复创建", !ensureAgain);

            File.Delete(paths.SettingsFile);
            var restoreResult = backup.Restore(lightZip);
            Check("轻量备份可恢复设置与统计", restoreResult.HasSettings && File.Exists(paths.SettingsFile) && File.Exists(paths.StatsFile));
            var reloaded = new SettingsService(paths);
            reloaded.Load();
            Check("恢复后的设置保留统计开关等字段", reloaded.Current.DisplayHeight == 180 && reloaded.Current.SchemaVersion == 4);

            // 6. 诊断包
            var diagZip = Path.Combine(root, "diag.zip");
            new DiagnosticService(reloaded, new StatsService(reloaded)).Export(diagZip);
            using (var zip = ZipFile.OpenRead(diagZip))
            {
                var names = zip.Entries.Select(e => e.FullName).ToList();
                Check("诊断包含 diagnostic / 脱敏设置 / 统计", names.Contains("diagnostic.json") && names.Contains("settings.sanitized.json") && names.Contains("stats.json"), string.Join(",", names));
                using var reader = new StreamReader(zip.GetEntry("settings.sanitized.json")!.Open());
                var sanitized = reader.ReadToEnd();
                Check("诊断包脱敏去掉窗口与停靠坐标", !sanitized.Contains("WindowLeft", StringComparison.Ordinal) && !sanitized.Contains("DockAreaX", StringComparison.Ordinal));
            }

            // 7. 主题 / 声音 / 预设 / 权重
            Check("强调色解析", ThemeService.ParseColor("#A78BFA", Colors.Black) == System.Windows.Media.Color.FromRgb(0xA7, 0x8B, 0xFA));
            var sound = new SoundService(reloaded);
            reloaded.Current.Sounds.MasterVolume = 40;
            Check("声音总音量读取", Math.Abs(sound.MasterVolume - 40) < 0.01);
            sound.Dispose();
            Check("预设齐全", new[] { "preset.eye", "preset.stretch", "preset.breathe", "preset.move", "preset.noon" }.All(k => ReminderDefinition.CreatePreset(k) != null));
            var noon = ReminderDefinition.CreatePreset("preset.noon")!;
            Check("午间休息预设为每日 12:00", noon.Type == ReminderType.Daily && noon.TimeText == "12:00");
            Check("动作权重边界", PetViewModel.WeightedIndex([0.4, 1.0, 2.2], 0.0) == 0 && PetViewModel.WeightedIndex([0.4, 1.0, 2.2], 0.15) == 1 && PetViewModel.WeightedIndex([0.4, 1.0, 2.2], 0.99) == 2 && PetViewModel.WeightedIndex([0, 0, 0], 0.5) == -1);
            var weightSettings = new AppSettings();
            weightSettings.ReactionWeights["r.low"] = ReactionWeight.Low;
            weightSettings.ReactionWeights["r.high"] = ReactionWeight.High;
            Check("权重映射", Math.Abs(PetViewModel.ReactionWeightOf(weightSettings, "r.low") - 0.4) < 0.01 && Math.Abs(PetViewModel.ReactionWeightOf(weightSettings, "r.high") - 2.2) < 0.01 && Math.Abs(PetViewModel.ReactionWeightOf(weightSettings, "r.normal") - 1.0) < 0.01);

            // 8. 动作启用 / 停用与权重写回设置
            var reactionVm = new ReactionOptionViewModel(reloaded, "r.test", "测试动作", "内置 · 动作效果", false, null);
            reactionVm.Enabled = false;
            var disabledWritten = reloaded.Current.DisabledReactionIds.Contains("r.test");
            reactionVm.Enabled = true;
            var enabledRemoved = !reloaded.Current.DisabledReactionIds.Contains("r.test");
            reactionVm.Weight = ReactionWeight.High;
            var weightWritten = reloaded.Current.ReactionWeights.TryGetValue("r.test", out var storedWeight) && storedWeight == ReactionWeight.High;
            reactionVm.Weight = ReactionWeight.Normal;
            var normalRemoved = !reloaded.Current.ReactionWeights.ContainsKey("r.test");
            Check("动作开关与权重写回设置", disabledWritten && enabledRemoved && weightWritten && normalRemoved, $"disabled={disabledWritten} enabled={enabledRemoved} weight={weightWritten} normal={normalRemoved}");
        }
        catch (Exception ex)
        {
            failed++;
            lines.Add($"[FAIL] 自检异常：{ex.Message}");
            LogService.Error("自检异常", ex);
        }
        finally
        {
            try
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // 忽略清理失败
            }
        }

        lines.Add($"共 {(lines.Count - failed)} 项通过，{failed} 项失败");
        try
        {
            var reportPath = Path.Combine(Path.GetTempPath(), "DesktopPet-selftest.txt");
            File.WriteAllText(reportPath, string.Join(Environment.NewLine, lines), new UTF8Encoding(false));
            LogService.Info($"自检报告：{reportPath}");
        }
        catch
        {
            // 忽略报告写入失败
        }

        return failed == 0;
    }

    private static bool BuildQuietCheck()
    {
        var root = Path.Combine(Path.GetTempPath(), "DesktopPetQuiet_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(root);
        try
        {
            var paths = new AppPaths(root);
            Directory.CreateDirectory(paths.DataDirectory);
            var settings = new SettingsService(paths);
            settings.Load();
            settings.Current.QuietHoursEnabled = true;
            settings.Current.QuietStart = "23:00";
            settings.Current.QuietEnd = "08:00";
            var service = new ReminderService(settings);
            var inQuiet = service.IsInQuietHours(new DateTime(2026, 12, 16, 23, 30, 0));
            var morning = service.IsInQuietHours(new DateTime(2026, 12, 17, 7, 30, 0));
            var noon = service.IsInQuietHours(new DateTime(2026, 12, 17, 12, 0, 0));
            service.Dispose();
            return inQuiet && morning && !noon;
        }
        finally
        {
            try
            {
                Directory.Delete(root, true);
            }
            catch
            {
                // 忽略
            }
        }
    }
}
