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

    public static PixelRect GetBounds(nint window) => GetWindowRect(window, out var rect)
        ? PixelRect.FromEdges(rect.Left, rect.Top, rect.Right, rect.Bottom)
        : default;

    /// <summary>Lets the mouse through and keeps the window out of Alt+Tab.</summary>
    public static void MakeClickThrough(nint window) =>
        AddStyle(window, StyleTransparent | StyleToolWindow | StyleNoActivate);

    /// <summary>Lets the user click the window without leaving the program below it.</summary>
    public static void KeepInactive(nint window) => AddStyle(window, StyleToolWindow | StyleNoActivate);

    /// <summary>
    /// Keeps the window out of screen captures, so that the app does not read its own
    /// translations, or lets them see it again. Returns false when Windows cannot do it.
    /// </summary>
    public static bool HideFromCapture(nint window, bool isHidden = true)
    {
        const uint none = 0;
        const uint excludeFromCapture = 0x11;
        return SetWindowDisplayAffinity(window, isHidden ? excludeFromCapture : none);
    }

    private static void AddStyle(nint window, nint style) =>
        SetWindowLongPtr(window, ExtendedStyle, GetWindowLongPtr(window, ExtendedStyle) | style);
}
