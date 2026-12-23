using System.Reflection;

namespace Glossover.Core.Translation;

/// <summary>
/// Fixed translations of common buttons and menu entries. Without a sentence around
/// them, words like "Back" or "Fire" are too ambiguous for a translation model.
/// </summary>
public sealed class PhraseBook
{
    private readonly Dictionary<string, string> _phrases = new(StringComparer.OrdinalIgnoreCase);

    public PhraseBook(IEnumerable<KeyValuePair<string, string>> phrases)
    {
        foreach (var (source, target) in phrases) _phrases[source] = target;
    }

    /// <summary>Loads the built-in phrases. A language pair without any gives an empty book.</summary>
    public static PhraseBook Load(string from, string to)
    {
        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream($"Phrases.{from}-{to}.txt");
        if (stream is null) return new PhraseBook([]);

        using var reader = new StreamReader(stream);
        return new PhraseBook(reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split('=', 2, StringSplitOptions.TrimEntries))
            .Select(parts => KeyValuePair.Create(parts[0], parts[1])));
    }

    /// <summary>Adds the user's terms. They are more important than the built-in phrases.</summary>
    public PhraseBook With(Glossary glossary) => new(
        _phrases.Concat(glossary.Terms.Select(term => KeyValuePair.Create(term.Source, term.Target))));

    public string? Find(string text)
    {
        var phrase = text.Trim();
        var label = phrase.TrimEnd('.', ':', '…', '!');
        if (_phrases.TryGetValue(phrase, out var exact)) return exact;
        return _phrases.TryGetValue(label, out var found) ? found + phrase[label.Length..] : null;
    }
}
