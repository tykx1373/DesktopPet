using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using DesktopPet.Core;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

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
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                Current = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            Current = new AppSettings();
        }

        Clamp();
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
        Current.BubbleLines ??= [];
        Current.WaterIntervalMinutes = Math.Clamp(Current.WaterIntervalMinutes, 5, 240);
        Current.SitIntervalMinutes = Math.Clamp(Current.SitIntervalMinutes, 5, 240);
        Current.SelectedPetId ??= "";

        Current.RemovedReactionIds ??= [];
    }
}
