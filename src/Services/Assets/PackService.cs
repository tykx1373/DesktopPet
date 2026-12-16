using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using DesktopPet.Models;

namespace DesktopPet.Services;

public sealed record PackPackageInfo(string Id, string Name, string Version);

public sealed class PackService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly string _packsDir;

    public PackService(SettingsService settings)
    {
        _packsDir = settings.Paths.PacksDirectory;
    }

    public string PacksDirectory => _packsDir;

    public List<(PetPackManifest Manifest, string Directory)> LoadPacks()
    {
        var list = new List<(PetPackManifest, string)>();
        if (!Directory.Exists(_packsDir))
        {
            return list;
        }

        foreach (var dir in Directory.GetDirectories(_packsDir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var manifest = TryLoadManifest(dir);
            if (manifest != null)
            {
                list.Add((manifest, dir));
            }
        }

        return list;
    }

    public static PackPackageInfo? TryReadPackInfo(string zipPath)
    {
        try
        {
            if (!File.Exists(zipPath))
            {
                return null;
            }

            using var archive = ZipFile.OpenRead(zipPath);
            ZipArchiveEntry? manifestEntry = null;
            foreach (var entry in archive.Entries)
            {
                var normalized = entry.FullName.Replace('\\', '/');
                if (string.Equals(normalized, "manifest.json", StringComparison.OrdinalIgnoreCase))
                {
                    manifestEntry = entry;
                    break;
                }
            }

            if (manifestEntry == null)
            {
                var nested = archive.Entries
                    .Where(e =>
                    {
                        var n = e.FullName.Replace('\\', '/');
                        return n.EndsWith("/manifest.json", StringComparison.OrdinalIgnoreCase) && n.Count(c => c == '/') == 1;
                    })
                    .ToList();
                if (nested.Count == 1)
                {
                    manifestEntry = nested[0];
                }
            }

            if (manifestEntry == null)
            {
                return null;
            }

            using var stream = manifestEntry.Open();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var manifest = JsonSerializer.Deserialize<PetPackManifest>(reader.ReadToEnd(), JsonOptions);
            if (manifest == null || manifest.Format != 1)
            {
                return null;
            }

            var id = SanitizeId(string.IsNullOrWhiteSpace(manifest.Id) ? "pack" : manifest.Id);
            return new PackPackageInfo(id, manifest.Name ?? "", manifest.Version ?? "");
        }
        catch
        {
            return null;
        }
    }

    public static PetPackManifest? TryLoadManifest(string dir)
    {
        try
        {
            var manifestPath = Path.Combine(dir, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                return null;
            }

            var manifest = JsonSerializer.Deserialize<PetPackManifest>(File.ReadAllText(manifestPath), JsonOptions);
            if (manifest == null || manifest.Format != 1)
            {
                return null;
            }

            manifest.Id = Path.GetFileName(dir);
            if (string.IsNullOrWhiteSpace(manifest.Name))
            {
                manifest.Name = manifest.Id;
            }

            return manifest;
        }
        catch
        {
            return null;
        }
    }

    public string ImportPack(string zipPath)
    {
        if (!File.Exists(zipPath))
        {
            throw new FileNotFoundException("找不到素材包文件", zipPath);
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "DesktopPetPack_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                if (archive.Entries.Count > 4000)
                {
                    throw new InvalidOperationException("素材包文件数量过多");
                }

                long totalLength = 0;
                foreach (var entry in archive.Entries)
                {
                    totalLength += entry.Length;
                }

                if (totalLength > 600L * 1024 * 1024)
                {
                    throw new InvalidOperationException("素材包过大（超过 600 MB）");
                }

                ZipArchiveEntry? manifestEntry = null;
                var prefix = "";
                foreach (var entry in archive.Entries)
                {
                    var normalized = entry.FullName.Replace('\\', '/');
                    if (string.Equals(normalized, "manifest.json", StringComparison.OrdinalIgnoreCase))
                    {
                        manifestEntry = entry;
                        prefix = "";
                        break;
                    }
                }

                if (manifestEntry == null)
                {
                    var nested = archive.Entries
                        .Where(e =>
                        {
                            var n = e.FullName.Replace('\\', '/');
                            return n.EndsWith("/manifest.json", StringComparison.OrdinalIgnoreCase) && n.Count(c => c == '/') == 1;
                        })
                        .ToList();
                    if (nested.Count == 1)
                    {
                        manifestEntry = nested[0];
                        var normalized = manifestEntry.FullName.Replace('\\', '/');
                        prefix = normalized[..^"manifest.json".Length];
                    }
                }

                if (manifestEntry == null)
                {
                    throw new InvalidOperationException("素材包根目录缺少 manifest.json");
                }

                var tempRoot = Path.GetFullPath(tempDir) + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    var normalized = entry.FullName.Replace('\\', '/');
                    if (!normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var relative = normalized[prefix.Length..].TrimStart('/');
                    if (string.IsNullOrEmpty(relative) || relative.EndsWith("/"))
                    {
                        continue;
                    }

                    var dest = Path.GetFullPath(Path.Combine(tempDir, relative.Replace('/', Path.DirectorySeparatorChar)));
                    if (!dest.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("素材包包含非法路径");
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    using var source = entry.Open();
                    using var target = File.Create(dest);
                    source.CopyTo(target);
                }
            }

            var manifestFile = Path.Combine(tempDir, "manifest.json");
            if (!File.Exists(manifestFile))
            {
                throw new InvalidOperationException("素材包缺少 manifest.json");
            }

            var manifest = JsonSerializer.Deserialize<PetPackManifest>(File.ReadAllText(manifestFile), JsonOptions);
            if (manifest == null || manifest.Format != 1)
            {
                throw new InvalidOperationException("素材包格式不受支持（需要 format=1）");
            }

            var safeId = SanitizeId(string.IsNullOrWhiteSpace(manifest.Id) ? "pack-" + Guid.NewGuid().ToString("N")[..8] : manifest.Id);
            manifest.Id = safeId;
            File.WriteAllText(manifestFile, JsonSerializer.Serialize(manifest, JsonOptions), Encoding.UTF8);

            Directory.CreateDirectory(_packsDir);
            var targetDir = Path.Combine(_packsDir, safeId);
            if (Directory.Exists(targetDir))
            {
                Directory.Delete(targetDir, true);
            }

            Directory.Move(tempDir, targetDir);
            return safeId;
        }
        catch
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

            throw;
        }
    }

    public void DeletePack(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        var safeId = SanitizeId(id);
        var dir = Path.Combine(_packsDir, safeId);
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
        catch
        {
            // 忽略删除失败
        }
    }

    private static string SanitizeId(string id)
    {
        var sb = new StringBuilder();
        foreach (var ch in id.Trim())
        {
            sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == '.' ? ch : '_');
        }

        var result = sb.ToString().Trim('.');
        return string.IsNullOrEmpty(result) ? "pack" : result;
    }
}
