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

    /// <summary>Works for text on one colour.</summary>
    public static bool IsBold(ImageFrame frame, TextBlock block, TextColors colors, double fontSize) =>
        fontSize > 0 && Thickness(frame, block, colors) > (BoldThickness * fontSize) + Smoothing;

    /// <summary>Average width of a stroke in pixels: all the ink divided by the number of strokes.</summary>
    private static double Thickness(ImageFrame frame, TextBlock block, TextColors colors)
    {
        double contrast = Math.Max(1, colors.Text.DistanceTo(colors.Background));
        double ink = 0, edges = 0;
        foreach (var line in block.Lines)
        {
            var area = line.Bounds.Intersect(frame.Bounds);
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
        }

        // Every stroke has two edges
        return edges == 0 ? 0 : ink / (edges / 2);
    }
}
