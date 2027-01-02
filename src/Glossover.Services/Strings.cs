using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Glossover.Core.Translation;

namespace Glossover.Services;

/// <summary>
/// Texts of the interface. Every language has a file in the folder Languages, with the names of
/// the members below. A text that is missing there is shown in English.
/// </summary>
public static class Strings
{
    private const string Folder = "Languages.";
    private const string Extension = ".json";

    /// <summary>Codes of the languages of the interface.</summary>
    public static IReadOnlyList<string> Languages { get; } =
    [
        .. Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(name => name.StartsWith(Folder, StringComparison.Ordinal))
            .Select(name => name[Folder.Length..^Extension.Length]),
    ];

    private static readonly Dictionary<string, string> English = Load("en");

    /// <summary>Code of the language in use.</summary>
    public static string Language { get; private set; } = Choose(CultureInfo.CurrentUICulture);

    /// <summary>Name of the desktop, on Linux.</summary>
    public static string Desktop { get; set; } = "Linux";

    private static Dictionary<string, string> _texts = Load(Language);

    /// <summary>Changes the language of windows opened from now on. Null means the one of Windows.</summary>
    public static void Use(string? language)
    {
        Language = language is not null && Languages.Contains(language) ? language : Choose(CultureInfo.CurrentUICulture);
        _texts = Load(Language);
    }

    public static string SelectHint => Get();
    public static string LiveHint => Get();
    public static string FullScreen => Get();
    public static string Cancel => Get();
    public static string Live => Get();
    public static string Original => Get();
    public static string Translation => Get();
    public static string Stop => Get();
    public static string KeepTranslating => Get();
    public static string TranslateLive => Get();
    public static string LiveOriginal => Get();
    public static string LiveOriginalHelp(string shortcut) => Format(shortcut);
    public static string StopLive => Get();
    public static string Copy => Get();
    public static string CopyHelp => Get();
    public static string Pin => Get();
    public static string PinHelp => Get();
    public static string PinnedHelp => Get();
    public static string ShowOriginal => Get();
    public static string Close => Get();
    public static string BlackPicture => Get();
    public static string NothingFound => Get();
    public static string Translating => Get();
    public static string Copied => Get();
    public static string CopyFailed => Get();
    public static string Failed => Get();
    public static string TranslateArea => Get();
    public static string TranslateAgain => Get();
    public static string From => Get();
    public static string DetectLanguage => Get();
    public static string DetectTitle => Get();
    public static string DetectHelp => Get();
    public static string To => Get();
    public static string Quit => Get();
    public static string Ready => Get();
    public static string Loading => Get();
    public static string Downloading => Get();
    public static string Offline => Get();
    public static string DiskFull => Get();
    public static string NotSupported => Get();
    public static string Settings => Get();
    public static string Shortcuts => Get();
    public static string Gamepad => Get();
    public const string GamepadChord = "L3 + R3";
    public static string GamepadHelp => Get();
    public static string GamepadOff => Get();
    public static string GamepadAgain => Get();
    public static string GamepadUnavailable => Get();
    public static string PressKeys => Get();
    public static string NoShortcut => Get();
    public static string ShortcutHelp => Get();
    public static string NeedsModifier => Get();
    public static string TypesLetters => Get();
    public static string Reserved => Get();
    public static string UsedTwice => Get();
    public static string Taken => Get();
    public static string Reading => Get();
    public static string Accurate => Get();
    public static string AccurateHelp => Get();
    public static string Look => Get();
    public static string TextSize => Get();
    public static string Colors => Get();
    public static string LikeOriginal => Get();
    public static string Larger => Get();
    public static string Largest => Get();
    public static string LightOnDark => Get();
    public static string DarkOnLight => Get();
    public static string LookHelp => Get();
    public static string General => Get();
    public static string InterfaceLanguage => Get();
    public static string SameAsWindows => Get();
    public static string Glossary => Get();
    public static string GlossaryHelp => Get();
    public static string NoTerms => Get();
    public static string Save => Get();
    public static string AddedToGlossary => Get();
    public static string ClickWord => Get();
    public static string NoMeaning => Get();
    public static string ReadAloud => Get();
    public static string TellMore => Get();
    public static string Add => Get();
    public static string Import => Get();
    public static string Export => Get();
    public static string FileFailed => Get();
    public static string ExportHelp => Get();
    public static string Exported(string file) => Format(file);
    public static string History => Get();
    public static string HistoryHelp => Get();
    public static string NoHistory => Get();
    public static string NotFound => Get();
    public static string Search => Get();
    public static string Clear => Get();
    public static string Reply => Get();
    public static string ReplyHint => Get();
    public static string CopyAndClose => Get();
    public static string Online => Get();
    public static string TranslateOnline => Get();
    public static string OnlineHelp => Get();
    public static string Connection => Get();
    public static string Service => Get();
    public static string OtherService => Get();
    public static string Address => Get();
    public static string Model => Get();
    public static string Key => Get();
    public static string KeySaved => Get();
    public static string GetKey => Get();
    public static string KeyHelp => Get();
    public static string GoogleHelp => Get();
    public static string LocalHelp => Get();
    public static string Usage => Get();
    public static string ThisMonth => Get();
    public static string MonthlyLimit => Get();
    public static string NoLimit => Get();
    public static string LimitHelp => Get();
    public static string Checking => Get();
    public static string EnterAddress => Get();
    public static string EnterModel => Get();
    public static string EnterKey => Get();
    public static string AddPlaceHelp => Get();
    public static string InWindow => Get();
    public static string InWindowHelp => Get();
    public static string OverText => Get();
    public static string OverTextHelp => Get();
    public static string Remember => Get();
    public static string Remembered => Get();
    public static string Apps => Get();
    public static string AppsHelp => Get();
    public static string Remove => Get();
    public static string Autostart => Get();

