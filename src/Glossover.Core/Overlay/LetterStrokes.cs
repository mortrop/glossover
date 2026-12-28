using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Overlay;

/// <summary>Tells bold text from regular by how thick its strokes are.</summary>
public static class LetterStrokes
{
    // Measured on regular and bold faces of twelve common fonts, from 12 to 40 pixels.
    // Bold faces with very thin parts, such as Times New Roman, are taken for regular: a lower
    // limit would find them, but it would also make some regular fonts bold.
    private const double BoldThickness = 0.155;

    // Smoothed edges make small letters look thicker than they are, above all light ones
    private const double LightSmoothing = 0.75;
    private const double DarkSmoothing = 0.4;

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

        var smoothing = colors.Text.Luminance > colors.Background.Luminance ? LightSmoothing : DarkSmoothing;
        var limit = (BoldThickness * FontSizes.Estimate(frame, line, colors)) + smoothing;
        return Thickness(frame, area, colors) > limit;
    }

    /// <summary>Average width of a stroke in pixels: all the ink divided by the number of strokes.</summary>
    private static double Thickness(ImageFrame frame, PixelRect area, TextColors colors)
    {
        var (text, background) = (colors.Text, colors.Background);
        int red = text.R - background.R, green = text.G - background.G, blue = text.B - background.B;
        double contrast = Math.Max(1, (red * red) + (green * green) + (blue * blue));
        double ink = 0, edges = 0;
        for (var y = area.Y; y < area.Bottom; y++)
        {
            var previous = 0.0;
            for (var x = area.X; x < area.Right; x++)
            {
                // How much of the pixel is covered. Smoothing for flat screens colours the edges, and
                // each channel is covered by a different amount then.
                var pixel = frame[x, y];
                var current = Math.Clamp(
                    (((pixel.R - background.R) * red) + ((pixel.G - background.G) * green) + ((pixel.B - background.B) * blue)) / contrast,
                    0, 1);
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
