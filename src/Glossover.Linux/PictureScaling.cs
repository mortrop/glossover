using System.Runtime.InteropServices;
using Glossover.Core.Imaging;

namespace Glossover.Linux;

internal static class PictureScaling
{
    /// <summary>
    /// Where a place on the screen is in a picture of a window. On a scaled monitor the picture can
    /// have more pixels than the window has for X11 programs.
    /// </summary>
    public static PixelRect PartOf(int width, int height, PixelRect area, PixelRect window)
    {
        if (area.IsEmpty || window.IsEmpty) return default;
        double x = (double)width / window.Width, y = (double)height / window.Height;
        return PixelRect.FromEdges(
            (int)((area.X - window.X) * x), (int)((area.Y - window.Y) * y),
            (int)((area.Right - window.X) * x), (int)((area.Bottom - window.Y) * y))
            .Intersect(new PixelRect(0, 0, width, height));
    }

    /// <summary>
    /// The same for a picture without the title bar that the compositor draws over some windows.
    /// The place of the title bar is above the picture, so it has negative rows.
    /// </summary>
    public static PixelRect PartBelowTitle(int width, int height, PixelRect area, PixelRect window)
    {
        const int roundingError = 2;
        if (window.IsEmpty) return default;
        var title = (int)Math.Round((double)window.Height * width / window.Width) - height;
        return title > roundingError
            ? PartOf(width, height + title, area, window).Offset(0, -title)
            : PartOf(width, height, area, window);
    }

    /// <summary>Returns the same frame when it already has this size.</summary>
    public static ImageFrame Resize(this ImageFrame frame, int width, int height)
    {
        if ((frame.Width, frame.Height) == (width, height)) return frame;

        const int channels = ImageFrame.BytesPerPixel;
        var result = new ImageFrame(new byte[width * height * channels], width, height, width * channels);
        Parallel.For(0, height, y =>
        {
            var (top, bottom, down) = Between(y, height, frame.Height);
            ReadOnlySpan<byte> above = frame.Row(top), below = frame.Row(bottom);
            var row = result.Pixels.AsSpan(y * result.Stride, result.Stride);
            for (var x = 0; x < width; x++)
            {
                var (left, right, across) = Between(x, width, frame.Width);
                for (var c = 0; c < channels; c++)
                {
                    var first = above[left * channels + c] * (1 - across) + above[right * channels + c] * across;
                    var second = below[left * channels + c] * (1 - across) + below[right * channels + c] * across;
                    row[x * channels + c] = (byte)(first * (1 - down) + second * down + 0.5f);
                }
            }
        });
        return result;
    }

    /// <summary>Changes the order of colours in a picture with 4 bytes per pixel.</summary>
    public static void SwapRedAndBlue(byte[] pixels)
    {
        foreach (ref var pixel in MemoryMarshal.Cast<byte, uint>(pixels.AsSpan()))
            pixel = pixel & 0xff00ff00 | (pixel & 0xff) << 16 | pixel >> 16 & 0xff;
    }

    // The two old pixels around the middle of a new one, and how close it is to the second
    private static (int First, int Second, float Part) Between(int position, int size, int oldSize)
    {
        var middle = Math.Clamp((position + 0.5f) * oldSize / size - 0.5f, 0, oldSize - 1);
        var first = (int)middle;
        return (first, Math.Min(first + 1, oldSize - 1), middle - first);
    }
}
