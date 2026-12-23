using System.Globalization;
using System.Text.Json;
using Glossover.Engines.Translation;

namespace Glossover.App.Services;

/// <summary>What the user chose, kept in a JSON file.</summary>
public sealed record Settings
{
    private static readonly string DefaultFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glossover");

    private static readonly string FilePath = Path.Combine(DefaultFolder, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string From { get; init; } = "en";

    public string To { get; init; } = SystemLanguage();

    public string ModelsFolder { get; init; } = Path.Combine(DefaultFolder, "models");

    public static Settings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Settings();
        }
    }

    public void Save()
    {
        Directory.CreateDirectory(DefaultFolder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
    }

    private static string SystemLanguage()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return language != "en" && TranslationCatalog.Default.TargetLanguages.Contains(language) ? language : "es";
    }
}
