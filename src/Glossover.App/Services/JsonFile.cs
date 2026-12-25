using System.Text.Json;

namespace Glossover.App.Services;

/// <summary>Keeps an object in a readable file.</summary>
internal static class JsonFile
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Returns null when the file is missing or damaged.</summary>
    public static T? Load<T>(string path)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Does nothing when the file cannot be written. The app then uses the value until it is closed.</summary>
    public static void Save<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            // Never leaves a half-written file, even if the computer is turned off now
            File.WriteAllText(path + ".new", JsonSerializer.Serialize(value, Options));
            File.Move(path + ".new", path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
