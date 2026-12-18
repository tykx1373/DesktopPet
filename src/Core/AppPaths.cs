using System.IO;

namespace DesktopPet.Core;

/// <summary>统一集中管理应用数据目录，便于定位配置、素材包与自定义资源。</summary>
public sealed class AppPaths
{
    public string DataDirectory { get; }

    public string SettingsFile { get; }

    public string StatsFile { get; }

    public string PacksDirectory { get; }

    public string CustomDirectory { get; }

    public string CustomPetsDirectory { get; }

    public string CustomReactionsDirectory { get; }

    public string CustomParticlesDirectory { get; }

    public string CustomSoundsDirectory { get; }

    /// <summary>每日自动备份目录（仅设置与统计，不含素材）。</summary>
    public string BackupsDirectory { get; }

    public string CacheDirectory { get; }

    public string BuiltinDirectory { get; }

    public AppPaths(string? dataDirectory = null)
    {
        DataDirectory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DesktopPet");
        SettingsFile = Path.Combine(DataDirectory, "settings.json");
        StatsFile = Path.Combine(DataDirectory, "stats.json");
        PacksDirectory = Path.Combine(DataDirectory, "packs");
        CustomDirectory = Path.Combine(DataDirectory, "custom");
        CustomPetsDirectory = Path.Combine(CustomDirectory, "pets");
        CustomReactionsDirectory = Path.Combine(CustomDirectory, "reactions");
        CustomParticlesDirectory = Path.Combine(CustomDirectory, "particles");
        CustomSoundsDirectory = Path.Combine(CustomDirectory, "sounds");
        BackupsDirectory = Path.Combine(DataDirectory, "backups");
        CacheDirectory = Path.Combine(DataDirectory, "cache");
        BuiltinDirectory = Path.Combine(DataDirectory, "builtin");
    }
}
