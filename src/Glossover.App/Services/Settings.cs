using System.Globalization;
using System.Text.Json;
using System.Windows.Input;
using Glossover.Engines.Translation;
using Glossover.Windows;

namespace Glossover.App.Services;

/// <summary>What the user chose, kept in a JSON file.</summary>
public sealed record Settings
{
    private static readonly string DefaultFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glossover");

    private static readonly string DefaultPath = Path.Combine(DefaultFolder, "settings.json");
    private static readonly string DefaultModelsFolder = Path.Combine(DefaultFolder, "models");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string From { get; init; } = "en";

    public string To { get; init; } = SystemLanguage();

    /// <summary>Language of the interface: "en", "pl", or null for the one of Windows.</summary>
    public string? InterfaceLanguage { get; init; }

    public Shortcut? AreaShortcut { get; init; } = new(HotkeyModifiers.Alt, Key.Q);

    public Shortcut? LiveShortcut { get; init; } = new(HotkeyModifiers.Alt, Key.W);

    /// <summary>Use the larger text recognition model.</summary>
    public bool IsAccurate { get; init; }

    /// <summary>Look for new versions on GitHub.</summary>
    public bool ChecksForUpdates { get; init; } = true;

    public string ModelsFolder { get; init; } = DefaultModelsFolder;

    public static Settings Load(string? path = null)
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path ?? DefaultPath)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Settings();
        }
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Never leaves a half-written file, even if the computer is turned off now
        File.WriteAllText(path + ".new", JsonSerializer.Serialize(this, Json));
        File.Move(path + ".new", path, overwrite: true);
    }

    /// <summary>Deletes models that the app has downloaded to its own folder.</summary>
    public static void DeleteDownloadedModels()
    {
        try
        {
            Directory.Delete(DefaultModelsFolder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string SystemLanguage()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return language != "en" && TranslationCatalog.Default.TargetLanguages.Contains(language) ? language : "es";
    }
}
