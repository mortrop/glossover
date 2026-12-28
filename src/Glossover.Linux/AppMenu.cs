namespace Glossover.Linux;

/// <summary>
/// The app in the menu of the desktop. An AppImage is one file that nobody installs, so it has to
/// add itself. The desktop also takes the icon of open windows from here.
/// </summary>
public static class AppMenu
{
    private static string FilePath => Path.Combine(UserFolders.Data, "applications", DesktopEntry.FileName);

    private static string IconPath =>
        Path.Combine(UserFolders.Data, "icons", "hicolor", "256x256", "apps", "glossover.png");

    private static string Entry => DesktopEntry.Describe(AppCommand.Panel, """
        Icon=glossover
        Categories=Utility;
        StartupWMClass=glossover

        """);

    /// <summary>False also when the menu starts another copy of the app.</summary>
    public static bool IsAdded => DesktopEntry.Exists(FilePath, Entry);

    /// <param name="icon">A picture in the PNG format, 256 pixels wide.</param>
    public static void Add(Stream icon)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(IconPath)!);
        using (var file = File.Create(IconPath)) icon.CopyTo(file);
        DesktopEntry.Write(FilePath, Entry);
    }

    public static void Remove()
    {
        DesktopEntry.Delete(FilePath);
        DesktopEntry.Delete(IconPath);
    }
}
