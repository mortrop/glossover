using System.Globalization;
using System.Text.Json.Serialization;
using Glossover.Core.Input;
using Glossover.Core.Overlay;
using Glossover.Engines.Translation;

namespace Glossover.Services;

/// <summary>What the user chose, kept in a JSON file.</summary>
public sealed record Settings
{
    private const double MaxTextSize = 2;

    public static readonly string DefaultFolder = FolderFor(AppContext.BaseDirectory);

    private static readonly string DefaultPath = Path.Combine(DefaultFolder, "settings.json");
    public static readonly string DefaultModelsFolder = Path.Combine(DefaultFolder, "models");

    public string From { get; init; } = "en";

    public string To { get; init; } = SystemLanguage();

    /// <summary>Language of the interface, for example "pl". Null means the one of Windows.</summary>
    public string? InterfaceLanguage { get; init; }

    public Shortcut? AreaShortcut { get; init; } = new(HotkeyModifiers.Alt, HotkeyKey.Q);

    /// <summary>Translates the last area once more, for example the next page of a dialogue.</summary>
    public Shortcut? AgainShortcut { get; init; } = new(HotkeyModifiers.Alt | HotkeyModifiers.Shift, HotkeyKey.Q);

    public Shortcut? LiveShortcut { get; init; } = new(HotkeyModifiers.Alt, HotkeyKey.W);

    /// <summary>Switches between the live translation and the original, or shows the original while it is held.</summary>
    public Shortcut? OriginalShortcut { get; init; } = new(HotkeyModifiers.Alt | HotkeyModifiers.Shift, HotkeyKey.W);

    public Shortcut? ReplyShortcut { get; init; } = new(HotkeyModifiers.Alt, HotkeyKey.E);

    /// <summary>What to do when both sticks on a controller are pressed.</summary>
    public GamepadAction GamepadAction { get; init; }

    /// <summary>Use the larger text recognition model.</summary>
    public bool IsAccurate { get; init; }

    /// <summary>Size of translations compared with the original letters.</summary>
    public double TextSize { get; init; } = 1;

    public LookColors Colors { get; init; }

    /// <summary>Show live translations in a separate window and not over the text.</summary>
    public bool IsLiveInWindow { get; init; }

    /// <summary>Where the user has left that window.</summary>
    public WindowPlace? LiveWindow { get; init; }

    /// <summary>Look for new versions on GitHub.</summary>
    public bool ChecksForUpdates { get; init; } = true;

    /// <summary>The tutorial is shown at the first start.</summary>
    public bool HasSeenTutorial { get; init; }

    /// <summary>
    /// Null means the default folder. Its path is not saved, because a copy from the ZIP file can be moved.
    /// </summary>
    public string? ModelsFolder { get; init; }

    [JsonIgnore]
    public TextLook Look => new(Math.Clamp(TextSize, 1, MaxTextSize), Colors);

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

    /// <summary>
    /// Where a copy of the app keeps its files. The one from the ZIP file has them next to itself,
    /// outside the folder that updates replace.
    /// </summary>
    public static string FolderFor(string appFolder)
    {
        var parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(appFolder));
        if (parent is not null && File.Exists(Path.Combine(parent, ".portable")))
        {
            try
            {
                return Directory.CreateDirectory(Path.Combine(parent, "Data")).FullName;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Unpacked to a place where only an administrator can write
            }
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Glossover");
    }

    private static string SystemLanguage()
    {
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return language != "en" && TranslationCatalog.Default.TargetLanguages.Contains(language) ? language : "es";
    }
}
