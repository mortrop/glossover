using Glossover.Core.Imaging;
using Glossover.Core.Screen;
using Glossover.Linux.X11;
using Tmds.DBus.Protocol;

namespace Glossover.Linux.Gnome;

/// <summary>
/// The screen of GNOME. It gives pictures of monitors, but tells programs nothing about windows of
/// others. The app knows only the ones of X11 programs, which are also most games.
/// </summary>
internal sealed class GnomeDesktop : IDesktop
{
    private readonly Lock _lock = new();
    private readonly DBusConnection _bus;
    private readonly XScreen _screen;
    private readonly ScreenCast _cast;
    private Task<IReadOnlyList<SharedMonitor>>? _pictures;

    private GnomeDesktop(DBusConnection bus, XScreen screen)
    {
        _bus = bus;
        _screen = screen;
        _cast = new ScreenCast(bus);
    }

    public event Action? ForegroundChanged
    {
        add => _screen.ForegroundChanged += value;
        remove => _screen.ForegroundChanged -= value;
    }

    public IReadOnlyList<Monitor> Monitors => XMonitors.Read();

    public IReadOnlyList<IAppWindow> Windows => [.. _screen.Windows.Where(_screen.IsForeign)];

    public IAppWindow? Foreground => _screen.Foreground is { } window && _screen.IsForeign(window) ? window : null;

    public IAppWindow? OwnForeground => _screen.Foreground is { } window && !_screen.IsForeign(window) ? window : null;

    /// <summary>Returns null on other desktops.</summary>
    /// <param name="ownApp">The class of windows of this app.</param>
    public static GnomeDesktop? TryCreate(string ownApp) =>
        CurrentDesktop.IsGnome && CurrentDesktop.IsWayland && VideoFrames.AreAvailable
        && XScreen.TryOpen(ownApp) is { } screen && SessionBus.TryOpen() is { } bus
            ? new GnomeDesktop(bus, screen)
            : null;

    public ImageFrame? Take(Monitor monitor)
    {
        // A game on the full screen needs no permission, and a question would throw the user out of it
        if (_screen.Foreground is { } front && _screen.IsForeign(front) && Monitors.Any(other => other.Bounds == front.Bounds))
        {
            if (front.Bounds == monitor.Bounds) return _screen.Take(front, monitor.Bounds);
            if (!_cast.IsAllowed) return null;
        }

        // All monitors come together
        Task<IReadOnlyList<SharedMonitor>> pictures;
        var monitorCount = Monitors.Count;
        lock (_lock) pictures = _pictures is { IsCompleted: false } ? _pictures : _pictures = _cast.TakeAsync(monitorCount);
        var picture = Find(monitor.Bounds, pictures.GetAwaiter().GetResult());
        return picture?.Resize(monitor.Bounds.Width, monitor.Bounds.Height);
    }

    public IWindowCapture? Capture(IAppWindow window) =>
        window is XAppWindow { IsOpen: true } known ? new XWindowCapture(_screen, known) : null;

    public IDisposable? BorrowKeyboard(bool isX11Used) => null;

    public void Dispose() => _bus.Dispose();

    /// <summary>
    /// Finds the picture of a monitor. X11 programs may see all monitors larger than they are for
    /// the compositor, but always by the same factor.
    /// </summary>
    internal static ImageFrame? Find(PixelRect monitor, IReadOnlyList<SharedMonitor> pictures) => pictures.FirstOrDefault(shared =>
    {
        const double allowedError = 2;
        var scale = (double)monitor.Width / shared.Place.Width;
        return Math.Abs(shared.Place.X * scale - monitor.X) <= allowedError
            && Math.Abs(shared.Place.Y * scale - monitor.Y) <= allowedError
            && Math.Abs(shared.Place.Height * scale - monitor.Height) <= allowedError;
    })?.Picture;
}
