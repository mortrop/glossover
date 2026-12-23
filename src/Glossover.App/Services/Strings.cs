using System.Globalization;

namespace Glossover.App.Services;

/// <summary>Texts of the interface, in English and Polish.</summary>
public static class Strings
{
    private static bool Polish { get; set; } = IsPolish(null);

    /// <summary>Changes the language of windows opened from now on. Null means the one of Windows.</summary>
    public static void Use(string? language) => Polish = IsPolish(language);

    private static bool IsPolish(string? language) =>
        (language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) == "pl";

    public static string SelectHint => Polish ? "Przeciągnij po tekście lub kliknij okno" : "Drag over the text or click a window";
    public static string LiveHint => Polish ? "Na żywo: przeciągnij po tekście lub kliknij okno" : "Live: drag over the text or click a window";
    public static string FullScreen => Polish ? "Cały ekran" : "Full screen";
    public static string Cancel => Polish ? "Anuluj" : "Cancel";
    public static string Live => Polish ? "Na żywo" : "Live";
    public static string Original => Polish ? "Oryginał" : "Original";
    public static string Translation => Polish ? "Tłumaczenie" : "Translation";
    public static string Stop => Polish ? "Zakończ" : "Stop";
    public static string KeepTranslating => Polish ? "Tłumacz to miejsce na żywo" : "Keep translating this place";
    public static string TranslateLive => Polish ? "Tłumacz na żywo" : "Translate live";
    public static string StopLive => Polish ? "Zakończ tłumaczenie na żywo" : "Stop live translation";
    public static string Copy => Polish ? "Kopiuj" : "Copy";
    public static string ShowOriginal => Polish ? "Przytrzymaj, aby zobaczyć oryginał (Spacja)" : "Hold to see the original (Space)";
    public static string Close => Polish ? "Zamknij" : "Close";
    public static string NothingFound => Polish ? "Nie znaleziono tekstu do przetłumaczenia" : "No text to translate here";
    public static string Translating => Polish ? "Tłumaczenie…" : "Translating…";
    public static string Copied => Polish ? "Skopiowano" : "Copied";
    public static string CopyFailed => Polish ? "Schowek jest zajęty" : "The clipboard is busy";
    public static string Failed => Polish ? "Nie udało się przetłumaczyć" : "The translation failed";
    public static string TranslateArea => Polish ? "Przetłumacz fragment" : "Translate area";
    public static string From => Polish ? "Z" : "From";
    public static string To => Polish ? "Na" : "To";
    public static string Quit => Polish ? "Zamknij program" : "Quit";
    public static string Ready => Polish ? "Gotowe" : "Ready";
    public static string Loading => Polish ? "Wczytywanie" : "Loading";
    public static string Downloading => Polish ? "Pobieranie" : "Downloading";
    public static string Offline => Polish ? "Brak połączenia" : "No connection";
    public static string NotSupported => Polish ? "Nieobsługiwana para" : "Unsupported pair";
    public static string Settings => Polish ? "Ustawienia" : "Settings";
    public static string Shortcuts => Polish ? "Skróty klawiszowe" : "Shortcuts";
    public static string PressKeys => Polish ? "Naciśnij skrót…" : "Press the keys…";
    public static string NoShortcut => Polish ? "Brak" : "None";
    public static string ShortcutHelp => Polish ? "Kliknij skrót, żeby go zmienić. Delete usuwa, Esc anuluje." : "Click a shortcut to change it. Delete removes it, Esc cancels.";
    public static string NeedsModifier => Polish ? "Dodaj Alt, Ctrl lub Win, inaczej klawisz przestanie działać przy pisaniu." : "Add Alt, Ctrl or Win, or the key will stop working for typing.";
    public static string TypesLetters => Polish ? "Ctrl+Alt to to samo co prawy Alt, którym pisze się np. „ą”. Wybierz inny skrót." : "Ctrl+Alt is the same as the right Alt, which types letters in many languages. Choose another one.";
    public static string Reserved => Polish ? "Ten skrót jest potrzebny systemowi Windows." : "Windows needs this shortcut.";
    public static string UsedTwice => Polish ? "Ten skrót ma już inna funkcja Glossovera." : "Glossover already uses this shortcut for something else.";
    public static string Taken => Polish ? "Ten skrót jest zajęty przez inny program." : "Another program already uses this shortcut.";
    public static string Reading => Polish ? "Odczyt tekstu" : "Text recognition";
    public static string Accurate => Polish ? "Dokładniejszy odczyt" : "More accurate";
    public static string AccurateHelp => Polish ? "Lepszy do ozdobnych czcionek, ale około 3 razy wolniejszy. Pobierze 21 MB. Działa dla alfabetu łacińskiego i chińskiego." : "Better for decorative fonts, but about 3 times slower. Downloads 21 MB. Works for Latin script and Chinese.";
    public static string General => Polish ? "Ogólne" : "General";
    public static string InterfaceLanguage => Polish ? "Język aplikacji" : "App language";
    public static string SameAsWindows => Polish ? "Jak w Windows" : "Same as Windows";
    public static string Glossary => Polish ? "Słownik" : "Glossary";
    public static string GlossaryHelp => Polish ? "Nazwy i słowa, które mają być zawsze tłumaczone po Twojemu. Kliknij wpis, żeby go poprawić." : "Names and words that should always be translated your way. Click an entry to change it.";
    public static string NoTerms => Polish ? "Nie ma jeszcze żadnych wpisów" : "No entries yet";
    public static string Save => Polish ? "Zapisz" : "Save";
    public static string AddedToGlossary => Polish ? "Dodano do słownika" : "Added to the glossary";
    public static string Add => Polish ? "Dodaj" : "Add";
    public static string Import => Polish ? "Importuj" : "Import";
    public static string Export => Polish ? "Eksportuj" : "Export";
    public static string FileFailed => Polish ? "Nie udało się otworzyć lub zapisać pliku" : "The file could not be opened or saved";
    public static string History => Polish ? "Historia" : "History";
    public static string HistoryHelp => Polish ? "Znika po zamknięciu programu. Nic nie trafia na dysk." : "Gone when you quit the app. Nothing is saved to disk.";
    public static string NoHistory => Polish ? "Tu pojawią się Twoje tłumaczenia" : "Your translations will appear here";
    public static string NotFound => Polish ? "Nic nie znaleziono" : "Nothing found";
    public static string Search => Polish ? "Szukaj" : "Search";
    public static string Clear => Polish ? "Wyczyść" : "Clear";
    public static string Reply => Polish ? "Napisz odpowiedź" : "Write a reply";
    public static string ReplyHint => Polish ? "Napisz coś po swojemu" : "Write in your own language";
    public static string CopyAndClose => Polish ? "Kopiuj (Enter)" : "Copy (Enter)";
    public static string Remember => Polish ? "Zapamiętaj" : "Remember";
    public static string Remembered => Polish ? "Zapamiętano" : "Remembered";
    public static string Apps => Polish ? "Zapamiętane programy" : "Remembered apps";
    public static string AppsHelp => Polish ? "Tłumaczenie na żywo włącza się w nich samo." : "Live translation starts in them by itself.";
    public static string Remove => Polish ? "Usuń" : "Remove";
    public static string Autostart => Polish ? "Uruchamiaj razem z Windows" : "Start with Windows";

    public static string AutoUpdate => Polish ? "Automatyczne aktualizacje" : "Automatic updates";
    public static string AutoUpdateHelp => Polish ? "Raz dziennie sprawdza na GitHubie, czy jest nowa wersja." : "Checks GitHub for a new version once a day.";

    public static string RememberHelp(string app) => Polish ? $"Włączaj samo w programie {app}" : $"Start by itself in {app}";

    public static string Imported(int count) => Polish ? $"Wpisy z pliku: {count}" : $"Entries in the file: {count}";

    public static string InstallUpdate(string version) => Polish ? $"Zainstaluj wersję {version}" : $"Install version {version}";

    public static string ShortcutTaken(string shortcut) => Polish ? $"Zajęty skrót {shortcut}" : $"{shortcut} is in use";
}
