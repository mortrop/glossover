using Glossover.Core.Imaging;

namespace Glossover.Core.Overlay;

/// <summary>Where the window with the translations is.</summary>
/// <param name="X">Left edge in physical pixels.</param>
/// <param name="Y">Top edge in physical pixels.</param>
/// <param name="Width">Width in units of the interface, so that it looks the same on every monitor.</param>
/// <param name="Height">Height in units of the interface.</param>
public sealed record WindowPlace(int X, int Y, double Width, double Height)
{
    private const double DefaultWidth = 468;
    private const double DefaultHeight = 408;

    // This part has to be on a monitor, or the user could not drag the window
    private const int Grip = 64;

    /// <summary>
    /// The last place, if it is still on some monitor. Otherwise the middle of another monitor
    /// than the translated one, or the side of the only monitor that is farther from the text.
    /// </summary>
    /// <param name="last">Where the user has left the window.</param>
    /// <param name="translated">The translated place.</param>
    /// <param name="monitors">All the monitors.</param>
    /// <param name="scale">Pixels in one unit of the interface.</param>
    public static WindowPlace Choose(
        WindowPlace? last, PixelRect translated, IReadOnlyList<PixelRect> monitors, double scale)
    {
        if (last is not null && monitors.Any(monitor => Contains(monitor, last.X + Grip, last.Y + Grip))) return last;

        int middle = translated.X + translated.Width / 2, width = (int)(DefaultWidth * scale), height = (int)(DefaultHeight * scale);
        var used = monitors.FirstOrDefault(monitor => Contains(monitor, middle, translated.Y + translated.Height / 2));
        var other = monitors.FirstOrDefault(monitor => monitor != used);
        var target = other.IsEmpty ? used : other;
        var x = !other.IsEmpty ? target.X + (target.Width - width) / 2
            : middle < target.X + target.Width / 2 ? target.Right - width
            : target.X;
        return new WindowPlace(x, target.Y + (target.Height - height) / 2, DefaultWidth, DefaultHeight);
    }

    private static bool Contains(PixelRect monitor, int x, int y) => !monitor.Intersect(new PixelRect(x, y, 1, 1)).IsEmpty;
}
