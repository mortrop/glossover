using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>Where the bar of the live translation is until the user moves it.</summary>
public static class BarPlace
{
    private const double Gap = 8;
    private const double SmallPlace = 420;

    /// <summary>
    /// At the top of a large place, above a small one, or below it when there is no room.
    /// Never over the edges of the monitor.
    /// </summary>
    /// <param name="place">The translated place.</param>
    /// <param name="width">Width of the bar with its shadow.</param>
    /// <param name="height">Height of the bar with its shadow.</param>
    /// <param name="shadow">Room for the shadow on each side.</param>
    /// <param name="monitor">The monitor with the place.</param>
    /// <param name="scale">Pixels in one unit of the interface.</param>
    /// <returns>The corner of the bar relative to the place.</returns>
    public static (int X, int Y) Next(PixelRect place, int width, int height, int shadow, PixelRect monitor, double scale)
    {
        var gap = (int)(Gap * scale);
        var left = place.X + (place.Width - width) / 2;
        left = Math.Min(left, monitor.Right - gap + shadow - width);
        left = Math.Max(left, monitor.X + gap - shadow);

        var x = left - place.X;
        if (place.Height > SmallPlace * scale) return (x, gap - shadow);

        var above = shadow - gap - height;
        return place.Y + above + shadow >= monitor.Y ? (x, above) : (x, place.Height + gap - shadow);
    }
}
