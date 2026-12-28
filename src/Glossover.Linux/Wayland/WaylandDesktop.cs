using Glossover.Core.Imaging;
using Glossover.Core.Screen;
using Glossover.Linux.X11;

namespace Glossover.Linux.Wayland;

/// <summary>
/// The screen of a Wayland desktop that lets programs copy it with the protocol
/// ext-image-copy-capture. COSMIC also tells the places of windows.
/// </summary>
internal sealed class WaylandDesktop : IDesktop
{
    private readonly WaylandConnection _connection;
    private readonly uint _sharedMemory;
    private readonly uint _captureManager;
    private readonly uint _outputSources;
    private readonly uint _windowSources;
    private readonly uint _details;
    private readonly uint _compositor;
    private readonly uint _layers;
    private readonly uint _seat;
    private readonly string _ownApp;
    private readonly Lock _lock = new();
    private readonly Dictionary<uint, Output> _outputs = [];
    private readonly Dictionary<uint, WaylandWindow> _windows = [];
    private readonly HashSet<uint> _hiddenWorkspaces = [];
    private IReadOnlyList<Monitor> _screens = [];
    private WaylandWindow? _front;

    private WaylandDesktop(WaylandConnection connection, string ownApp)
    {
        _connection = connection;
        _ownApp = ownApp;
        _sharedMemory = connection.Bind("wl_shm", 1);
        _captureManager = connection.Bind("ext_image_copy_capture_manager_v1", 1);
        _outputSources = connection.Bind("ext_output_image_capture_source_manager_v1", 1);
        _windowSources = connection.Bind("ext_foreign_toplevel_image_capture_source_manager_v1", 1);

        _compositor = connection.Bind("wl_compositor", 1);
        _layers = connection.Bind("zwlr_layer_shell_v1", 1);
        _seat = connection.Bind("wl_seat", 5);

        var places = connection.Bind("zxdg_output_manager_v1", 3);
        var outputs = new Queue<Output>();
        foreach (var handle in connection.BindAll("wl_output", 4, () =>
        {
            outputs.Enqueue(new Output());
            return outputs.Last().OnEvent;
        }))
        {
            var output = _outputs[handle] = outputs.Dequeue();
            if (places != 0) connection.Create(places, 1, output.OnPlaceEvent, [handle]);
        }

        connection.Bind("ext_workspace_manager_v1", 1, OnWorkspaceManagerEvent);
        _details = connection.Bind("zcosmic_toplevel_info_v1", 3);
        connection.Bind("ext_foreign_toplevel_list_v1", 1, OnWindowListEvent);

        // First come the windows, then the answers to the questions about them
        connection.Synchronize();
        connection.Synchronize();
    }

    public event Action? ForegroundChanged;

    public IReadOnlyList<Monitor> Monitors
    {
        get
        {
            var screens = XMonitors.Read();
            lock (_lock)
            {
                _screens = screens;
                return [.. _outputs.Values.Select(ToMonitor)];
            }
        }
    }

