using System.Globalization;

namespace Glossover.App.Services;

/// <summary>Texts of the interface, in English and Polish.</summary>
public static class Strings
{
    private static readonly bool Polish = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pl";

    public static string SelectHint => Polish ? "Zaznacz tekst do przetłumaczenia" : "Select the text to translate";
    public static string Copy => Polish ? "Kopiuj tłumaczenie (Ctrl+C)" : "Copy translation (Ctrl+C)";
    public static string ShowOriginal => Polish ? "Przytrzymaj, aby zobaczyć oryginał (Spacja)" : "Hold to see the original (Space)";
    public static string Close => Polish ? "Zamknij (Esc)" : "Close (Esc)";
    public static string NothingFound => Polish ? "Nie znaleziono tekstu do przetłumaczenia" : "No text to translate here";
    public static string Translating => Polish ? "Tłumaczenie…" : "Translating…";
    public static string Copied => Polish ? "Skopiowano" : "Copied";
    public static string CopyFailed => Polish ? "Schowek jest zajęty" : "The clipboard is busy";
    public static string Failed => Polish ? "Nie udało się przetłumaczyć" : "The translation failed";
    public static string TranslateArea => Polish ? "Przetłumacz fragment" : "Translate area";
    public static string From => Polish ? "Z" : "From";
    public static string To => Polish ? "Na" : "To";
    public static string Quit => Polish ? "Zakończ" : "Quit";
    public static string Ready => Polish ? "Gotowe" : "Ready";
    public static string Loading => Polish ? "Wczytywanie" : "Loading";
    public static string Downloading => Polish ? "Pobieranie" : "Downloading";
    public static string Offline => Polish ? "Brak połączenia" : "No connection";
    public static string NotSupported => Polish ? "Nieobsługiwana para" : "Unsupported pair";
    public static string HotkeyTaken => Polish ? "Skrót Alt+Q jest zajęty" : "Alt+Q is already in use";
}
