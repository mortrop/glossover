using Glossover.Linux.Wayland;

namespace Glossover.Linux.Kde;

/// <summary>
/// Until Plasma 6.8 KWin shows windows and pictures only to programs whose entry in the app menu
/// says that they need it. An AppImage runs from another folder every time, so the entry is
/// written at the start and removed at the end. It is not shown in the menu.
/// </summary>
internal sealed class PlasmaPermission : IDisposable
{
    private const int Tries = 20;
    private static readonly TimeSpan TryTime = TimeSpan.FromMilliseconds(250);

    private static string FilePath => Path.Combine(UserFolders.Data, "applications", "glossover-kwin.desktop");

    private PlasmaPermission()
    {
    }

    public static PlasmaPermission Ask()
    {
        try
        {
            DesktopEntry.Write(FilePath, $"""
                [Desktop Entry]
                Type=Application
                Name=Glossover
                Exec="{Environment.ProcessPath}"
                NoDisplay=true
                X-KDE-Wayland-Interfaces=org_kde_plasma_window_management
                X-KDE-DBUS-Restricted-Interfaces=org.kde.KWin.ScreenShot2

                """.ReplaceLineEndings("\n"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }

        return new PlasmaPermission();
    }

    /// <summary>Connects again until KWin has read the entry. Returns null when it does not agree.</summary>
    public WaylandConnection? WaitFor(string type)
    {
        for (var i = 0; i < Tries; i++)
        {
            if (WaylandConnection.TryOpen() is not { } connection) return null;
            if (connection.Has(type)) return connection;
            connection.Dispose();
            Thread.Sleep(TryTime);
        }

        return null;
    }

    public void Dispose() => DesktopEntry.Delete(FilePath);
}
