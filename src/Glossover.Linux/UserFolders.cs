namespace Glossover.Linux;

/// <summary>Folders of the user in which programs and desktops look for files.</summary>
internal static class UserFolders
{
    /// <summary>Settings of programs.</summary>
    public static string Config => Find("XDG_CONFIG_HOME", ".config");

    /// <summary>Programs and icons, among others.</summary>
    public static string Data => Find("XDG_DATA_HOME", Path.Combine(".local", "share"));

    private static string Find(string variable, string usual) =>
        Environment.GetEnvironmentVariable(variable) is { Length: > 0 } folder
            ? folder
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), usual);
}
