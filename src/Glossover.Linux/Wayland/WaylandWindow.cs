using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Linux.Wayland;

/// <summary>A window that the compositor tells about.</summary>
internal sealed class WaylandWindow(WaylandDesktop desktop, uint handle) : IAppWindow
{
    public uint Handle => handle;

    /// <summary>The object with the state of the window, or 0 before it is known.</summary>
    public uint Details { get; set; }

    public string Title { get; set; } = "";

    public string AppId { get; set; } = "";

    /// <summary>The monitor and the place on it, in units of the compositor.</summary>
    public (uint Output, PixelRect Place) Geometry { get; set; }

    public HashSet<uint> Workspaces { get; } = [];

    public bool IsActive { get; set; }

    public bool IsMinimized { get; set; }

    public bool IsOpen { get; set; } = true;

    public PixelRect Bounds => desktop.ToScreen(Geometry.Output, Geometry.Place);

    public string? Program => AppId.Length > 0 ? AppId : null;

    // Programs of Windows and games of Steam have only a technical name
    public string? ProgramName => Title.Length > 0 ? Title : Program;

    /// <summary>Whether the user can see it, unless something covers it.</summary>
    public bool IsShown => IsOpen && !IsMinimized && !Bounds.IsEmpty && desktop.IsOnActiveWorkspace(this);

    // The order of windows is not known, but the one in use is on top
    public bool IsInView(PixelRect area) => IsShown
        && (IsActive || desktop.Foreground is not { } front || ReferenceEquals(front, this) || !area.IsCoveredBy([front.Bounds]));
}
