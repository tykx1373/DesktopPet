using System.IO;
using DesktopPet.Models;

namespace DesktopPet.Services;

/// <summary>长序列帧的小容量缓存与后台预取，避免每帧同步读盘解码造成卡顿。</summary>
public sealed class SequenceFrameLoader
{
    private const int MaxCachedFrames = 16;
    private const int PrefetchAhead = 4;

    private readonly string _directory;
    private readonly int _frameCount;
    private readonly Func<string, SpriteFrame?> _loader;
    private readonly object _sync = new();
    private readonly Dictionary<int, SpriteFrame?> _frames = new();
    private readonly Queue<int> _order = new();
    private readonly HashSet<int> _pending = [];

    public SequenceFrameLoader(string directory, int frameCount, Func<string, SpriteFrame?> loader)
    {
        _directory = directory;
        _frameCount = frameCount;
        _loader = loader;
    }

    public SpriteFrame? GetFrame(int index)
    {
        if (index < 0 || index >= _frameCount)
        {
            return null;
        }

        lock (_sync)
        {
            if (_frames.TryGetValue(index, out var cached))
            {
                return cached;
            }
        }

        var loaded = Load(index);
        Store(index, loaded);
        SchedulePrefetch(index);
        return loaded;
    }

    private SpriteFrame? Load(int index)
    {
        try
        {
            return _loader(Path.Combine(_directory, $"{index:D3}.png"));
        }
        catch
        {
            return null;
        }
    }

    private void Store(int index, SpriteFrame? frame)
    {
        lock (_sync)
        {
            if (_frames.ContainsKey(index))
            {
                return;
            }

            _frames[index] = frame;
            _order.Enqueue(index);
            while (_frames.Count > MaxCachedFrames && _order.Count > 0)
            {
                var old = _order.Dequeue();
                if (old != index)
                {
                    _frames.Remove(old);
                }
            }
        }
    }

    private void SchedulePrefetch(int index)
    {
        var start = index + 1;
        var end = Math.Min(_frameCount - 1, index + PrefetchAhead);
        for (var i = start; i <= end; i++)
        {
            var target = i;
            lock (_sync)
            {
                if (_frames.ContainsKey(target) || _pending.Contains(target))
                {
                    continue;
                }

                _pending.Add(target);
            }

            Task.Run(() =>
            {
                try
                {
                    var frame = Load(target);
                    Store(target, frame);
                }
                finally
                {
                    lock (_sync)
                    {
                        _pending.Remove(target);
                    }
                }
            });
        }
    }
}
