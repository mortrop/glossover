using Glossover.Core.Imaging;
using Glossover.Core.Screen;
using Glossover.Linux.Wayland;

namespace Glossover.Linux.Kde;

/// <summary>
/// The screen of KDE Plasma. KWin tells about windows with a protocol of its own and gives pictures
/// of monitors and of single windows through D-Bus.
/// </summary>
internal sealed class PlasmaDesktop : IDesktop
{
    private const string WindowList = "org_kde_plasma_window_management";

    private readonly WaylandConnection _connection;
    private readonly WaylandOutputs _outputs;
    private readonly KWinPictures _pictures;
    private readonly PlasmaPermission? _permission;
    private readonly uint _windowList;
    private readonly uint _workspaceList;
    private readonly uint _compositor;
    private readonly uint _sharedMemory;
    private readonly uint _layers;
    private readonly uint _seat;
    private readonly string _ownApp;
    private readonly Lock _lock = new();
    private readonly Dictionary<string, PlasmaWindow> _windows = [];
    private readonly HashSet<string> _hiddenWorkspaces = [];

    // From the bottom to the top
    private string[] _order = [];
    private PlasmaWindow? _front;

    private PlasmaDesktop(WaylandConnection connection, KWinPictures pictures, PlasmaPermission? permission, string ownApp)
    {
        _connection = connection;
        _pictures = pictures;
        _permission = permission;
        _ownApp = ownApp;
        _outputs = new WaylandOutputs(connection);
        _compositor = connection.Bind("wl_compositor", 1);
        _sharedMemory = connection.Bind("wl_shm", 1);
        _layers = connection.Bind("zwlr_layer_shell_v1", 1);
        _seat = connection.Bind("wl_seat", 5);
        _workspaceList = connection.Bind("org_kde_plasma_virtual_desktop_management", 2, OnWorkspaceListEvent);

        // Later versions do not send the order of windows by themselves
        _windowList = connection.Bind(WindowList, 16, OnWindowListEvent);

        // First come the windows, then what is known about them
        connection.Synchronize();
        connection.Synchronize();
    }

    public event Action? ForegroundChanged;

    public IReadOnlyList<Monitor> Monitors => _outputs.Monitors;

    public IReadOnlyList<IAppWindow> Windows
    {
        get
        {
            _ = Monitors;
            lock (_lock)
            {
                return [.. _windows.Values.Where(window => IsForeign(window) && window.IsShown)
                    .OrderByDescending(window => Array.IndexOf(_order, window.Id))];
            }
        }
    }

    public IAppWindow? Foreground
    {
        get
        {
            lock (_lock) return _front is { } front && IsForeign(front) ? front : null;
        }
    }

    public IAppWindow? OwnForeground
    {
        get
        {
            lock (_lock) return _front is { } front && !IsForeign(front) ? front : null;
        }
    }

    /// <summary>Returns null on other desktops.</summary>
    /// <param name="ownApp">The name by which KWin knows windows of this app.</param>
    public static PlasmaDesktop? TryCreate(string ownApp)
    {
        if (!IsUsed) return null;
        if (WaylandConnection.TryOpen() is not { } connection) return null;
        PlasmaPermission? permission = null;
        if (!connection.Has(WindowList))
        {
            connection.Dispose();
            permission = PlasmaPermission.Ask();
            connection = permission.WaitFor(WindowList);
        }

        if (connection is not null && KWinPictures.TryOpen() is { } pictures)
        {
            try
            {
                return new PlasmaDesktop(connection, pictures, permission, ownApp);
            }
            catch (TimeoutException)
            {
                pictures.Dispose();
            }
        }

        connection?.Dispose();
        permission?.Dispose();
        return null;
    }

    public ImageFrame? Take(Monitor monitor) =>
        _pictures.TakeMonitor(monitor.Name)?.Resize(monitor.Bounds.Width, monitor.Bounds.Height);

    public IWindowCapture? Capture(IAppWindow window) =>
        window is PlasmaWindow { IsOpen: true } known ? new WindowCapture(known, _pictures) : null;

    public IDisposable? BorrowKeyboard() => _compositor != 0 && _layers != 0 && _seat != 0
        ? new BorrowedKeyboard(_connection, _compositor, _sharedMemory, _layers, _seat)
        : null;

    public void Dispose()
    {
        _connection.Dispose();
        _pictures.Dispose();
        _permission?.Dispose();
    }

    public PixelRect ToScreen(PixelRect place) => _outputs.ToScreen(place);

