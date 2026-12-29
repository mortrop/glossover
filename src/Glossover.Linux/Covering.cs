using Glossover.Core.Imaging;

namespace Glossover.Linux;

internal static class Covering
{
    // A window may stick out a little over a translated text
    private const double Allowed = 0.1;

    /// <summary>Whether one of the windows covers more than a small part of the area.</summary>
    public static bool IsCoveredBy(this PixelRect area, IEnumerable<PixelRect> windows) => windows.Any(window =>
    {
        var covered = window.Intersect(area);
        return (double)covered.Width * covered.Height > Allowed * area.Width * area.Height;
    });
}
