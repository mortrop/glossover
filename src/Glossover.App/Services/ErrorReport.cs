using System.Reflection;

namespace Glossover.App.Services;

/// <summary>
/// Leaves a note about what has closed the app, so that the user can attach it to a report.
/// It contains no texts from the screen.
/// </summary>
internal static class ErrorReport
{
    private static readonly string FilePath = Path.Combine(Settings.DefaultFolder, "error.txt");

    public static void Save(object problem)
    {
        try
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            Directory.CreateDirectory(Settings.DefaultFolder);
            File.WriteAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm} Glossover {version}, {Environment.OSVersion}\n\n{Describe(problem as Exception)}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    // Messages are left out, because they can contain a path with the name of the user
    private static string Describe(Exception? problem) =>
        problem is null ? "" : $"{problem.GetType()}\n{problem.StackTrace}\n\n{Describe(problem.InnerException)}";
}
