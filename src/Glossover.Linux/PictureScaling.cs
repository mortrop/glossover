using Glossover.Core.Imaging;

namespace Glossover.Linux;

internal static class PictureScaling
{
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

    // The two old pixels around the middle of a new one, and how close it is to the second
    private static (int First, int Second, float Part) Between(int position, int size, int oldSize)
    {
        var middle = Math.Clamp((position + 0.5f) * oldSize / size - 0.5f, 0, oldSize - 1);
        var first = (int)middle;
        return (first, Math.Min(first + 1, oldSize - 1), middle - first);
    }
}
