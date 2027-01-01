namespace Glossover.Linux;

/// <summary>Starts the app when the user logs in. All desktops look for programs in the same folder.</summary>
public static class Autostart
{
    /// <summary>Tells the app that nobody is waiting for it, so it should not open its panel.</summary>
    public const string QuietArgument = "--quiet";

    private static string FilePath => Path.Combine(UserFolders.Config, "autostart", DesktopEntry.FileName);

    private static string Entry => DesktopEntry.Describe(QuietArgument);

    /// <summary>False also when the entry leads to another copy of the app.</summary>
    public static bool IsEnabled
    {
        get => DesktopEntry.Exists(FilePath, Entry);
        set
        {
            if (value) DesktopEntry.Write(FilePath, Entry);
            else DesktopEntry.Delete(FilePath);
        }
    }
}
