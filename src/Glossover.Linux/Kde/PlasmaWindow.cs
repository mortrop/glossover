using Glossover.Core.Imaging;
using Glossover.Core.Screen;

namespace Glossover.Linux.Kde;

/// <summary>A window that KWin tells about.</summary>
/// <param name="desktop">Knows the order of windows.</param>
/// <param name="handle">Its number in this connection.</param>
/// <param name="id">Its name for other services of KWin.</param>
internal sealed class PlasmaWindow(PlasmaDesktop desktop, uint handle, string id) : IAppWindow
{
    // How much other windows may cover
    private const double AllowedCovered = 0.1;

    public uint Handle => handle;

    public string Id => id;

    public string Title { get; set; } = "";

    public string AppId { get; set; } = "";

    /// <summary>Among all monitors, in units of the compositor.</summary>
    public PixelRect Place { get; set; }

    public HashSet<string> Workspaces { get; } = [];

    public bool IsActive { get; set; }

    public bool IsMinimized { get; set; }

    /// <summary>A panel or the desktop itself, not a window of a program.</summary>
    public bool IsPartOfDesktop { get; set; }

    public bool IsOpen { get; set; } = true;

    public PixelRect Bounds => desktop.ToScreen(Place);

    public string? Program => AppId.Length > 0 ? AppId : null;

    public string? ProgramName => Title.Length > 0 ? Title : Program;

    /// <summary>Whether the user can see it, unless something covers it.</summary>
    public bool IsShown => IsOpen && !IsMinimized && !IsPartOfDesktop && !Place.IsEmpty && desktop.IsOnActiveWorkspace(this);

    public bool IsInView(PixelRect area)
    {
        if (!IsShown) return false;
        var allowed = AllowedCovered * area.Width * area.Height;
        return desktop.WindowsOver(this).All(window =>
        {
            var covered = window.Bounds.Intersect(area);
            return covered.IsEmpty || (double)covered.Width * covered.Height <= allowed;
        });
    }
}
