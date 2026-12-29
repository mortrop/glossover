using System.Runtime.InteropServices;

namespace Glossover.Core.Imaging;

/// <summary>A captured picture, 4 bytes per pixel in BGRA order.</summary>
public sealed class ImageFrame
{
    public const int BytesPerPixel = 4;

    public ImageFrame(byte[] pixels, int width, int height, int stride)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, width * BytesPerPixel);
        ArgumentOutOfRangeException.ThrowIfLessThan(pixels.Length, stride * height);

        Pixels = pixels;
        Width = width;
        Height = height;
        Stride = stride;
    }

    public byte[] Pixels { get; }
    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }

    public PixelRect Bounds => new(0, 0, Width, Height);

    public Rgb this[int x, int y]
    {
        get
        {
            var i = y * Stride + x * BytesPerPixel;
            return new Rgb(Pixels[i + 2], Pixels[i + 1], Pixels[i]);
        }
    }

    public ImageFrame Crop(PixelRect area)
    {
        area = area.Intersect(Bounds);
        var stride = area.Width * BytesPerPixel;
        var pixels = new byte[stride * area.Height];
        for (var y = 0; y < area.Height; y++)
            Row(area.Y + y).Slice(area.X * BytesPerPixel, stride).CopyTo(pixels.AsSpan(y * stride));
        return new ImageFrame(pixels, area.Width, area.Height, stride);
    }

    /// <summary>Cuts out an area and turns it to the left, so that its top edge is on the left.</summary>
    public ImageFrame CropTurned(PixelRect area)
    {
        area = area.Intersect(Bounds);
        var stride = area.Height * BytesPerPixel;
        var pixels = new byte[stride * area.Width];
        var target = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan());
        for (var y = 0; y < area.Height; y++)
        {
            var row = MemoryMarshal.Cast<byte, uint>(Row(area.Y + y).Slice(area.X * BytesPerPixel, area.Width * BytesPerPixel));
            for (var x = 0; x < row.Length; x++) target[((area.Width - 1 - x) * area.Height) + y] = row[x];
        }

        return new ImageFrame(pixels, area.Height, area.Width, stride);
    }

    /// <summary>Copies an area to the same place in a frame of the same size.</summary>
    public void CopyTo(ImageFrame target, PixelRect area)
    {
        int start = area.X * BytesPerPixel, length = area.Width * BytesPerPixel;
        for (var y = area.Y; y < area.Bottom; y++)
            Row(y).Slice(start, length).CopyTo(target.Pixels.AsSpan(y * target.Stride + start));
    }

    /// <summary>
    /// Whether every pixel is completely black. Windows gives such pictures of protected
    /// films and of some games in exclusive full screen.
    /// </summary>
    public bool IsBlack()
    {
        for (var y = 0; y < Height; y++)
        {
            foreach (var pixel in MemoryMarshal.Cast<byte, uint>(Row(y)))
            {
                // The highest byte is transparency, which means nothing here
                if ((pixel & 0xffffff) != 0) return false;
            }
        }

        return true;
    }

    public ReadOnlySpan<byte> Row(int y) => Pixels.AsSpan(y * Stride, Width * BytesPerPixel);
}
