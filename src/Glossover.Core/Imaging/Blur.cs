namespace Glossover.Core.Imaging;

/// <summary>Makes a small blurred copy of a picture, used as the background of glass panels.</summary>
public static class Blur
{
    /// <param name="frame">The picture.</param>
    /// <param name="factor">How many times smaller the copy should be.</param>
    /// <param name="radius">Strength, in pixels of the copy.</param>
    public static ImageFrame Shrink(ImageFrame frame, int factor, int radius)
    {
        int width = Math.Max(1, frame.Width / factor), height = Math.Max(1, frame.Height / factor);
        var pixels = new byte[width * height * ImageFrame.BytesPerPixel];

        Parallel.For(0, height, y =>
        {
            for (var x = 0; x < width; x++)
            {
                for (var channel = 0; channel < 3; channel++)
                {
                    int sum = 0, count = 0;
                    for (var sy = y * factor; sy < Math.Min(frame.Height, (y + 1) * factor); sy += 2)
                    {
                        for (var sx = x * factor; sx < Math.Min(frame.Width, (x + 1) * factor); sx += 2)
                        {
                            sum += frame.Pixels[sy * frame.Stride + sx * 4 + channel];
                            count++;
                        }
                    }

                    pixels[(y * width + x) * 4 + channel] = (byte)(sum / count);
                }

                pixels[(y * width + x) * 4 + 3] = 255;
            }
        });

        // Three passes of a plain average look almost like a Gaussian blur
        for (var pass = 0; pass < 3; pass++)
        {
            pixels = Average(pixels, width, height, radius, 4, width * 4);
            pixels = Average(pixels, height, width, radius, width * 4, 4);
        }

        return new ImageFrame(pixels, width, height, width * ImageFrame.BytesPerPixel);
    }

    // Averages along lines. "next" and "nextLine" are distances in bytes.
    private static byte[] Average(byte[] source, int length, int lines, int radius, int next, int nextLine)
    {
        var result = new byte[source.Length];
        Parallel.For(0, lines, line =>
        {
            for (var channel = 0; channel < 4; channel++)
            {
                var start = line * nextLine + channel;
                int At(int i) => source[start + Math.Clamp(i, 0, length - 1) * next];

                var sum = 0;
                for (var i = -radius; i <= radius; i++) sum += At(i);
                for (var i = 0; i < length; i++)
                {
                    result[start + i * next] = (byte)(sum / (2 * radius + 1));
                    sum += At(i + radius + 1) - At(i - radius);
                }
            }
        });
        return result;
    }
}
