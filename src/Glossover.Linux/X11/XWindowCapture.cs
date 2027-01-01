using Glossover.Core.Imaging;

namespace Glossover.Linux.X11;

/// <summary>Pictures of a window of an X11 program. They also work under Wayland.</summary>
internal sealed class XWindowCapture(XScreen screen, XAppWindow window) : IWindowCapture
{
    public ImageFrame? Take(PixelRect area, ImageFrame? reuse = null) => window.IsShown ? screen.Take(window, area) : null;

    public void Dispose()
    {
    }
}
