using System.Globalization;

namespace Glossover.App.Services;

/// <summary>Texts of the interface, in English and Polish.</summary>
public static class Strings
{
    private static readonly bool Polish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl";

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
    public static string HotkeyTaken => Polish ? "Zajęty skrót Alt+Q lub Alt+W" : "Alt+Q or Alt+W is in use";
}
