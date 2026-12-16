using System.Windows.Media;

namespace DesktopPet.Models;

public sealed class SpriteFrame
{
    public required ImageSource Image { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public required byte[] Alpha { get; init; }

    public bool IsOpaqueAt(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Width && y < Height && Alpha[y * Width + x] > 16;
    }
}
