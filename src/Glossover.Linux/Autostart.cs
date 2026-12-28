namespace Glossover.Linux;

/// <summary>Starts the app when the user logs in. All desktops look for programs in the same folder.</summary>
public static class Autostart
{
    /// <summary>Tells the app that nobody is waiting for it, so it should not open its panel.</summary>
    public const string QuietArgument = "--quiet";

    private static string FilePath => Path.Combine(ConfigFolder.Path, "autostart", "glossover.desktop");

    private static string Entry => $"""
        [Desktop Entry]
        Type=Application
        Name=Glossover
        Exec={AppCommand.With(QuietArgument)}

        """;

    /// <summary>False also when the entry leads to another copy of the app.</summary>
    public static bool IsEnabled
    {
        get => File.Exists(FilePath) && File.ReadAllText(FilePath) == Entry;
        set
        {
            if (value)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, Entry);
            }
            else
            {
                File.Delete(FilePath);
            }
        }
    }
}
