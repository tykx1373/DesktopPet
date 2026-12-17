using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed class SoundService : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool PlaySound(string? pszSound, IntPtr hmod, uint fdwSound);

    private readonly SettingsService _settings;
    private readonly Dictionary<string, string?> _cache = new();
    private readonly string _cacheDir;
    private MediaPlayer? _player;

    public SoundAssetService Assets { get; }

    public SoundService(SettingsService settings)
    {
        _settings = settings;
        _cacheDir = Path.Combine(settings.Paths.CacheDirectory, "sounds");
        Assets = new SoundAssetService(settings);
    }

    /// <summary>播放素材包动作自带的 WAV 音效（使用系统 PlaySound，不占用自定义音效的媒体播放器）。</summary>
    public void Play(string? uriOrPath)
    {
        if (string.IsNullOrWhiteSpace(uriOrPath))
        {
            return;
        }

        var path = Resolve(uriOrPath);
        if (path == null)
        {
            return;
        }

        PlaySound(path, IntPtr.Zero, SndFilename | SndAsync | SndNoDefault);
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
            PlayMedia(custom, slotSettings.Volume / 100.0);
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

    private void PlayMedia(string path, double volume)
    {
        try
        {
            PlaySound(null, IntPtr.Zero, 0);
            _player ??= new MediaPlayer();
            _player.Stop();
            _player.Open(new Uri(path, UriKind.Absolute));
            _player.Volume = Math.Clamp(volume, 0.0, 1.0);
            _player.Play();
        }
        catch
        {
            // 自定义音频播放失败时不影响其余功能
        }
    }

    public void Stop()
    {
        PlaySound(null, IntPtr.Zero, 0);
        try
        {
            _player?.Stop();
            _player?.Close();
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
