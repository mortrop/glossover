using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Linux.X11;

/// <summary>A desktop without Wayland, such as Cinnamon, MATE or Xfce. There every program can see the screen.</summary>
internal sealed class X11Desktop(XScreen screen) : IDesktop
{
    public event Action? ForegroundChanged
    {
        add => screen.ForegroundChanged += value;
        remove => screen.ForegroundChanged -= value;
    }

    public IReadOnlyList<Monitor> Monitors => XMonitors.Read();

    public IReadOnlyList<IAppWindow> Windows => [.. screen.Windows.Where(screen.IsForeign)];

    public IAppWindow? Foreground => screen.Foreground is { } window && screen.IsForeign(window) ? window : null;

    public IAppWindow? OwnForeground => screen.Foreground is { } window && !screen.IsForeign(window) ? window : null;

    /// <summary>Returns null under Wayland, where X11 knows only a part of the windows.</summary>
    /// <param name="ownApp">The class of windows of this app.</param>
    public static X11Desktop? TryCreate(string ownApp) =>
        !CurrentDesktop.IsWayland && XScreen.TryOpen(ownApp) is { } screen ? new X11Desktop(screen) : null;

    public ImageFrame? Take(Monitor monitor) => screen.Take(monitor.Bounds);

    public IWindowCapture? Capture(IAppWindow window) =>
        window is XAppWindow { IsOpen: true } known ? new XWindowCapture(screen, known) : null;

    public IDisposable? BorrowKeyboard(bool isX11Used) => null;

    public void Dispose()
    {
    }
}
