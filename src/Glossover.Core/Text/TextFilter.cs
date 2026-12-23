using System.Text.RegularExpressions;

namespace Glossover.Core.Text;

/// <summary>Skips text that has nothing to translate, such as numbers and links.</summary>
public static partial class TextFilter
{
    public static bool IsWorthTranslating(string text)
    {
        text = text.Trim();
        return text.Any(char.IsLetter)
            && (text.Count(char.IsLetter) > 1 || text[0] > '\u2e80')
            && !Address().IsMatch(text);
    }

    // Links, e-mail addresses and file paths
    [GeneratedRegex(@"^(\w+://\S+|www\.\S+|\S+@\S+\.\w+|[A-Za-z]:\\.*)$")]
    private static partial Regex Address();
}
