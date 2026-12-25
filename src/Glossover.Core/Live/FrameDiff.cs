using System.Numerics;
using Glossover.Core.Imaging;

namespace Glossover.Core.Live;

/// <summary>Finds the places where two frames of the same size differ.</summary>
public static class FrameDiff
{
    private const int TileSize = 32;

    // Nobody can see such a small change, but translucent windows of games make it all the time
    private const byte Tolerance = 12;

    /// <summary>Neighbouring changes are returned as one area.</summary>
    public static List<PixelRect> ChangedAreas(ImageFrame before, ImageFrame after)
    {
        int columns = (after.Width + TileSize - 1) / TileSize, rows = (after.Height + TileSize - 1) / TileSize;
        var changed = new bool[columns * rows];
        for (var y = 0; y < after.Height; y++)
        {
            ReadOnlySpan<byte> a = before.Row(y), b = after.Row(y);
            if (a.SequenceEqual(b)) continue;
            for (var column = 0; column < columns; column++)
            {
                var start = column * TileSize * ImageFrame.BytesPerPixel;
                var length = Math.Min(TileSize * ImageFrame.BytesPerPixel, a.Length - start);
                if (IsChanged(a.Slice(start, length), b.Slice(start, length)))
                    changed[y / TileSize * columns + column] = true;
            }
        }

        var areas = new List<PixelRect>();
        var pending = new Stack<(int X, int Y)>();
        for (var i = 0; i < changed.Length; i++)
        {
            if (!changed[i]) continue;
            changed[i] = false;
            pending.Push((i % columns, i / columns));
            var area = default(PixelRect);

            while (pending.TryPop(out var tile))
            {
                area = area.Union(new PixelRect(tile.X * TileSize, tile.Y * TileSize, TileSize, TileSize));
                for (var y = Math.Max(0, tile.Y - 1); y <= Math.Min(rows - 1, tile.Y + 1); y++)
                {
                    for (var x = Math.Max(0, tile.X - 1); x <= Math.Min(columns - 1, tile.X + 1); x++)
                    {
                        if (!changed[y * columns + x]) continue;
                        changed[y * columns + x] = false;
                        pending.Push((x, y));
                    }
                }
            }

            areas.Add(area.Intersect(after.Bounds));
        }

        return areas;
    }

    private static bool IsChanged(ReadOnlySpan<byte> a, ReadOnlySpan<byte> b)
    {
        var i = 0;
        var tolerance = new Vector<byte>(Tolerance);
        for (; i <= a.Length - Vector<byte>.Count; i += Vector<byte>.Count)
        {
            Vector<byte> left = new(a[i..]), right = new(b[i..]);
            if (Vector.GreaterThanAny(Vector.Max(left, right) - Vector.Min(left, right), tolerance)) return true;
        }

        for (; i < a.Length; i++)
        {
            if (Math.Abs(a[i] - b[i]) > Tolerance) return true;
        }

        return false;
    }
}
