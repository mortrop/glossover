using Glossover.Core.Imaging;
using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>Places windows in physical pixels, regardless of the scaling of each monitor.</summary>
public static class WindowPlacement
{
    public static void MoveTopmost(nint window, PixelRect area)
    {
        const nint topmost = -1;
        const uint noActivate = 0x0010;
        SetWindowPos(window, topmost, area.X, area.Y, area.Width, area.Height, noActivate);
    }

    /// <summary>Lets the mouse through and keeps the window out of Alt+Tab.</summary>
    public static void MakeClickThrough(nint window) => SetWindowLongPtr(
        window, ExtendedStyle,
        GetWindowLongPtr(window, ExtendedStyle) | StyleTransparent | StyleToolWindow | StyleNoActivate);

    /// <summary>
    /// Keeps the window out of screen captures, so that the app does not read its own
    /// translations. Returns false when Windows cannot do it.
    /// </summary>
    public static bool HideFromCapture(nint window)
    {
        const uint excludeFromCapture = 0x11;
        return SetWindowDisplayAffinity(window, excludeFromCapture);
    }
}
