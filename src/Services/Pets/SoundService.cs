using System.IO;
using System.Windows;
using System.Windows.Media;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>
/// 播放提示音与动作音效：自定义音频与动作自带 WAV 统一走 MediaPlayer 以支持总音量；
/// 未导入自定义音频时回退系统提示音（音量由 Windows 控制）。
/// </summary>
public sealed class SoundService : IDisposable
{
    private readonly SettingsService _settings;
    private readonly Dictionary<string, string?> _cache = new();
    private readonly string _cacheDir;
    private MediaPlayer? _slotPlayer;
    private MediaPlayer? _actionPlayer;

    public SoundAssetService Assets { get; }

    /// <summary>最近一次播放记录（槽位 / 文件 / 实际音量），用于日志与诊断。</summary>
    public string LastPlay { get; private set; } = "";

    public SoundService(SettingsService settings)
    {
        _settings = settings;
        _cacheDir = Path.Combine(settings.Paths.CacheDirectory, "sounds");
        Assets = new SoundAssetService(settings);
    }

    public double MasterVolume
    {
        get
        {
            var sounds = _settings.Current.Sounds ??= new SoundSettings();
            return Math.Clamp(sounds.MasterVolume, 0, 100);
        }
    }

    /// <summary>播放素材包动作自带的音效（WAV / 其它 MediaPlayer 支持的格式），受总音量控制。</summary>
    public void Play(string? uriOrPath)
    {
        if (string.IsNullOrWhiteSpace(uriOrPath))
        {
            return;
        }

        var path = Resolve(uriOrPath);
        if (path == null)
        {
            LogService.Warn($"动作音效文件不存在或无法读取：{uriOrPath}");
            return;
        }

        var volume = MasterVolume / 100.0;
        PlayWith(_actionPlayer ??= new MediaPlayer(), path, volume, stopOther: _slotPlayer);
        LastPlay = $"action:{Path.GetFileName(path)}@{volume * 100:F0}%";
    }

    public SoundSlotSettings GetSlotSettings(SoundSlot slot)
    {
        var sounds = _settings.Current.Sounds ??= new SoundSettings();
        return slot switch
        {
            SoundSlot.Click => sounds.Click ??= new SoundSlotSettings { Enabled = false },
            SoundSlot.Pomodoro => sounds.Pomodoro ??= new SoundSlotSettings(),
            _ => sounds.Reminder ??= new SoundSlotSettings(),
        };
    }

    /// <summary>按提示音位播放（受全局互动音效开关与对应音效位开关控制）；无自定义文件时使用内置系统提示音。</summary>
    public void PlaySlot(SoundSlot slot, bool ignoreEnabled = false, bool ignoreGlobal = false)
    {
        if (!ignoreGlobal && !_settings.Current.SoundEnabled)
        {
            return;
        }

        var slotSettings = GetSlotSettings(slot);
        if (!ignoreEnabled && !slotSettings.Enabled)
        {
            return;
        }

        var custom = Assets.FindCustomFile(slot);
        if (custom != null)
        {
            var volume = Math.Clamp((MasterVolume / 100.0) * (slotSettings.Volume / 100.0), 0.0, 1.0);
            PlayWith(_slotPlayer ??= new MediaPlayer(), custom, volume, stopOther: _actionPlayer);
            LastPlay = $"slot:{slot}:{Path.GetFileName(custom)}@{volume * 100:F0}%";
            return;
        }

        try
        {
            if (slot == SoundSlot.Click)
            {
                System.Media.SystemSounds.Beep.Play();
            }
            else
            {
                System.Media.SystemSounds.Asterisk.Play();
            }

            LastPlay = $"system:{slot}";
        }
        catch
        {
            // 系统提示音播放失败时忽略
        }
    }

    /// <summary>设置页试听：忽略开关与全局静音。</summary>
    public void PreviewSlot(SoundSlot slot)
    {
        PlaySlot(slot, ignoreEnabled: true, ignoreGlobal: true);
    }

    private static void PlayWith(MediaPlayer player, string path, double volume, MediaPlayer? stopOther)
    {
        try
        {
            stopOther?.Stop();
            player.Stop();
            player.Open(new Uri(path, UriKind.Absolute));
            player.Volume = Math.Clamp(volume, 0.0, 1.0);
            player.Play();
        }
        catch
        {
            // 音频播放失败不影响其余功能
        }
    }

    public void Stop()
    {
        try
        {
            _slotPlayer?.Stop();
            _slotPlayer?.Close();
            _actionPlayer?.Stop();
            _actionPlayer?.Close();
        }
        catch
        {
            // 忽略停止失败
        }
    }

    private string? Resolve(string uriText)
    {
        if (_cache.TryGetValue(uriText, out var cached))
        {
            if (cached != null && File.Exists(cached))
            {
                return cached;
            }

            if (cached == null)
            {
                return null;
            }
        }

        if (File.Exists(uriText))
        {
            _cache[uriText] = uriText;
            return uriText;
        }

        if (!uriText.StartsWith("pack://", StringComparison.OrdinalIgnoreCase))
        {
            _cache[uriText] = null;
            return null;
        }

        try
        {
            var info = Application.GetResourceStream(new Uri(uriText, UriKind.Absolute));
            if (info == null)
            {
                _cache[uriText] = null;
                return null;
            }

            Directory.CreateDirectory(_cacheDir);
            var slash = uriText.LastIndexOf('/');
            var name = slash >= 0 ? uriText[(slash + 1)..] : "sound.wav";
            var path = Path.Combine(_cacheDir, name);
            using (var stream = info.Stream)
            using (var file = File.Create(path))
            {
                stream.CopyTo(file);
            }

            _cache[uriText] = path;
            return path;
        }
        catch
        {
            _cache[uriText] = null;
            return null;
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
