using Glossover.Core.Imaging;

namespace Glossover.Engines.Ocr;

/// <summary>
/// Turns the detector's output, a text probability for every pixel, into rectangles.
/// Text on a screen is almost always level, so rotated boxes are not needed.
/// </summary>
internal static class TextAreaFinder
{
    private const float PixelThreshold = 0.3f;
    private const float AreaThreshold = 0.5f;
    private const int MinSize = 3;

    // The model marks a shrunken core of each line. This grows it back.
    private const double GrowRatio = 1.6;

    public static List<PixelRect> Find(ReadOnlySpan<float> probability, int width, PixelRect limit)
    {
        var areas = new List<PixelRect>();
        var visited = new bool[probability.Length];
        var pending = new Stack<int>();

        for (var start = 0; start < probability.Length; start++)
        {
            if (visited[start] || probability[start] <= PixelThreshold) continue;

            int left = width, top = int.MaxValue, right = 0, bottom = 0, count = 0;
            float sum = 0;
            visited[start] = true;
            pending.Push(start);

            while (pending.TryPop(out var index))
            {
                var (y, x) = Math.DivRem(index, width);
                left = Math.Min(left, x);
                right = Math.Max(right, x + 1);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y + 1);
                sum += probability[index];
                count++;

                for (var ny = y - 1; ny <= y + 1; ny++)
                {
                    for (var nx = x - 1; nx <= x + 1; nx++)
                    {
                        var next = ny * width + nx;
                        if (nx < 0 || nx >= width || next < 0 || next >= probability.Length) continue;
                        if (visited[next] || probability[next] <= PixelThreshold) continue;
                        visited[next] = true;
                        pending.Push(next);
                    }
                }
            }

            var core = PixelRect.FromEdges(left, top, right, bottom);
            if (core.Width < MinSize || core.Height < MinSize || sum / count < AreaThreshold) continue;

            var grow = (int)Math.Round(
                GrowRatio * core.Width * core.Height / (2.0 * (core.Width + core.Height)));
            var area = core.Inflate(grow, grow).Intersect(limit);
            if (!area.IsEmpty) areas.Add(area);
        }

        Separate(areas);
        return areas;
    }

    // Grown areas of neighbours can overlap, for example a number and the name after it.
    // Without this, the last digit would be read again as a part of the name.
    private static void Separate(List<PixelRect> areas)
    {
        for (var i = 0; i < areas.Count; i++)
        {
            for (var j = 0; j < areas.Count; j++)
            {
                PixelRect left = areas[i], right = areas[j];
                var common = left.Intersect(right);
                var isSameLine = 2 * common.Height > Math.Min(left.Height, right.Height);
                if (i == j || !isSameLine || left.X >= right.X || left.Right >= right.Right) continue;

                var middle = common.X + common.Width / 2;
                areas[i] = PixelRect.FromEdges(left.X, left.Y, middle, left.Bottom);
                areas[j] = PixelRect.FromEdges(middle, right.Y, right.Right, right.Bottom);
            }
        }
    }
}
