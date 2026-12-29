using Glossover.Core.Imaging;
using Glossover.Linux.X11;

namespace Glossover.Linux.Wayland;

/// <summary>
/// Monitors as the compositor sees them. It measures in units of its own, which on a scaled monitor
/// are larger than the ones of X11 windows.
/// </summary>
internal sealed class WaylandOutputs
{
    private readonly Lock _lock = new();
    private readonly Dictionary<uint, Output> _outputs = [];
    private IReadOnlyList<Monitor> _screens = [];

    /// <summary>The places are known after the next <see cref="WaylandConnection.Synchronize"/>.</summary>
    public WaylandOutputs(WaylandConnection connection)
    {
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
    }

    /// <summary>Reads the places for X11 again, because the user may have changed them.</summary>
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

    /// <summary>Returns 0 when there is no such monitor.</summary>
    public uint Find(string name)
    {
        lock (_lock) return _outputs.FirstOrDefault(pair => pair.Value.Name == name).Key;
    }

    /// <summary>Changes a place on one monitor from the units of the compositor.</summary>
    public PixelRect ToScreen(uint output, PixelRect place)
    {
        lock (_lock) return _outputs.TryGetValue(output, out var found) ? ToScreen(found, place) : default;
    }

    /// <summary>Changes a place among all monitors from the units of the compositor.</summary>
    public PixelRect ToScreen(PixelRect place)
    {
        lock (_lock)
        {
            // A window can lie on two monitors. The one with the larger part decides about the units.
            var output = _outputs.Values.MaxBy(output => Size(output.Place.Intersect(place)));
            return output is null ? default
                : ToScreen(output, place with { X = place.X - output.Place.X, Y = place.Y - output.Place.Y });
        }
    }

    private static long Size(PixelRect area) => area.IsEmpty ? 0 : (long)area.Width * area.Height;

    private PixelRect ToScreen(Output output, PixelRect place)
    {
        if (output.Place.IsEmpty) return default;
        var screen = ToMonitor(output).Bounds;
        int X(int x) => screen.X + (int)Math.Round((double)x * screen.Width / output.Place.Width);
        int Y(int y) => screen.Y + (int)Math.Round((double)y * screen.Height / output.Place.Height);
        return PixelRect.FromEdges(X(place.X), Y(place.Y), X(place.Right), Y(place.Bottom));
    }

    private Monitor ToMonitor(Output output) =>
        _screens.FirstOrDefault(screen => screen.Name == output.Name) ?? new Monitor(output.Name, output.Place);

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
}