    public bool IsOnActiveWorkspace(PlasmaWindow window)
    {
        lock (_lock) return window.Workspaces.Count == 0 || window.Workspaces.Any(workspace => !_hiddenWorkspaces.Contains(workspace));
    }

    /// <summary>Windows of other programs that lie over this one.</summary>
    public IReadOnlyList<PlasmaWindow> WindowsOver(PlasmaWindow window)
    {
        lock (_lock)
        {
            return [.. _order.Skip(Array.IndexOf(_order, window.Id) + 1).Select(id => _windows.GetValueOrDefault(id))
                .OfType<PlasmaWindow>().Where(other => other != window && IsForeign(other) && other.IsShown)];
        }
    }

    private static bool IsUsed =>
        Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")?.Contains("KDE", StringComparison.OrdinalIgnoreCase) == true;

    private bool IsForeign(PlasmaWindow window) => window.AppId != _ownApp;

    private void OnWorkspaceListEvent(int code, WaylandArguments arguments)
    {
        if (code != 0) return;
        var id = arguments.ReadText();
        _connection.Create(_workspaceList, 0, (code, _) =>
        {
            const int activated = 2, deactivated = 3, removed = 5;
            lock (_lock)
            {
                if (code is activated or removed) _hiddenWorkspaces.Remove(id);
                else if (code == deactivated) _hiddenWorkspaces.Add(id);
            }
        }, WaylandArguments.Write(id));

        // Only the active one is announced, so the others are hidden until then
        lock (_lock) _hiddenWorkspaces.Add(id);
    }

    private void OnWindowListEvent(int code, WaylandArguments arguments)
    {
        const int order = 3, opened = 4;
        switch (code)
        {
            case order:
                var ids = arguments.ReadText().Split(';', StringSplitOptions.RemoveEmptyEntries);
                lock (_lock) _order = ids;
                break;
            case opened:
                arguments.ReadUInt();
                var id = arguments.ReadText();
                PlasmaWindow? window = null;

                // Its events come only after this one, on the same thread
                var handle = _connection.Create(
                    _windowList, 2, (code, arguments) => OnWindowEvent(window!, code, arguments), WaylandArguments.Write(id));
                window = new PlasmaWindow(this, handle, id);
                lock (_lock) _windows[id] = window;
                break;
        }
    }

    private void OnWindowEvent(PlasmaWindow window, int code, WaylandArguments arguments)
    {
        const int title = 0, app = 1, state = 2, closed = 5, geometry = 8, enterWorkspace = 11, leaveWorkspace = 12;
        const uint active = 0x1, minimized = 0x2, skipsTaskbar = 0x1000;
        switch (code)
        {
            case title: window.Title = arguments.ReadText(); break;
            case app: window.AppId = arguments.ReadText(); break;
            case state:
                var flags = arguments.ReadUInt();
                window.IsActive = (flags & active) != 0;
                window.IsMinimized = (flags & minimized) != 0;
                window.IsPartOfDesktop = (flags & skipsTaskbar) != 0;
                FindForeground();
                break;
            case geometry:
                window.Place = new PixelRect(arguments.ReadInt(), arguments.ReadInt(), arguments.ReadInt(), arguments.ReadInt());
                break;
            case enterWorkspace:
                lock (_lock) window.Workspaces.Add(arguments.ReadText());
                break;
            case leaveWorkspace:
                lock (_lock) window.Workspaces.Remove(arguments.ReadText());
                break;
            case closed:
                window.IsOpen = false;
                lock (_lock) _windows.Remove(window.Id);
                _connection.Send(window.Handle, 7);
                _connection.Forget(window.Handle);
                FindForeground();
                break;
        }
    }

    private void FindForeground()
    {
        lock (_lock)
        {
            var front = _windows.Values.FirstOrDefault(window => window.IsActive);
            if (front == _front) return;
            _front = front;
        }

        ForegroundChanged?.Invoke();
    }

    private sealed class WindowCapture(PlasmaWindow window, KWinPictures pictures) : IWindowCapture
    {
        public ImageFrame? Take(PixelRect area, ImageFrame? reuse = null)
        {
            if (!window.IsShown || pictures.TakeWindow(window.Id) is not { } picture) return null;
            var bounds = window.Bounds;
            area = area.Intersect(bounds);
            var part = PictureScaling.PartOf(picture.Width, picture.Height, area, bounds);
            if (part.IsEmpty) return null;
            return (part == picture.Bounds ? picture : picture.Crop(part)).Resize(area.Width, area.Height);
        }

        public void Dispose()
        {
        }
    }
}
