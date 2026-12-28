namespace Glossover.Linux;

/// <summary>A file that describes the app to the desktop.</summary>
internal static class DesktopEntry
{
    public const string FileName = "glossover.desktop";

    public static string Describe(string argument, string more = "") => $"""
        [Desktop Entry]
        Type=Application
        Name=Glossover
        Exec={AppCommand.With(argument)}
        {more}
        """.ReplaceLineEndings("\n");

    /// <summary>False also when the file leads to another copy of the app.</summary>
    public static bool Exists(string path, string entry) => File.Exists(path) && File.ReadAllText(path) == entry;

    public static void Write(string path, string entry)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, entry);
    }

    // Unlike File.Delete, accepts also a folder that does not exist
    public static void Delete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