    // Only for Linux
    public static string AddShortcuts => Format(Desktop);
    public static string AddShortcutsHelp => Format(Desktop);
    public static string SameAsSystem => Get();
    public static string StartAtLogin => Get();
    public static string ShowInMenu => Get();
    public static string ReservedBySystem => Get();
    public static string LiveNeedsWindow => Get();
    public static string DesktopNotSupported => Get();

    public static string AutoUpdate => Get();
    public static string AutoUpdateHelp => Get();

    public static string Tutorial => Get();
    public static string Help => Get();
    public static string HelpInGuide => Get();
    public static string ReportProblem => Get();
    public static string ReportProblemHelp => Get();
    public static string Report => Get();
    public static string Guide => Get();
    public static string Back => Get();
    public static string Next => Get();
    public static string Finish => Get();
    public static string Skip => Get();
    public static string Or => Get();
    public static string Try => Get();
    public static string TryAgain => Get();
    public static string Welcome => Get();
    public static string WelcomeHelp => Get();
    public static string ReadyOffline => Get();
    public static string PressShortcut => Get();
    public static string ClickButton => Get();
    public static string AreaTitle => Get();
    public static string AreaLesson(bool hasShortcut) => Format(hasShortcut ? PressShortcut : ClickButton);
    public static string AreaTip => Get();
    public static string AreaDone => Get();
    public static string AreaDoneTip => Get();
    public static string LiveLesson(bool hasShortcut) => Format(hasShortcut ? PressShortcut : ClickButton);
    public static string OwnTextLesson(bool hasShortcut) => Format(hasShortcut ? PressShortcut : ClickButton);
    public static string LiveTip => Get();
    public static string LiveDone(string? shortcut) => shortcut is null ? Format(Stop, "LiveDoneByButton") : Format(shortcut);
    public static string LiveDoneTip => Get();
    public static string ReplyTitle => Get();
    public static string ReplyLesson(bool hasShortcut) => Format(hasShortcut ? PressShortcut : ClickButton);
    public static string ReplyTip => Get();
    public static string ReplyDone => Get();
    public static string PasteAnswer => Get();
    public static string AllSet => Get();
    public static string AllSetHelp => Get();
    public static string TrayIconHelp => Get();
    public static string AtHand => Get();
    public static string AtHandHelp => Get();
    public static string InPanelHelp => Get();
    public static string NoIconHelp => Get();
    public static string AreaShort => Get();
    public static string ReplyShort => Get();
    public static string FullGuide => Get();
    public static string HelpAddress => GuidePage("reference/troubleshooting/");
    public static string GuideAddress => GuidePage("start/first-steps/");

    /// <summary>A short status, when the service does not work and texts are translated offline.</summary>
    public static string WorksOffline(OnlineProblem problem) => Format(Explain(problem));
    public static string OnlineWorks(string text, string translation) => Format($"{text} → {translation}");
    public static string OnlineFails(OnlineProblem problem) => Format(Explain(problem));
    public static string PracticeOnOwnText(string language) => Format(language);
    public static string Tokens(long count) => Format(count);
    public static string RememberHelp(string app) => Format(app);
    public static string Imported(int count) => Format(count);
    public static string InstallUpdate(string version) => Format(version);
    public static string ShortcutTaken(string shortcut) => Format(shortcut);

    public static string Explain(OnlineProblem problem) => Get(key: problem switch
    {
        OnlineProblem.Unreachable => "NoAnswer",
        OnlineProblem.KeyRejected => "WrongKey",
        OnlineProblem.LimitReached => "ServiceLimit",
        OnlineProblem.OwnLimitReached => "OwnLimit",
        OnlineProblem.WrongModel => "WrongModel",
        _ => "WrongAnswer",
    });

    // The guide is written in two languages
    private static string GuidePage(string page) =>
        $"https://mortrop.github.io/glossover/{(Language == "pl" ? "pl/" : "")}{page}";

    private static string Get([CallerMemberName] string key = "") =>
        _texts.TryGetValue(key, out var text) ? text : English[key];

    private static string Format(object value, [CallerMemberName] string key = "") =>
        string.Format(CultureInfo.CurrentCulture, Get(key), value);

    /// <summary>The language of the interface that suits a user of Windows in the given one best.</summary>
    public static string Choose(CultureInfo windows)
    {
        // For example zh-TW belongs to zh-Hant
        for (var culture = windows; culture.Name.Length > 0; culture = culture.Parent)
        {
            if (Languages.Contains(culture.Name)) return culture.Name;
        }

        // Portuguese from Portugal is closer to the one from Brazil than to English
        return Languages.FirstOrDefault(code => code.Split('-')[0] == windows.TwoLetterISOLanguageName, "en");
    }

    private static Dictionary<string, string> Load(string language)
    {
        using var file = Assembly.GetExecutingAssembly().GetManifestResourceStream($"{Folder}{language}{Extension}")!;
        return JsonSerializer.Deserialize<Dictionary<string, string>>(file)!;
    }
}
