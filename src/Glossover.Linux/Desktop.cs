using Glossover.Linux.Gnome;
using Glossover.Linux.Kde;
using Glossover.Linux.Shortcuts;
using Glossover.Linux.Wayland;
using Glossover.Linux.X11;

namespace Glossover.Linux;

public static class Desktop
{
    /// <summary>Connects to the desktop in use, or returns null when the app cannot see its screen.</summary>
    /// <param name="ownApp">The name by which the desktop knows windows of this app.</param>
    public static IDesktop? Open(string ownApp) =>
        (IDesktop?)X11Desktop.TryCreate(ownApp)
        ?? (IDesktop?)PlasmaDesktop.TryCreate(ownApp)
        ?? (IDesktop?)GnomeDesktop.TryCreate(ownApp)
        ?? WaylandDesktop.TryCreate(ownApp);

    /// <summary>Returns null when the app cannot add shortcuts to this desktop.</summary>
    public static IDesktopShortcuts? FindShortcuts() =>
        CurrentDesktop.IsCosmic ? new CosmicShortcuts()
        : CurrentDesktop.IsPlasma ? new PlasmaShortcuts()
        : CurrentDesktop.IsGnome ? new GnomeShortcuts()
        : null;
}
