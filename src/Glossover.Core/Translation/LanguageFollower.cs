namespace Glossover.Core.Translation;

/// <summary>
/// Decides which language the texts on the screen are in. A few words can look like many
/// languages, so it needs a longer text to change its mind.
/// </summary>
/// <param name="detect">Returns possible languages of a text, the most likely first.</param>
/// <param name="canTranslate">Whether a language can be read and translated.</param>
/// <param name="first">Language to assume at the beginning.</param>
public sealed class LanguageFollower(
    Func<string, IReadOnlyList<string>> detect, Func<string, bool> canTranslate, string first)
{
    private const int EnoughLetters = 24;

    // They take turns at the first place, although the text is still in the same language
    private static readonly string[][] Similar =
        [["da", "nb", "nn", "no", "sv"], ["cs", "sk"], ["hbs", "sl"], ["ca", "es", "gl", "pt"], ["id", "ms"]];

    /// <summary>Language of the last texts.</summary>
    public string Language { get; private set; } = first;

    /// <summary>
    /// Finds texts that already are in the language of the user, and updates
    /// <see cref="Language"/> from the others.
    /// </summary>
    /// <returns>For every text, whether it needs a translation.</returns>
    public IReadOnlyList<bool> Follow(IReadOnlyList<string> texts, string target)
    {
        var isForeign = texts.Select(text => !IsLong(text) || detect(text).FirstOrDefault() != target).ToList();
        var foreign = string.Join('\n', texts.Where((_, index) => isForeign[index]));
        if (!IsLong(foreign)) return isForeign;

        var languages = detect(foreign).Where(language => language == target || canTranslate(language)).Take(2).ToList();
        if (languages.Count > 0 && languages[0] != target && !(languages.Contains(Language) && AreSimilar(languages[0], Language)))
            Language = languages[0];

        return isForeign;
    }

    private static bool AreSimilar(string language, string other) =>
        Similar.Any(group => group.Contains(language) && group.Contains(other));

    // One Chinese or Japanese sign says as much as a few letters
    private static bool IsLong(string text) =>
        text.Sum(sign => sign >= '\u2e80' ? 4 : char.IsLetter(sign) ? 1 : 0) >= EnoughLetters;
}
