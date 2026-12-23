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

    public ReadOnlySpan<byte> Row(int y) => Pixels.AsSpan(y * Stride, Width * BytesPerPixel);
}
