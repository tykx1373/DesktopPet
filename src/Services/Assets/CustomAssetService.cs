using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using DesktopPet.Models;
using Drawing = System.Drawing;
using Drawing2D = System.Drawing.Drawing2D;
using DrawingImaging = System.Drawing.Imaging;

namespace DesktopPet.Services;

public sealed class CustomAssetService
{
    private const int Canvas = 320;
    private const int MaxContent = 284;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _petsDir;
    private readonly string _reactionsDir;

    public CustomAssetService(SettingsService settings)
    {
        _petsDir = settings.Paths.CustomPetsDirectory;
        _reactionsDir = settings.Paths.CustomReactionsDirectory;
    }

    public List<(CustomPetMeta Meta, string Directory)> LoadPetMetas()
    {
        var list = new List<(CustomPetMeta, string)>();
        if (!Directory.Exists(_petsDir))
        {
            return list;
        }

        foreach (var dir in Directory.GetDirectories(_petsDir))
        {
            try
            {
                var metaPath = Path.Combine(dir, "meta.json");
                if (!File.Exists(metaPath))
                {
                    continue;
                }

                var meta = JsonSerializer.Deserialize<CustomPetMeta>(File.ReadAllText(metaPath), JsonOptions);
                if (meta != null && !string.IsNullOrWhiteSpace(meta.Id))
                {
                    list.Add((meta, dir));
                }
            }
            catch
            {
                // 忽略损坏的自定义形象
            }
        }

        return list;
    }

    public List<(CustomReactionMeta Meta, string Directory)> LoadReactionMetas()
    {
        var list = new List<(CustomReactionMeta, string)>();
        if (!Directory.Exists(_reactionsDir))
        {
            return list;
        }

        foreach (var dir in Directory.GetDirectories(_reactionsDir))
        {
            try
            {
                var metaPath = Path.Combine(dir, "meta.json");
                if (!File.Exists(metaPath))
                {
                    continue;
                }

                var meta = JsonSerializer.Deserialize<CustomReactionMeta>(File.ReadAllText(metaPath), JsonOptions);
                if (meta != null && !string.IsNullOrWhiteSpace(meta.Id) && !string.IsNullOrWhiteSpace(meta.TargetPetId))
                {
                    list.Add((meta, dir));
                }
            }
            catch
            {
                // 忽略损坏的自定义动作
            }
        }

        return list;
    }

    public string ImportPet(string sourcePath)
    {
        var name = GetDisplayName(sourcePath, "自定义形象");
        var frames = ProcessFrames(sourcePath, 60);
        var id = "custom-pet-" + Guid.NewGuid().ToString("N")[..8];
        var dir = Path.Combine(_petsDir, id);
        Directory.CreateDirectory(dir);
        try
        {
            SaveFrames(dir, frames);
            CopySourceFile(sourcePath, dir);
            var meta = new CustomPetMeta { Id = id, Name = name, Group = "自定义" };
            File.WriteAllText(Path.Combine(dir, "meta.json"), JsonSerializer.Serialize(meta, JsonOptions));
        }
        catch
        {
            TryDeleteDirectory(dir);
            throw;
        }

        return id;
    }

    public string ImportReaction(string sourcePath, string targetPetId)
    {
        var name = GetDisplayName(sourcePath, "自定义动作");
        var frames = ProcessFrames(sourcePath, 48);
        var duration = frames.Count <= 1 ? 1.5 : Math.Clamp(frames.Count / 20.0, 1.2, 4.0);
        var id = "custom-react-" + Guid.NewGuid().ToString("N")[..8];
        var dir = Path.Combine(_reactionsDir, id);
        Directory.CreateDirectory(dir);
        try
        {
            SaveFrames(dir, frames);
            CopySourceFile(sourcePath, dir);
            var meta = new CustomReactionMeta
            {
                Id = id,
                Name = name,
                TargetPetId = targetPetId,
                Duration = duration,
            };
            File.WriteAllText(Path.Combine(dir, "meta.json"), JsonSerializer.Serialize(meta, JsonOptions));
        }
        catch
        {
            TryDeleteDirectory(dir);
            throw;
        }

        return id;
    }

