using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>
/// Finds empty space next to a text. Translations are often longer than the original,
/// but must not cover a neighbour or stick out of a button.
/// </summary>
public static class FreeSpace
{
    private const int Tolerance = 12;
    private const int ScanTolerance = 40;

    /// <summary>Extends the area over pixels in the background colour, to the side where the text ends.</summary>
    /// <param name="frame">The whole picture.</param>
    /// <param name="area">Place of the original text.</param>
    /// <param name="background">Colour behind the text.</param>
    /// <param name="toLeft">For text that starts on the right.</param>
    /// <param name="limit">The most pixels to add.</param>
    /// <param name="margin">Space to leave before the first obstacle.</param>
    /// <param name="isScan">Paper is never as even as a window.</param>
    public static PixelRect Grow(
        ImageFrame frame, PixelRect area, Rgb background, bool toLeft, int limit, int margin, bool isScan = false)
    {
        var tolerance = isScan ? ScanTolerance : Tolerance;
        if (toLeft)
        {
            var left = area.X;
            var start = Math.Max(0, area.X - limit - margin);
            while (left > start && IsEmptyColumn(frame, left - 1, area, background, tolerance)) left--;
            if (left > 0) left += margin;
            return PixelRect.FromEdges(Math.Min(area.X, left), area.Y, area.Right, area.Bottom);
        }

        var right = area.Right;
        var end = Math.Min(frame.Width, area.Right + limit + margin);
        while (right < end && IsEmptyColumn(frame, right, area, background, tolerance)) right++;

        // The edge of the picture is not an obstacle that needs a margin
        if (right < frame.Width) right -= margin;
        return area with { Width = Math.Max(area.Right, right) - area.X };
    }

    private static bool IsEmptyColumn(ImageFrame frame, int x, PixelRect area, Rgb background, int tolerance)
    {
        for (var y = Math.Max(0, area.Y); y < Math.Min(frame.Height, area.Bottom); y++)
        {
            if (frame[x, y].DistanceTo(background) > tolerance) return false;
        }

        return true;
    }
}
