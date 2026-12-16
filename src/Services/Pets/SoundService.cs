using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace DesktopPet.Services;

public sealed class SoundService : IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFilename = 0x00020000;

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool PlaySound(string? pszSound, IntPtr hmod, uint fdwSound);

    private readonly Dictionary<string, string?> _cache = new();
    private readonly string _cacheDir;

    public SoundService(SettingsService settings)
    {
        _cacheDir = Path.Combine(settings.Paths.CacheDirectory, "sounds");
    }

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

    public void Stop()
    {
        PlaySound(null, IntPtr.Zero, 0);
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
