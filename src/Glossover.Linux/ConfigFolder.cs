namespace Glossover.Linux;

/// <summary>The folder where programs keep the settings of the user.</summary>
internal static class ConfigFolder
{
    public static string Path =>
        Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } folder
            ? folder
            : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
}
