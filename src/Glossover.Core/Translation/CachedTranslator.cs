namespace Glossover.Core.Translation;

/// <summary>
/// Looks for a translation in the phrase book and among earlier results before it asks
/// the engine. Remembers the most recently used texts in memory only.
/// </summary>
public sealed class CachedTranslator(ITranslator engine, PhraseBook phrases, int capacity = 5000) : ITranslator
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, LinkedListNode<(string Text, string Translation)>> _cache = [];
    private readonly LinkedList<(string Text, string Translation)> _recent = new();

    public int BatchSize => engine.BatchSize;

    public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var found = new Dictionary<string, string>();
            foreach (var text in texts.Distinct())
            {
                if ((FindInCache(text) ?? FindPhrase(text)) is { } translation) found[text] = translation;
            }

            var missing = texts.Distinct().Where(text => !found.ContainsKey(text)).ToList();
            if (missing.Count > 0)
            {
                var translations = engine.Translate(missing.ConvertAll(PrepareCase), cancellationToken);
                for (var i = 0; i < missing.Count; i++)
                {
                    found[missing[i]] = RestoreCase(missing[i], translations[i]);
                    Remember(missing[i], found[missing[i]]);
                }
            }

            return [.. texts.Select(text => found[text])];
        }
    }

    public void Dispose() => engine.Dispose();

    private string? FindPhrase(string text) =>
        phrases.Find(text) is { } translation ? RestoreCase(text, translation) : null;

    private string? FindInCache(string text)
    {
        if (!_cache.TryGetValue(text, out var node)) return null;
        _recent.Remove(node);
        _recent.AddFirst(node);
        return node.Value.Translation;
    }

    private void Remember(string text, string translation)
    {
        _cache[text] = _recent.AddFirst((text, translation));
        if (_cache.Count <= capacity) return;
        _cache.Remove(_recent.Last!.Value.Text);
        _recent.RemoveLast();
    }

    // Models trained on normal sentences handle capitals badly, so "NEW GAME" is sent
    // as "New game". One word may be an abbreviation and stays as it is.
    internal static string PrepareCase(string text) =>
        IsUpperCase(text) && text.Contains(' ')
            ? text[..1] + text[1..].ToLowerInvariant()
            : text;

    private static string RestoreCase(string text, string translation) =>
        IsUpperCase(text) ? translation.ToUpper(System.Globalization.CultureInfo.InvariantCulture) : translation;

    private static bool IsUpperCase(string text) =>
        text.Count(char.IsUpper) > 1 && !text.Any(char.IsLower);
}
