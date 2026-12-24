using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Overlay;

/// <summary>Tells bold text from regular by how thick its strokes are.</summary>
public static class LetterStrokes
{
    // Measured on regular and bold faces of twelve common fonts, from 12 to 40 pixels.
    // Bold faces with very thin parts, such as Times New Roman, are taken for regular: a lower
    // limit would find them, but it would also make some regular fonts bold.
    // Smoothed edges make small letters look thicker than they are.
    private const double BoldThickness = 0.155;
    private const double Smoothing = 0.6;

    /// <summary>
    /// Null for text over a picture, where strokes cannot be measured, and for Arabic letters,
    /// which are as thick in some regular fonts as in others that are bold.
    /// </summary>
    public static bool? IsBold(ImageFrame frame, TextLine line)
    {
        var area = line.Bounds.Intersect(frame.Bounds);
        if (area.IsEmpty || ReadingDirection.IsRightToLeft(line.Text)) return null;

        var colors = TextColors.Sample(frame, area);
        if (!colors.IsPlain(frame, area)) return null;

        var limit = (BoldThickness * FontSizes.Estimate(frame, line, colors)) + Smoothing;
        return Thickness(frame, area, colors) > limit;
    }

    /// <summary>Average width of a stroke in pixels: all the ink divided by the number of strokes.</summary>
    private static double Thickness(ImageFrame frame, PixelRect area, TextColors colors)
    {
        double contrast = Math.Max(1, colors.Text.DistanceTo(colors.Background));
        double ink = 0, edges = 0;
        for (var y = area.Y; y < area.Bottom; y++)
        {
            var previous = 0.0;
            for (var x = area.X; x < area.Right; x++)
            {
                var current = Math.Min(1, frame[x, y].DistanceTo(colors.Background) / contrast);
                ink += current;
                edges += Math.Abs(current - previous);
                previous = current;
            }

            edges += previous;
        }

        // Every stroke has two edges
        return edges == 0 ? 0 : ink / (edges / 2);
    }
}
