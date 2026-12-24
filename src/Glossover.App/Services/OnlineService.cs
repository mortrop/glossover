namespace Glossover.App.Services;

/// <summary>A place where texts can be translated online.</summary>
/// <param name="Name">Name to show to the user. It also identifies the service in the settings.</param>
/// <param name="Address">Where it is, or a suggestion if the user can change it.</param>
/// <param name="Model">A cheap and fast model, or an empty text when the user has to choose one.</param>
/// <param name="KeyPage">Where to get a key. Without it the address can be changed and the key is optional.</param>
public sealed record OnlineService(string Name, string Address, string Model, Uri? KeyPage)
{
    public const string Google = "Google Gemini";

    public static IReadOnlyList<OnlineService> All { get; } =
    [
        new("OpenAI", "https://api.openai.com/v1", "gpt-6-luna", new("https://platform.openai.com/api-keys")),
        new(Google, "https://generativelanguage.googleapis.com/v1beta/openai", "gemini-3.5-flash-lite", new("https://aistudio.google.com/apikey")),
        new("OpenRouter", "https://openrouter.ai/api/v1", "", new("https://openrouter.ai/keys")),
        new("Ollama", "http://localhost:11434/v1", "", null),
        new("Other", "https://", "", null),
    ];

    public bool HasFixedAddress => KeyPage is not null;

    public static OnlineService Find(string name) => All.FirstOrDefault(service => service.Name == name, All[0]);
}
