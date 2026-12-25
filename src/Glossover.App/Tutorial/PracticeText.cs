using Glossover.App.Services;

namespace Glossover.App.Tutorial;

/// <summary>Something to translate in the tutorial, in the language that the user wants to read.</summary>
/// <param name="Title">Title of a letter.</param>
/// <param name="Letter">The letter, a few sentences long.</param>
/// <param name="Subtitles">Lines of a film, shown one after another.</param>
/// <param name="Question">A message to answer.</param>
public sealed record PracticeText(string Title, string Letter, IReadOnlyList<string> Subtitles, string Question)
{
    private static readonly Dictionary<string, PracticeText> Texts = new()
    {
        ["en"] = new(
            "A letter from the north",
            "The guard at the gate will not let you pass without a letter from the captain. Find him in the harbour before sunset.",
            ["I told you not to follow me.", "It is too late to go back.", "Now we are both in danger."],
            "Hi! Where should we meet?"),
        ["de"] = new(
            "Ein Brief aus dem Norden",
            "Die Wache am Tor lässt dich ohne einen Brief des Kapitäns nicht durch. Finde ihn vor Sonnenuntergang im Hafen.",
            ["Ich habe dir gesagt, du sollst mir nicht folgen.", "Es ist zu spät, um umzukehren.", "Jetzt sind wir beide in Gefahr."],
            "Hallo! Wo sollen wir uns treffen?"),
        ["es"] = new(
            "Una carta del norte",
            "El guardia de la puerta no te dejará pasar sin una carta del capitán. Búscalo en el puerto antes del atardecer.",
            ["Te dije que no me siguieras.", "Es demasiado tarde para volver.", "Ahora los dos estamos en peligro."],
            "¡Hola! ¿Dónde nos vemos?"),
        ["fr"] = new(
            "Une lettre du nord",
            "Le garde à la porte ne te laissera pas passer sans une lettre du capitaine. Trouve-le au port avant le coucher du soleil.",
            ["Je t'ai dit de ne pas me suivre.", "Il est trop tard pour revenir en arrière.", "Maintenant, nous sommes tous les deux en danger."],
            "Salut ! Où est-ce qu'on se retrouve ?"),
        ["it"] = new(
            "Una lettera dal nord",
            "La guardia al cancello non ti farà passare senza una lettera del capitano. Trovalo al porto prima del tramonto.",
            ["Ti avevo detto di non seguirmi.", "È troppo tardi per tornare indietro.", "Ora siamo entrambi in pericolo."],
            "Ciao! Dove ci incontriamo?"),
        ["pl"] = new(
            "List z północy",
            "Strażnik przy bramie nie przepuści cię bez listu od kapitana. Znajdź go w porcie przed zachodem słońca.",
            ["Mówiłem, żebyś za mną nie szedł.", "Jest za późno, żeby wracać.", "Teraz oboje jesteśmy w niebezpieczeństwie."],
            "Cześć! Gdzie się spotkamy?"),
        ["pt"] = new(
            "Uma carta do norte",
            "O guarda do portão não deixa você passar sem uma carta do capitão. Encontre-o no porto antes do pôr do sol.",
            ["Eu disse para você não me seguir.", "É tarde demais para voltar.", "Agora nós dois estamos em perigo."],
            "Oi! Onde vamos nos encontrar?"),
        ["nl"] = new(
            "Een brief uit het noorden",
            "De wachter bij de poort laat je niet door zonder een brief van de kapitein. Zoek hem voor zonsondergang in de haven.",
            ["Ik zei dat je me niet moest volgen.", "Het is te laat om terug te gaan.", "Nu zijn we allebei in gevaar."],
            "Hoi! Waar spreken we af?"),
        ["cs"] = new(
            "Dopis ze severu",
            "Stráž u brány tě nepustí bez dopisu od kapitána. Najdi ho v přístavu před západem slunce.",
            ["Říkal jsem ti, abys za mnou nechodil.", "Na návrat už je pozdě.", "Teď jsme oba v nebezpečí."],
            "Ahoj! Kde se sejdeme?"),
        ["uk"] = new(
            "Лист із півночі",
            "Вартовий біля воріт не впустить тебе без листа від капітана. Знайди його в порту до заходу сонця.",
            ["Я ж казав тобі не йти за мною.", "Вже пізно повертатися.", "Тепер ми обоє в небезпеці."],
            "Привіт! Де зустрінемося?"),
        ["ru"] = new(
            "Письмо с севера",
            "Стражник у ворот не пустит тебя без письма от капитана. Найди его в порту до заката.",
            ["Я же сказал тебе не идти за мной.", "Уже поздно возвращаться.", "Теперь мы оба в опасности."],
            "Привет! Где встретимся?"),
        ["ja"] = new(
            "北からの手紙",
            "門の番人は、船長の手紙がなければ通してくれません。日が沈む前に港で船長を探してください。",
            ["ついて来るなと言ったはずだ。", "もう戻るには遅すぎる。", "これで二人とも危険だ。"],
            "こんにちは！どこで会いましょうか？"),
        ["ko"] = new(
            "북쪽에서 온 편지",
            "문지기는 선장의 편지가 없으면 들여보내 주지 않습니다. 해가 지기 전에 항구에서 선장을 찾으세요.",
            ["따라오지 말라고 했잖아.", "돌아가기에는 너무 늦었어.", "이제 우리 둘 다 위험해."],
            "안녕하세요! 어디에서 만날까요?"),
        ["zh"] = new(
            "来自北方的信",
            "没有船长的信，守卫不会让你进城。请在日落之前到港口找到他。",
            ["我告诉过你不要跟着我。", "现在回去已经太晚了。", "现在我们两个都有危险。"],
            "你好！我们在哪里见面？"),
    };

    public static IEnumerable<string> Languages => Texts.Keys;

    /// <summary>Returns null when there is no text in this language.</summary>
    public static PracticeText? Find(string from, string to)
    {
        // A recognised language must be a foreign one
        if (from == TranslationService.Detect) from = to == "en" ? "es" : "en";
        return Texts.GetValueOrDefault(from);
    }
}
