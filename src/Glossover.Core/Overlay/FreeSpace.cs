using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>
/// Finds empty space next to a text. Translations are often longer than the original,
/// but must not cover a neighbour or stick out of a button.
/// </summary>
public static class FreeSpace
{
    private const int Tolerance = 12;

    /// <summary>Extends the area to the right over pixels in the background colour.</summary>
    /// <param name="limit">The most pixels to add.</param>
    /// <param name="margin">Space to leave before the first obstacle.</param>
    public static PixelRect GrowRight(ImageFrame frame, PixelRect area, Rgb background, int limit, int margin)
    {
        var right = area.Right;
        var end = Math.Min(frame.Width, area.Right + limit + margin);
        while (right < end && IsEmptyColumn(frame, right, area, background)) right++;

        // The edge of the picture is not an obstacle that needs a margin
        if (right < frame.Width) right -= margin;
        return area with { Width = Math.Max(area.Right, right) - area.X };
    }

    private static bool IsEmptyColumn(ImageFrame frame, int x, PixelRect area, Rgb background)
    {
        for (var y = Math.Max(0, area.Y); y < Math.Min(frame.Height, area.Bottom); y++)
        {
            if (frame[x, y].DistanceTo(background) > Tolerance) return false;
        }

        return true;
    }
}