    /// <summary>将图片 / GIF 处理为 320px 透明底帧序列并保存到指定目录，供高级导入向导复用。</summary>
    public int ExportFrames(string sourcePath, string targetDir, int maxFrames = 300)
    {
        var frames = ProcessFrames(sourcePath, maxFrames);
        Directory.CreateDirectory(targetDir);
        SaveFrames(targetDir, frames);
        return frames.Count;
    }

    public string? GetPetPreviewPath(string? id)
    {
        return GetPreviewPath(_petsDir, id);
    }

    public string? GetReactionPreviewPath(string? id)
    {
        return GetPreviewPath(_reactionsDir, id);
    }

    private static string? GetPreviewPath(string root, string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || Path.GetFileName(id) != id)
        {
            return null;
        }

        var dir = Path.Combine(root, id);
        if (!Directory.Exists(dir))
        {
            return null;
        }

        try
        {
            var source = Directory.GetFiles(dir, "source.*").OrderBy(f => f).FirstOrDefault();
            if (!string.IsNullOrEmpty(source) && File.Exists(source))
            {
                return source;
            }
        }
        catch
        {
            // 忽略查找原图失败
        }

        var firstFrame = Path.Combine(dir, "000.png");
        return File.Exists(firstFrame) ? firstFrame : null;
    }

    private static void CopySourceFile(string sourcePath, string targetDir)
    {
        try
        {
            var ext = Path.GetExtension(sourcePath);
            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = ".img";
            }

            File.Copy(sourcePath, Path.Combine(targetDir, "source" + ext.ToLowerInvariant()), overwrite: true);
        }
        catch
        {
            // 原图复制失败不影响导入结果，仍保留帧文件供定位与加载
        }
    }

    public void DeletePet(string id)
    {
        DeleteFolder(_petsDir, id);
    }

    public void DeleteReaction(string id)
    {
        DeleteFolder(_reactionsDir, id);
    }

    private static void DeleteFolder(string root, string id)
    {
        if (string.IsNullOrWhiteSpace(id) || Path.GetFileName(id) != id)
        {
            return;
        }

        TryDeleteDirectory(Path.Combine(root, id));
    }

    private static void TryDeleteDirectory(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
        catch
        {
            // 忽略清理失败
        }
    }

    private static string GetDisplayName(string path, string fallback)
    {
        var name = Path.GetFileNameWithoutExtension(path).Trim();
        if (string.IsNullOrEmpty(name))
        {
            name = fallback;
        }

        if (name.Length > 16)
        {
            name = name[..16];
        }

        return name;
    }

    private sealed class RawFrame
    {
        public int W;
        public int H;
        public byte[] Px = [];
    }

    private static List<RawFrame> ProcessFrames(string path, int maxFrames)
    {
        var info = new FileInfo(path);
        if (!info.Exists)
        {
            throw new FileNotFoundException("找不到文件", path);
        }

        if (info.Length > 80L * 1024 * 1024)
        {
            throw new InvalidOperationException("文件过大（超过 80 MB）");
        }

        var raw = new List<RawFrame>();
        using (var image = Drawing.Image.FromFile(path))
        {
            if (image.Width > 4096 || image.Height > 4096)
            {
                throw new InvalidOperationException("图片尺寸过大（超过 4096 像素）");
            }

            DrawingImaging.FrameDimension? dim = null;
            var count = 1;
            try
            {
                if (image.FrameDimensionsList.Length > 0)
                {
                    dim = new DrawingImaging.FrameDimension(image.FrameDimensionsList[0]);
                    count = image.GetFrameCount(dim);
                }
            }
            catch
            {
                count = 1;
                dim = null;
            }

            if (count < 1)
            {
                count = 1;
            }

            if (count == 1)
            {
                dim = null;
            }

            foreach (var index in PickIndices(count, maxFrames))
            {
                if (dim != null)
                {
                    image.SelectActiveFrame(dim, index);
                }

                raw.Add(FromImage(image));
            }
        }

        if (raw.Count == 0)
        {
            throw new InvalidOperationException("无法读取图片内容");
        }

        // 完全不透明的图片尝试自动抠除纯色背景；带透明通道的 PNG / GIF 直接保留
        if (!HasTransparency(raw[0]) && TryGetBorderBackground(raw[0], out var bgColor))
        {
            for (var i = 0; i < raw.Count; i++)
            {
                raw[i] = RemoveBackground(raw[i], bgColor);
            }
        }

        return Normalize(raw);
    }

    private static List<int> PickIndices(int count, int maxFrames)
    {
        if (count <= maxFrames)
        {
            return Enumerable.Range(0, count).ToList();
        }

        var list = new List<int>(maxFrames);
        for (var i = 0; i < maxFrames; i++)
        {
            list.Add((int)Math.Round(i * (count - 1) / (double)(maxFrames - 1)));
        }

        return list.Distinct().ToList();
    }

    private static RawFrame FromImage(Drawing.Image src)
    {
        var w = src.Width;
        var h = src.Height;
        using var copy = new Drawing.Bitmap(src);
        Drawing.Bitmap b = copy;
        Drawing.Bitmap? converted = null;
        if (copy.PixelFormat != DrawingImaging.PixelFormat.Format32bppArgb)
        {
            converted = new Drawing.Bitmap(w, h, DrawingImaging.PixelFormat.Format32bppArgb);
            using (var g = Drawing.Graphics.FromImage(converted))
            {
                g.CompositingMode = Drawing2D.CompositingMode.SourceCopy;
                g.InterpolationMode = Drawing2D.InterpolationMode.NearestNeighbor;
                g.DrawImage(copy, 0, 0, w, h);
            }

            b = converted;
        }

        var frame = new RawFrame { W = w, H = h, Px = new byte[w * h * 4] };
        var data = b.LockBits(new Drawing.Rectangle(0, 0, w, h), DrawingImaging.ImageLockMode.ReadOnly, DrawingImaging.PixelFormat.Format32bppArgb);
        try
        {
            for (var y = 0; y < h; y++)
            {
                Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), frame.Px, y * w * 4, w * 4);
            }
        }
        finally
        {
            b.UnlockBits(data);
            converted?.Dispose();
        }

        return frame;
    }

    private static bool HasTransparency(RawFrame frame)
    {
        var threshold = Math.Max(16, frame.W * frame.H / 100);
        var count = 0;
        for (var i = 3; i < frame.Px.Length; i += 4)
        {
            if (frame.Px[i] < 250)
            {
                count++;
                if (count > threshold)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryGetBorderBackground(RawFrame frame, out (byte R, byte G, byte B) bg)
    {
        bg = default;
        var w = frame.W;
        var h = frame.H;
        var px = frame.Px;
        var points = new (int X, int Y)[]
        {
            (0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
            (w / 2, 0), (w / 2, h - 1), (0, h / 2), (w - 1, h / 2),
        };

        var colors = new List<(int R, int G, int B)>();
        double sr = 0, sg = 0, sb = 0;
        foreach (var (x, y) in points)
        {
            var o = (y * w + x) * 4;
            int b = px[o], g = px[o + 1], r = px[o + 2];
            colors.Add((r, g, b));
            sr += r;
            sg += g;
            sb += b;
        }

        var mr = sr / colors.Count;
        var mg = sg / colors.Count;
        var mb = sb / colors.Count;
        foreach (var (r, g, b) in colors)
        {
            var dr = r - mr;
            var dg = g - mg;
            var db = b - mb;
            if (Math.Sqrt(dr * dr + dg * dg + db * db) > 38)
            {
                return false;
            }
        }

        bg = ((byte)Math.Round(mr), (byte)Math.Round(mg), (byte)Math.Round(mb));
        return true;
    }

    private static RawFrame RemoveBackground(RawFrame src, (byte R, byte G, byte B) bgColor)
    {
        var w = src.W;
        var h = src.H;
        var px = src.Px;
        var bg = new bool[w * h];
        var queue = new Queue<int>();

        bool Matches(int idx)
        {
            var o = idx * 4;
            int b = px[o], g = px[o + 1], r = px[o + 2];
            var dr = r - bgColor.R;
            var dg = g - bgColor.G;
            var db = b - bgColor.B;
            return dr * dr + dg * dg + db * db <= 42 * 42;
        }

        void Push(int idx)
        {
            if (!bg[idx] && Matches(idx))
            {
                bg[idx] = true;
                queue.Enqueue(idx);
            }
        }

        for (var x = 0; x < w; x++)
        {
            Push(x);
            Push((h - 1) * w + x);
        }

        for (var y = 0; y < h; y++)
        {
            Push(y * w);
            Push(y * w + w - 1);
        }

        while (queue.Count > 0)
        {
            var idx = queue.Dequeue();
            var x = idx % w;
            var y = idx / w;
            if (x > 0) Push(idx - 1);
            if (x < w - 1) Push(idx + 1);
            if (y > 0) Push(idx - w);
            if (y < h - 1) Push(idx + w);
        }

        // 只保留最大连通前景，去掉零散背景装饰
        var comp = new int[w * h];
        var bestId = 0;
        var bestCount = 0;
        var nextId = 0;
        var stack = new Stack<int>();
        for (var i = 0; i < w * h; i++)
        {
            if (bg[i] || comp[i] != 0)
            {
                continue;
            }

            nextId++;
            var count = 0;
            comp[i] = nextId;
            stack.Push(i);
            while (stack.Count > 0)
            {
                var cur = stack.Pop();
                count++;
                var cx = cur % w;
                var cy = cur / w;
                if (cx > 0 && !bg[cur - 1] && comp[cur - 1] == 0) { comp[cur - 1] = nextId; stack.Push(cur - 1); }
                if (cx < w - 1 && !bg[cur + 1] && comp[cur + 1] == 0) { comp[cur + 1] = nextId; stack.Push(cur + 1); }
                if (cy > 0 && !bg[cur - w] && comp[cur - w] == 0) { comp[cur - w] = nextId; stack.Push(cur - w); }
                if (cy < h - 1 && !bg[cur + w] && comp[cur + w] == 0) { comp[cur + w] = nextId; stack.Push(cur + w); }
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestId = nextId;
            }
        }

        var result = new RawFrame { W = w, H = h, Px = (byte[])px.Clone() };
        for (var i = 0; i < w * h; i++)
        {
            if (!bg[i] && comp[i] != bestId)
            {
                bg[i] = true;
            }

            result.Px[i * 4 + 3] = bg[i] ? (byte)0 : (byte)255;
        }

        // 边缘抗锯齿并去掉底色描边
        for (var y = 1; y < h - 1; y++)
        {
            for (var x = 1; x < w - 1; x++)
            {
                var idx = y * w + x;
                if (bg[idx])
                {
                    continue;
                }

                var br = 0;
                var bgc = 0;
                var bb = 0;
                var cnt = 0;
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0)
                        {
                            continue;
                        }

                        var n = idx + dy * w + dx;
                        if (bg[n])
                        {
                            var o = n * 4;
                            bb += px[o];
                            bgc += px[o + 1];
                            br += px[o + 2];
                            cnt++;
                        }
                    }
                }

                if (cnt == 0)
                {
                    continue;
                }

                var o2 = idx * 4;
                int pB = px[o2], pG = px[o2 + 1], pR = px[o2 + 2];
                var lr = br / (double)cnt;
                var lg = bgc / (double)cnt;
                var lb = bb / (double)cnt;
                var dr = pR - lr;
                var dg = pG - lg;
                var db = pB - lb;
                var dist = Math.Sqrt(dr * dr + dg * dg + db * db);
                var a = Math.Clamp((dist - 14.0) / (70.0 - 14.0), 0.0, 1.0);
                if (a < 0.08)
                {
                    result.Px[o2 + 3] = 0;
                }
                else if (a < 0.98)
                {
                    result.Px[o2 + 3] = (byte)Math.Round(a * 255);
                    result.Px[o2] = (byte)Math.Clamp((pB - (1 - a) * lb) / a, 0, 255);
                    result.Px[o2 + 1] = (byte)Math.Clamp((pG - (1 - a) * lg) / a, 0, 255);
                    result.Px[o2 + 2] = (byte)Math.Clamp((pR - (1 - a) * lr) / a, 0, 255);
                }
            }
        }

        return result;
    }

    private static List<RawFrame> Normalize(List<RawFrame> frames)
    {
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        foreach (var f in frames)
        {
            for (var y = 0; y < f.H; y++)
            {
                for (var x = 0; x < f.W; x++)
                {
                    if (f.Px[(y * f.W + x) * 4 + 3] > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
        }

        if (maxX < 0)
        {
            throw new InvalidOperationException("图片内容为空");
        }

        var bw = maxX - minX + 1;
        var bh = maxY - minY + 1;
        var scale = (double)MaxContent / Math.Max(bw, bh);
        var srcCx = (minX + maxX + 1) / 2.0;
        var srcCy = (minY + maxY + 1) / 2.0;

        var list = new List<RawFrame>(frames.Count);
        foreach (var frame in frames)
        {
            list.Add(Resample(frame, scale, srcCx, srcCy));
        }

        return list;
    }

    private static RawFrame Resample(RawFrame src, double scale, double srcCx, double srcCy)
    {
        var dst = new RawFrame { W = Canvas, H = Canvas, Px = new byte[Canvas * Canvas * 4] };
        var sw = src.W;
        var sh = src.H;
        var sp = src.Px;
        var dp = dst.Px;
        var dcx = Canvas / 2.0;
        var dcy = Canvas / 2.0;

        for (var dy = 0; dy < Canvas; dy++)
        {
            var sy = (dy + 0.5 - dcy) / scale + srcCy - 0.5;
            var y0 = (int)Math.Floor(sy);
            var fy = sy - y0;
            for (var dx = 0; dx < Canvas; dx++)
            {
                var sx = (dx + 0.5 - dcx) / scale + srcCx - 0.5;
                var x0 = (int)Math.Floor(sx);
                var fx = sx - x0;

                double a = 0, b = 0, g = 0, r = 0;
                Accumulate(x0, y0, (1 - fx) * (1 - fy));
                Accumulate(x0 + 1, y0, fx * (1 - fy));
                Accumulate(x0, y0 + 1, (1 - fx) * fy);
                Accumulate(x0 + 1, y0 + 1, fx * fy);

                var o = (dy * Canvas + dx) * 4;
                var alpha = Math.Clamp(a, 0, 255);
                if (alpha <= 0.5)
                {
                    continue;
                }

                var af = alpha / 255.0;
                dp[o] = (byte)Math.Clamp(b / af, 0, 255);
                dp[o + 1] = (byte)Math.Clamp(g / af, 0, 255);
                dp[o + 2] = (byte)Math.Clamp(r / af, 0, 255);
                dp[o + 3] = (byte)Math.Round(alpha);

                void Accumulate(int x, int y, double weight)
                {
                    if (weight <= 0 || x < 0 || y < 0 || x >= sw || y >= sh)
                    {
                        return;
                    }

                    var so = (y * sw + x) * 4;
                    var sa = sp[so + 3] / 255.0;
                    if (sa <= 0)
                    {
                        return;
                    }

                    var wgt = weight * sa;
                    a += weight * sp[so + 3];
                    b += wgt * sp[so];
                    g += wgt * sp[so + 1];
                    r += wgt * sp[so + 2];
                }
            }
        }

        return dst;
    }

    private static void SaveFrames(string dir, List<RawFrame> frames)
    {
        for (var i = 0; i < frames.Count; i++)
        {
            var f = frames[i];
            using var bmp = new Drawing.Bitmap(f.W, f.H, DrawingImaging.PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Drawing.Rectangle(0, 0, f.W, f.H), DrawingImaging.ImageLockMode.WriteOnly, DrawingImaging.PixelFormat.Format32bppArgb);
            try
            {
                for (var y = 0; y < f.H; y++)
                {
                    Marshal.Copy(f.Px, y * f.W * 4, IntPtr.Add(data.Scan0, y * data.Stride), f.W * 4);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }

            bmp.Save(Path.Combine(dir, $"{i:D3}.png"), DrawingImaging.ImageFormat.Png);
        }
    }
}
