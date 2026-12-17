using System.IO;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>管理三个提示音位（点击互动 / 提醒 / 番茄钟完成）的自定义音频文件（WAV / MP3）。</summary>
public sealed class SoundAssetService
{
    private static readonly string[] AllowedExtensions = [".wav", ".mp3"];

    private readonly string _directory;

    public SoundAssetService(SettingsService settings)
    {
        _directory = settings.Paths.CustomSoundsDirectory;
    }

    public string DirectoryPath => _directory;

    public static string GetKey(SoundSlot slot) => slot switch
    {
        SoundSlot.Click => "click",
        SoundSlot.Reminder => "reminder",
        SoundSlot.Pomodoro => "pomodoro",
        _ => "reminder",
    };

    public string? FindCustomFile(SoundSlot slot)
    {
        var key = GetKey(slot);
        if (!Directory.Exists(_directory))
        {
            return null;
        }

        try
        {
            foreach (var ext in AllowedExtensions)
            {
                var path = Path.Combine(_directory, key + ext);
                if (File.Exists(path))
                {
                    return path;
                }
            }
        }
        catch
        {
            // 忽略目录访问失败
        }

        return null;
    }

    public bool HasCustom(SoundSlot slot) => FindCustomFile(slot) != null;

    public string GetDisplayName(SoundSlot slot)
    {
        var file = FindCustomFile(slot);
        return file == null ? "" : Path.GetFileName(file);
    }

    public void Import(SoundSlot slot, string sourcePath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("找不到音频文件", sourcePath);
        }

        var ext = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException("仅支持 WAV 或 MP3 音频文件");
        }

        var key = GetKey(slot);
        Directory.CreateDirectory(_directory);
        foreach (var old in Directory.GetFiles(_directory, key + ".*"))
        {
            try
            {
                File.Delete(old);
            }
            catch
            {
                // 删除旧文件失败时忽略
            }
        }

        File.Copy(sourcePath, Path.Combine(_directory, key + ext), overwrite: true);
    }

    public void Reset(SoundSlot slot)
    {
        var key = GetKey(slot);
        if (!Directory.Exists(_directory))
        {
            return;
        }

        try
        {
            foreach (var file in Directory.GetFiles(_directory, key + ".*"))
            {
                try
                {
                    File.Delete(file);
                }
                catch
                {
                    // 忽略单个文件删除失败
                }
            }
        }
        catch
        {
            // 忽略目录访问失败
        }
    }
}
