using System.Globalization;
using System.Windows.Input;
using Glossover.Engines.Translation;
using Glossover.Windows;

namespace Glossover.App.Services;

/// <summary>What the user chose, kept in a JSON file.</summary>
public sealed record Settings
{
    internal static readonly string DefaultFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glossover");

    private static readonly string DefaultPath = Path.Combine(DefaultFolder, "settings.json");
    private static readonly string DefaultModelsFolder = Path.Combine(DefaultFolder, "models");

    public string From { get; init; } = "en";

    public string To { get; init; } = SystemLanguage();

    /// <summary>Language of the interface, for example "pl". Null means the one of Windows.</summary>
    public string? InterfaceLanguage { get; init; }

    public Shortcut? AreaShortcut { get; init; } = new(HotkeyModifiers.Alt, Key.Q);

    public Shortcut? LiveShortcut { get; init; } = new(HotkeyModifiers.Alt, Key.W);

    public Shortcut? ReplyShortcut { get; init; } = new(HotkeyModifiers.Alt, Key.E);

    /// <summary>Use the larger text recognition model.</summary>
    public bool IsAccurate { get; init; }

    /// <summary>Look for new versions on GitHub.</summary>
    public bool ChecksForUpdates { get; init; } = true;

    /// <summary>The tutorial is shown at the first start.</summary>
    public bool HasSeenTutorial { get; init; }

    public string ModelsFolder { get; init; } = DefaultModelsFolder;

    public static Settings Load(string? path = null) => JsonFile.Load<Settings>(path ?? DefaultPath) ?? new Settings();

    public void Save(string? path = null) => JsonFile.Save(path ?? DefaultPath, this);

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
