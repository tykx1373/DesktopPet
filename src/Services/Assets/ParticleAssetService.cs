using System.IO;
using System.Windows.Media.Imaging;

namespace DesktopPet.Services;

/// <summary>管理每类粒子可选的用户自定义图片（导入时自动抠除纯色背景并归一化尺寸）。</summary>
public sealed class ParticleAssetService
{
    private readonly CustomAssetService _processor;
    private readonly string _directory;
    private readonly Dictionary<ParticleKind, BitmapSource?> _cache = new();

    public ParticleAssetService(SettingsService settings)
    {
        _processor = new CustomAssetService(settings);
        _directory = settings.Paths.CustomParticlesDirectory;
    }

    public string DirectoryPath => _directory;

    public static string GetFileName(ParticleKind kind) => kind.ToString().ToLowerInvariant() + ".png";

    public string GetImagePath(ParticleKind kind) => Path.Combine(_directory, GetFileName(kind));

    public bool HasCustomImage(ParticleKind kind) => File.Exists(GetImagePath(kind));

    public void ImportImage(ParticleKind kind, string sourcePath)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("找不到图片文件", sourcePath);
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetParticle_" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            _processor.ExportFrames(sourcePath, tempDir, maxFrames: 1);
            var frame = Path.Combine(tempDir, "000.png");
            if (!File.Exists(frame))
            {
                throw new InvalidOperationException("无法读取图片内容");
            }

            Directory.CreateDirectory(_directory);
            File.Copy(frame, GetImagePath(kind), overwrite: true);
            _cache.Remove(kind);
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
            catch
            {
                // 忽略临时目录清理失败
            }
        }
    }

    public void ResetImage(ParticleKind kind)
    {
        try
        {
            var path = GetImagePath(kind);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // 删除失败时保持原图，下次重试
        }

        _cache.Remove(kind);
    }

    public BitmapSource? GetImage(ParticleKind kind)
    {
        if (_cache.TryGetValue(kind, out var cached))
        {
            return cached;
        }

        BitmapSource? image = null;
        try
        {
            var path = GetImagePath(kind);
            if (File.Exists(path))
            {
                var bytes = File.ReadAllBytes(path);
                using var stream = new MemoryStream(bytes);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
                image = bitmap;
            }
        }
        catch
        {
            image = null;
        }

        _cache[kind] = image;
        return image;
    }
}
