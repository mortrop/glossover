using Glossover.Linux.Kde;
using Glossover.Linux.Wayland;

namespace Glossover.Linux;

public static class Desktop
{
    /// <summary>Connects to the desktop in use, or returns null when the app cannot see its screen.</summary>
    /// <param name="ownApp">The name by which the desktop knows windows of this app.</param>
    public static IDesktop? Open(string ownApp) =>
        (IDesktop?)PlasmaDesktop.TryCreate(ownApp) ?? WaylandDesktop.TryCreate(ownApp);
}
