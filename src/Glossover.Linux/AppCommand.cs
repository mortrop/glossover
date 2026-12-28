namespace Glossover.Linux;

/// <summary>
/// What the app can be asked to do from outside, for example "glossover area". Shortcuts of the
/// desktop use it.
/// </summary>
public static class AppCommand
{
    public const string Area = "area";
    public const string Again = "again";
    public const string Live = "live";
    public const string Original = "original";
    public const string Reply = "reply";
    public const string Panel = "panel";
    public const string Quit = "quit";

    public static IReadOnlyList<string> All { get; } = [Area, Again, Live, Original, Reply, Panel, Quit];

    /// <summary>The whole command that the desktop has to start.</summary>
    public static string With(string argument)
    {
        // An AppImage runs from a temporary folder, but tells where its file is
        var path = Environment.GetEnvironmentVariable("APPIMAGE") ?? Environment.ProcessPath!;
        return path.Contains(' ') ? $"\"{path}\" {argument}" : $"{path} {argument}";
    }
}
