using System.Globalization;
using Glossover.Core.Translation;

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
    public static string BlackPicture => Polish ? "Obraz jest czarny. W grze włącz tryb okna bez ramki" : "The picture is black. Try borderless mode in the game";
    public static string NothingFound => Polish ? "Nie znaleziono tekstu do przetłumaczenia" : "No text to translate here";
    public static string Translating => Polish ? "Tłumaczenie…" : "Translating…";
    public static string Copied => Polish ? "Skopiowano" : "Copied";
    public static string CopyFailed => Polish ? "Schowek jest zajęty" : "The clipboard is busy";
    public static string Failed => Polish ? "Nie udało się przetłumaczyć" : "The translation failed";
    public static string TranslateArea => Polish ? "Przetłumacz fragment" : "Translate area";
    public static string From => Polish ? "Z" : "From";
    public static string DetectLanguage => Polish ? "Wykryj język" : "Detect";
    public static string DetectTitle => Polish ? "Wykryj język" : "Detect language";
    public static string DetectHelp => Polish ? "Alfabet łaciński i chiński" : "Latin script and Chinese";
    public static string To => Polish ? "Na" : "To";
    public static string Quit => Polish ? "Zamknij program" : "Quit";
    public static string Ready => Polish ? "Gotowe" : "Ready";
    public static string Loading => Polish ? "Wczytywanie" : "Loading";
    public static string Downloading => Polish ? "Pobieranie" : "Downloading";
    public static string Offline => Polish ? "Brak połączenia" : "No connection";
    public static string DiskFull => Polish ? "Brak miejsca na dysku" : "The disk is full";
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
    public static string Online => Polish ? "Tłumaczenie online" : "Online translation";
    public static string TranslateOnline => Polish ? "Tłumacz online" : "Translate online";
    public static string OnlineHelp => Polish ? "Dokładniejsze niż modele na tym komputerze, zwłaszcza w dialogach. Tekst z ekranu trafia do wybranej usługi. Obraz nigdy nie jest wysyłany." : "More accurate than the models on this computer, above all in dialogues. The text from the screen is sent to the chosen service. The picture is never sent.";
    public static string Connection => Polish ? "Połączenie" : "Connection";
    public static string Service => Polish ? "Usługa" : "Service";
    public static string OtherService => Polish ? "Inna" : "Other";
    public static string Address => Polish ? "Adres" : "Address";
    public static string Model => "Model";
    public static string Key => Polish ? "Klucz API" : "API key";
    public static string KeySaved => Polish ? "Zapisany" : "Saved";
    public static string GetKey => Polish ? "Skąd wziąć klucz" : "Get a key";
    public static string KeyHelp => Polish ? "Klucz jest zaszyfrowany i zostaje na tym komputerze." : "The key is encrypted and stays on this computer.";
    public static string GoogleHelp => Polish ? "W darmowym planie Google może używać tekstów do ulepszania produktów." : "In the free plan, Google may use the texts to improve its products.";
    public static string LocalHelp => Polish ? "Działa z programami, które rozumieją format OpenAI. Klucz jest potrzebny tylko, gdy usługa go wymaga." : "Works with programs that understand the format of OpenAI. A key is needed only if the service asks for one.";
    public static string Usage => Polish ? "Zużycie" : "Usage";
    public static string ThisMonth => Polish ? "W tym miesiącu" : "This month";
    public static string MonthlyLimit => Polish ? "Limit miesięczny" : "Monthly limit";
    public static string NoLimit => Polish ? "Bez limitu" : "No limit";
    public static string LimitHelp => Polish ? "Milion tokenów wystarcza na kilka tysięcy napisów. Po przekroczeniu limitu tłumaczą modele na tym komputerze." : "A million tokens is enough for a few thousand subtitles. Over the limit, the models on this computer translate.";
    public static string Checking => Polish ? "Sprawdzanie…" : "Checking…";
    public static string EnterAddress => Polish ? "Wpisz adres, który zaczyna się od https (http tylko na tym komputerze)" : "Enter an address that starts with https (http only on this computer)";
    public static string EnterModel => Polish ? "Wpisz nazwę modelu" : "Enter the name of the model";
    public static string EnterKey => Polish ? "Wklej klucz" : "Paste the key";
    public static string Remember => Polish ? "Zapamiętaj" : "Remember";
    public static string Remembered => Polish ? "Zapamiętano" : "Remembered";
    public static string Apps => Polish ? "Zapamiętane programy" : "Remembered apps";
    public static string AppsHelp => Polish ? "Tłumaczenie na żywo włącza się w nich samo." : "Live translation starts in them by itself.";
    public static string Remove => Polish ? "Usuń" : "Remove";
    public static string Autostart => Polish ? "Uruchamiaj razem z Windows" : "Start with Windows";

    public static string AutoUpdate => Polish ? "Automatyczne aktualizacje" : "Automatic updates";
    public static string AutoUpdateHelp => Polish ? "Raz dziennie sprawdza na GitHubie, czy jest nowa wersja." : "Checks GitHub for a new version once a day.";

    public static string Tutorial => Polish ? "Samouczek" : "Tutorial";
    public static string Help => Polish ? "Pomoc" : "Help";
    public static string HelpInGuide => Polish ? "Częste problemy i ich zgłaszanie." : "Common problems and how to report them.";
    public static string Guide => Polish ? "Instrukcja" : "Guide";
    public static string Back => Polish ? "Wstecz" : "Back";
    public static string Next => Polish ? "Dalej" : "Next";
    public static string Finish => Polish ? "Gotowe" : "Done";
    public static string Skip => Polish ? "Pomiń" : "Skip";
    public static string Or => Polish ? "lub" : "or";
    public static string Try => Polish ? "Wypróbuj" : "Try it";
    public static string TryAgain => Polish ? "Jeszcze raz" : "Try again";
    public static string Welcome => Polish ? "Witaj w Glossoverze" : "Welcome to Glossover";
    public static string WelcomeHelp => Polish ? "Tłumaczy tekst prosto na ekranie: w grach, filmach i programach.\nZ jakiego języka i na jaki ma tłumaczyć?" : "It translates text right on the screen: in games, films and apps.\nWhich language do you see, and which one do you want to read?";
    public static string ReadyOffline => Polish ? "Gotowe. Działa też bez internetu." : "Ready. It works offline too.";
    public static string AreaTitle => Polish ? "Zaznacz, co chcesz przeczytać" : "Mark what you want to read";
    public static string AreaLesson(bool hasShortcut) => Polish
        ? $"{(hasShortcut ? "Naciśnij skrót" : "Kliknij przycisk")} i przeciągnij myszą po liście na obrazku."
        : $"{(hasShortcut ? "Press the shortcut" : "Click the button")} and drag over the letter in the picture.";
    public static string AreaTip => Polish ? "Esc zamyka tłumaczenie." : "Esc closes the translation.";
    public static string AreaDone => Polish ? "Udało się! Tak samo przetłumaczysz tekst w każdym programie." : "Well done! It works the same way in every app.";
    public static string AreaDoneTip => Polish ? "Kliknij okno, żeby przetłumaczyć je całe. Kliknij tłumaczenie, żeby je poprawić." : "Click a window to translate all of it. Click a translation to correct it.";
    public static string LiveLesson(bool hasShortcut) => Polish
        ? $"{(hasShortcut ? "Naciśnij skrót" : "Kliknij przycisk")} i przeciągnij po napisach na dole obrazka. Tłumaczenie będzie zmieniać się razem z nimi."
        : $"{(hasShortcut ? "Press the shortcut" : "Click the button")} and drag over the subtitles at the bottom of the picture. The translation will change together with them.";
    public static string OwnTextLesson(bool hasShortcut) => Polish
        ? $"{(hasShortcut ? "Naciśnij skrót" : "Kliknij przycisk")} i przeciągnij myszą po tekście w innym oknie."
        : $"{(hasShortcut ? "Press the shortcut" : "Click the button")} and drag over a text in another window.";
    public static string LiveTip => Polish ? "Do filmów, dialogów i gier." : "For films, dialogues and games.";
    public static string LiveDone(string? shortcut) => shortcut is null
        ? (Polish ? "Udało się! Przycisk Zakończ na pasku wyłącza tłumaczenie." : "Well done! The Stop button on the bar ends the translation.")
        : (Polish ? $"Udało się! Naciśnij {shortcut} jeszcze raz, żeby zakończyć." : $"Well done! Press {shortcut} again to stop.");
    public static string LiveDoneTip => Polish ? "Gra musi działać w oknie lub w trybie bez ramki." : "A game has to run in a window or in borderless mode.";
    public static string ReplyTitle => Polish ? "Odpisz w obcym języku" : "Answer in another language";
    public static string ReplyLesson(bool hasShortcut) => Polish
        ? $"{(hasShortcut ? "Naciśnij skrót" : "Kliknij przycisk")}, napisz odpowiedź po swojemu i naciśnij Enter. Potem wklej tłumaczenie w pole czatu."
        : $"{(hasShortcut ? "Press the shortcut" : "Click the button")}, write in your own language and press Enter. Then paste the translation into the chat box.";
    public static string ReplyTip => Polish ? "Ctrl+V wkleja." : "Ctrl+V pastes.";
    public static string ReplyDone => Polish ? "Udało się! Tak samo odpiszesz w grze i na czacie." : "Well done! You can answer in a game or a chat in the same way.";
    public static string PasteAnswer => Polish ? "Wklej tutaj odpowiedź (Ctrl+V)" : "Paste the answer here (Ctrl+V)";
    public static string AllSet => Polish ? "Wszystko gotowe" : "You are all set";
    public static string AllSetHelp => Polish ? "Glossover czeka obok zegara. Kliknij jego ikonę, żeby zmienić języki, otworzyć słownik, historię albo ustawienia." : "Glossover waits next to the clock. Click its icon to change the languages or open the glossary, history and settings.";
    public static string TrayIconHelp => Polish ? "Nie widać ikony? Kliknij strzałkę obok zegara." : "No icon? Click the arrow next to the clock.";
    public static string AreaShort => Polish ? "Fragment" : "Area";
    public static string ReplyShort => Polish ? "Odpowiedź" : "Reply";
    public static string FullGuide => Polish ? "Cały poradnik" : "Full guide";
    public static string HelpAddress => Polish ? "https://mortrop.github.io/glossover/pl/reference/troubleshooting/" : "https://mortrop.github.io/glossover/reference/troubleshooting/";
    public static string GuideAddress => Polish ? "https://mortrop.github.io/glossover/pl/start/first-steps/" : "https://mortrop.github.io/glossover/start/first-steps/";

    /// <summary>A short status, when the service does not work and texts are translated offline.</summary>
    public static string WorksOffline(OnlineProblem problem) => $"Offline: {Explain(problem)}";

    public static string Explain(OnlineProblem problem) => problem switch
    {
        OnlineProblem.Unreachable => Polish ? "brak odpowiedzi" : "no answer",
        OnlineProblem.KeyRejected => Polish ? "zły klucz" : "wrong key",
        OnlineProblem.LimitReached => Polish ? "limit usługi" : "service limit",
        OnlineProblem.OwnLimitReached => Polish ? "limit miesięczny" : "monthly limit",
        OnlineProblem.WrongModel => Polish ? "zły model" : "wrong model",
        _ => Polish ? "zła odpowiedź" : "wrong answer",
    };

    public static string OnlineWorks(string text, string translation) => Polish ? $"Działa: {text} → {translation}" : $"It works: {text} → {translation}";

    public static string OnlineFails(OnlineProblem problem) => Polish ? $"Nie działa: {Explain(problem)}" : $"It does not work: {Explain(problem)}";

    public static string PracticeOnOwnText(string language) => Polish ? $"Otwórz obok coś, co chcesz przeczytać.\nJęzyk: {language}" : $"Open something you want to read next to this window.\nLanguage: {language}";

    public static string Tokens(long count) => Polish ? $"{count:N0} tokenów" : $"{count:N0} tokens";

    public static string RememberHelp(string app) => Polish ? $"Włączaj samo w programie {app}" : $"Start by itself in {app}";

    public static string Imported(int count) => Polish ? $"Wpisy z pliku: {count}" : $"Entries in the file: {count}";

    public static string InstallUpdate(string version) => Polish ? $"Zainstaluj wersję {version}" : $"Install version {version}";

    public static string ShortcutTaken(string shortcut) => Polish ? $"Zajęty skrót {shortcut}" : $"{shortcut} is in use";
}
