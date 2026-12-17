using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using DesktopPet.Core;

namespace DesktopPet.Services;

/// <summary>将随程序内置的形象资源释放到用户数据目录，供加载与「打开文件夹」使用。</summary>
public sealed class BuiltInAssetService
{
    private const string ResourcePrefix = "assets/builtin/";
    private readonly AppPaths _paths;
    private readonly string _stamp;

    public BuiltInAssetService(AppPaths paths)
    {
        _paths = paths;
        var appVersion = typeof(BuiltInAssetService).Assembly.GetName().Version?.ToString() ?? "1";
        var manifestVersion = ReadManifestVersion();
        _stamp = string.IsNullOrEmpty(manifestVersion) ? appVersion : $"{appVersion}|{manifestVersion}";
    }

    private static string ReadManifestVersion()
    {
        try
        {
            var text = ReadText("manifest.json");
            if (!string.IsNullOrWhiteSpace(text))
            {
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.TryGetProperty("version", out var value))
                {
                    return value.GetString() ?? "";
                }
            }
        }
        catch
        {
            // 读取内置清单版本失败时仅使用程序版本作为戳记
        }

        return "";
    }

    public string DirectoryPath => _paths.BuiltinDirectory;

    public string EnsureExtracted()
    {
        var target = _paths.BuiltinDirectory;
        var stampFile = Path.Combine(target, ".version");
        try
        {
            if (File.Exists(stampFile)
                && string.Equals(File.ReadAllText(stampFile).Trim(), _stamp, StringComparison.Ordinal)
                && System.IO.Directory.Exists(target))
            {
                return target;
            }

            // 内置素材更新后清掉旧释放目录，避免残留已合并 / 删除的资源
            try
            {
                if (System.IO.Directory.Exists(target))
                {
                    System.IO.Directory.Delete(target, true);
                }
            }
            catch
            {
                // 清理失败时直接覆盖写入
            }

            System.IO.Directory.CreateDirectory(target);
            var list = ReadText("files.txt");
            if (string.IsNullOrWhiteSpace(list))
            {
                return target;
            }

            foreach (var rawLine in list.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var relative = rawLine.Trim().Replace('\\', '/');
                if (relative.Length == 0)
                {
                    continue;
                }

                using var stream = OpenResource(relative);
                if (stream == null)
                {
                    continue;
                }

                var destination = Path.Combine(target, relative.Replace('/', Path.DirectorySeparatorChar));
                var folder = Path.GetDirectoryName(destination);
                if (!string.IsNullOrEmpty(folder))
                {
                    System.IO.Directory.CreateDirectory(folder);
                }

                using var output = File.Create(destination);
                stream.CopyTo(output);
            }

            File.WriteAllText(stampFile, _stamp);
            return target;
        }
        catch
        {
            return target;
        }
    }

    private static Stream? OpenResource(string relative)
    {
        try
        {
            var uri = new Uri($"pack://application:,,,/{ResourcePrefix}{relative}", UriKind.Absolute);
            return Application.GetResourceStream(uri)?.Stream;
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadText(string relative)
    {
        using var stream = OpenResource(relative);
        if (stream == null)
        {
            return null;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