    public IReadOnlyList<IAppWindow> Windows
    {
        get
        {
            _ = Monitors;
            lock (_lock)
                return [.. _windows.Values.Where(IsForeign).Where(window => window.IsShown).OrderByDescending(window => window == _front)];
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

    /// <summary>Returns null when the compositor cannot do what is needed.</summary>
    /// <param name="ownApp">The name by which the compositor knows windows of this app.</param>
    public static WaylandDesktop? TryCreate(string ownApp)
    {
        if (WaylandConnection.TryOpen() is not { } connection) return null;
        if (connection.Has("ext_image_copy_capture_manager_v1") && connection.Has("ext_output_image_capture_source_manager_v1"))
        {
            try
            {
                return new WaylandDesktop(connection, ownApp);
            }
            catch (TimeoutException)
            {
            }
        }

        connection.Dispose();
        return null;
    }

    public ImageFrame? Take(Monitor monitor)
    {
        uint output;
        lock (_lock) output = _outputs.FirstOrDefault(pair => pair.Value.Name == monitor.Name).Key;
        if (output == 0) return null;
        using var session = Open(_outputSources, output);
        if (!session.Update()) return null;

        var picture = session.Copy(new PixelRect(0, 0, session.Size.Width, session.Size.Height), null);
        return picture.Resize(monitor.Bounds.Width, monitor.Bounds.Height);
    }

    public IWindowCapture? Capture(IAppWindow window) =>
        window is WaylandWindow { IsOpen: true } known && _windowSources != 0
            ? new WindowCapture(known, Open(_windowSources, known.Handle))
            : null;

    public IDisposable? BorrowKeyboard() => _compositor != 0 && _layers != 0 && _seat != 0
        ? new BorrowedKeyboard(_connection, _compositor, _sharedMemory, _layers, _seat)
        : null;

    public void Dispose() => _connection.Dispose();

    /// <summary>Changes a place on one monitor from the units of the compositor.</summary>
    public PixelRect ToScreen(uint output, PixelRect place)
    {
        lock (_lock)
        {
            if (!_outputs.TryGetValue(output, out var found) || found.Place.IsEmpty) return default;
            var screen = ToMonitor(found).Bounds;
            int X(int x) => screen.X + (int)Math.Round((double)x * screen.Width / found.Place.Width);
            int Y(int y) => screen.Y + (int)Math.Round((double)y * screen.Height / found.Place.Height);
            return PixelRect.FromEdges(X(place.X), Y(place.Y), X(place.Right), Y(place.Bottom));
        }
    }

    public bool IsOnActiveWorkspace(WaylandWindow window)
    {
        lock (_lock) return window.Workspaces.Count == 0 || window.Workspaces.Any(workspace => !_hiddenWorkspaces.Contains(workspace));
    }

    private bool IsForeign(WaylandWindow window) => window.AppId != _ownApp;

    private Monitor ToMonitor(Output output) =>
        _screens.FirstOrDefault(screen => screen.Name == output.Name) ?? new Monitor(output.Name, output.Place);

    private CaptureSession Open(uint sources, uint target) => new(
        _connection, _sharedMemory, _captureManager, _connection.Create(sources, 0, null, [target]));

    private void OnWorkspaceManagerEvent(int code, WaylandArguments arguments)
    {
        if (code != 1) return;
        var workspace = arguments.ReadUInt();
        _connection.Listen(workspace, (code, arguments) =>
        {
            const int state = 3, active = 1;
            if (code != state) return;
            var isActive = (arguments.ReadUInt() & active) != 0;
            lock (_lock)
            {
                if (isActive) _hiddenWorkspaces.Remove(workspace);
                else _hiddenWorkspaces.Add(workspace);
            }
        });
    }

    private void OnWindowListEvent(int code, WaylandArguments arguments)
    {
        if (code != 0) return;
        var handle = arguments.ReadUInt();
        var window = new WaylandWindow(this, handle);
        lock (_lock) _windows[handle] = window;
        _connection.Listen(handle, (code, arguments) => OnWindowEvent(window, code, arguments));
        if (_details != 0)
            window.Details = _connection.Create(_details, 1, (code, arguments) => OnDetailsEvent(window, code, arguments), [handle]);
    }

    private void OnWindowEvent(WaylandWindow window, int code, WaylandArguments arguments)
    {
        const int closed = 0, title = 2, app = 3;
        switch (code)
        {
            case title: window.Title = arguments.ReadText(); break;
            case app: window.AppId = arguments.ReadText(); break;
            case closed:
                window.IsOpen = false;
                lock (_lock) _windows.Remove(window.Handle);
                if (window.Details != 0) _connection.Send(window.Details, 0);
                _connection.Forget(window.Details);
                _connection.Send(window.Handle, 0);
                _connection.Forget(window.Handle);
                FindForeground();
                break;
        }
    }

    private void OnDetailsEvent(WaylandWindow window, int code, WaylandArguments arguments)
    {
        const int state = 8, geometry = 9, enterWorkspace = 10, leaveWorkspace = 11;
        const uint minimized = 1, activated = 2;
        switch (code)
        {
            case state:
                var states = arguments.ReadArray();
                window.IsMinimized = states.Contains(minimized);
                window.IsActive = states.Contains(activated);
                FindForeground();
                break;
            case geometry:
                window.Geometry = (
                    arguments.ReadUInt(),
                    new PixelRect(arguments.ReadInt(), arguments.ReadInt(), arguments.ReadInt(), arguments.ReadInt()));
                break;
            case enterWorkspace:
                lock (_lock) window.Workspaces.Add(arguments.ReadUInt());
                break;
            case leaveWorkspace:
                lock (_lock) window.Workspaces.Remove(arguments.ReadUInt());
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

    /// <summary>What the compositor tells about a monitor.</summary>
    private sealed class Output
    {
        public string Name { get; private set; } = "";

        /// <summary>In units of the compositor.</summary>
        public PixelRect Place { get; private set; }

        public void OnEvent(int code, WaylandArguments arguments)
        {
            const int name = 4;
            if (code == name) Name = arguments.ReadText();
        }

        public void OnPlaceEvent(int code, WaylandArguments arguments)
        {
            const int position = 0, size = 1;
            if (code == position) Place = Place with { X = arguments.ReadInt(), Y = arguments.ReadInt() };
            if (code == size) Place = Place with { Width = arguments.ReadInt(), Height = arguments.ReadInt() };
        }
    }

    private sealed class WindowCapture(WaylandWindow window, CaptureSession session) : IWindowCapture
    {
        public ImageFrame? Take(PixelRect area, ImageFrame? reuse = null)
        {
            if (!session.Update()) return null;

            // On a scaled monitor the picture can have more pixels than the window has for X11 programs
            var bounds = window.Bounds;
            area = area.Intersect(bounds);
            if (area.IsEmpty) return null;
            double x = (double)session.Size.Width / bounds.Width, y = (double)session.Size.Height / bounds.Height;
            var part = PixelRect.FromEdges(
                (int)((area.X - bounds.X) * x), (int)((area.Y - bounds.Y) * y),
                (int)((area.Right - bounds.X) * x), (int)((area.Bottom - bounds.Y) * y))
                .Intersect(new PixelRect(0, 0, session.Size.Width, session.Size.Height));
            return part.IsEmpty ? null : session.Copy(part, reuse).Resize(area.Width, area.Height);
        }

        public void Dispose() => session.Dispose();
    }
}
