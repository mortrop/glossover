using Glossover.Core.Imaging;

namespace Glossover.Engines.Ocr;

/// <summary>Turns pixels into model input: blue, green and red planes scaled to -1..1.</summary>
internal static class ImageTensor
{
    private static readonly float[] Scale =
        [.. Enumerable.Range(0, 256).Select(value => value / 127.5f - 1)];

    /// <summary>Copies the frame 1:1. The area outside of the frame stays black.</summary>
    public static float[] Copy(ImageFrame frame, int width, int height)
    {
        var plane = width * height;
        var tensor = new float[3 * plane];
        Array.Fill(tensor, -1);

        Parallel.For(0, Math.Min(height, frame.Height), y =>
        {
            var row = frame.Row(y);
            var target = y * width;
            for (var x = 0; x < frame.Width; x++, target++)
            {
                tensor[target] = Scale[row[4 * x]];
                tensor[target + plane] = Scale[row[4 * x + 1]];
                tensor[target + 2 * plane] = Scale[row[4 * x + 2]];
            }
        });

        return tensor;
    }

    /// <summary>Like <see cref="Copy"/>, but every four pixels become one.</summary>
    public static float[] CopyHalf(ImageFrame frame, int width, int height)
    {
        var plane = width * height;
        var tensor = new float[3 * plane];
        Array.Fill(tensor, -1);

        Parallel.For(0, (frame.Height + 1) / 2, y =>
        {
            var upper = frame.Row(2 * y);
            var lower = frame.Row(Math.Min(2 * y + 1, frame.Height - 1));
            for (var x = 0; x < (frame.Width + 1) / 2; x++)
            {
                int left = 8 * x, right = Math.Min(left + 4, upper.Length - 4);
                for (var channel = 0; channel < 3; channel++)
                {
                    var sum = upper[left + channel] + upper[right + channel]
                        + lower[left + channel] + lower[right + channel];
                    tensor[channel * plane + y * width + x] = Scale[sum / 4];
                }
            }
        });

        return tensor;
    }

    /// <summary>Cuts out an area and resizes it, averaging pixels when it gets smaller.</summary>
    public static float[] Resize(ImageFrame frame, PixelRect area, int width, int height)
    {
        var columns = Weights(area.Width, width);
        var rows = Weights(area.Height, height);
        var plane = width * height;

        // First pass: every source row resized horizontally
        var wide = new float[3 * area.Height * width];
        for (var y = 0; y < area.Height; y++)
        {
            var row = frame.Row(area.Y + y).Slice(area.X * 4, area.Width * 4);
            for (var x = 0; x < width; x++)
            {
                float b = 0, g = 0, r = 0;
                var (start, weights) = columns[x];
                for (var i = 0; i < weights.Length; i++)
                {
                    var source = 4 * (start + i);
                    b += weights[i] * row[source];
                    g += weights[i] * row[source + 1];
                    r += weights[i] * row[source + 2];
                }

                var target = 3 * (y * width + x);
                wide[target] = b;
                wide[target + 1] = g;
                wide[target + 2] = r;
            }
        }

        // Second pass: vertically, into separate colour planes
        var tensor = new float[3 * plane];
        for (var y = 0; y < height; y++)
        {
            var (start, weights) = rows[y];
            for (var x = 0; x < width; x++)
            {
                for (var channel = 0; channel < 3; channel++)
                {
                    float sum = 0;
                    for (var i = 0; i < weights.Length; i++)
                        sum += weights[i] * wide[3 * ((start + i) * width + x) + channel];
                    tensor[channel * plane + y * width + x] = sum / 127.5f - 1;
                }
            }
        }

        return tensor;
    }

    // Triangle filter: bilinear when enlarging, wider when shrinking
    private static (int Start, float[] Weights)[] Weights(int from, int to)
    {
        var scale = (double)from / to;
        var radius = Math.Max(1, scale);
        var result = new (int, float[])[to];

        for (var i = 0; i < to; i++)
        {
            var center = (i + 0.5) * scale - 0.5;
            var start = Math.Clamp((int)Math.Ceiling(center - radius), 0, from - 1);
            var end = Math.Clamp((int)Math.Floor(center + radius), start, from - 1);
            var weights = new float[end - start + 1];
            for (var j = start; j <= end; j++)
                weights[j - start] = (float)Math.Max(1e-6, 1 - Math.Abs(j - center) / radius);

            var sum = weights.Sum();
            for (var j = 0; j < weights.Length; j++) weights[j] /= sum;
            result[i] = (start, weights);
        }

        return result;
    }
}
