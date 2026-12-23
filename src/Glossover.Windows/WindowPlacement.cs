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
}
