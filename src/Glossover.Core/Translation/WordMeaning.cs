namespace Glossover.Core.Translation;

/// <summary>What a word means.</summary>
/// <param name="InText">What it has become in the translation of its text.</param>
/// <param name="Place">Where that is in the translation, or -1 when it is not in one piece.</param>
/// <param name="Alone">What it means without the text around it, if that is something else.</param>
public sealed record WordMeaning(string? InText, int Place, string? Alone)
{
    /// <summary>Explains a word or a few words of a text with the model that has translated it.</summary>
    /// <returns>Null when there is nothing to say, for example about a grammatical particle.</returns>
    public static WordMeaning? Find(IPartTranslator translator, PhraseBook phrases, string text, int start, int length)
    {
        text = CachedTranslator.PrepareCase(text);
        var word = text.Substring(start, length);
        var pieces = translator.TranslatePart(text, start, length)
            .Select(piece => Clean(piece.Start, piece.Text))
            .Where(piece => piece.Text.Length > 0)
            .ToList();
        var inText = pieces.Count == 0 ? null : string.Join(" … ", pieces.Select(piece => piece.Text));

        var alone = phrases.Find(word) ?? MatchCase(word, RemoveRepeated(Clean(0, translator.Translate([word])[0]).Text));
        if (alone.Length == 0 || AreSame(alone, word) || AreSame(alone, inText)) alone = null;

        return inText is null && alone is null
            ? null
            : new WordMeaning(inText, pieces.Count == 1 ? pieces[0].Start : -1, alone);
    }

    private static bool AreSame(string text, string? other) =>
        string.Equals(text, other, StringComparison.OrdinalIgnoreCase);

    // A word often comes with the comma or the full stop next to it
    private static (int Start, string Text) Clean(int start, string text)
    {
        static bool IsLetter(char c) => !char.IsWhiteSpace(c) && !char.IsPunctuation(c) && !char.IsSymbol(c);

        var first = 0;
        while (first < text.Length && !IsLetter(text[first])) first++;
        var end = text.Length;
        while (end > first && !IsLetter(text[end - 1])) end--;
        return (start + first, text[first..end]);
    }

    // The models sometimes say a single word twice
    private static string RemoveRepeated(string text) =>
        text.Split(' ') is [var first, var second] && AreSame(first, second) ? first : text;

    // They also take a single word for a sentence and start it with a capital
    private static string MatchCase(string word, string translation) =>
        char.IsLower(word[0]) && translation.Length > 1 && !char.IsUpper(translation[1])
            ? char.ToLowerInvariant(translation[0]) + translation[1..]
            : translation;
}
