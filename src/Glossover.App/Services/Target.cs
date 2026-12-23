using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Services;

/// <summary>What the user chose to translate.</summary>
/// <param name="Area">Its place in physical pixels.</param>
/// <param name="Window">The window to follow, or null for a fixed place on the screen.</param>
public sealed record Target(PixelRect Area, DesktopWindow? Window = null)
{
    /// <summary>The part of the followed window to translate.</summary>
    public RelativeRect Part { get; init; } = RelativeRect.Whole;

    /// <summary>Where it is on the screen now.</summary>
    public PixelRect CurrentArea => Window is null ? Area : Part.In(Window.Bounds);

    public static Target PartOf(DesktopWindow window, RelativeRect part) =>
        new(part.In(window.Bounds), window) { Part = part };
}
