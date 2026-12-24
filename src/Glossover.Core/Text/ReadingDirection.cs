using System.Text.RegularExpressions;

namespace Glossover.Core.Text;

/// <summary>Tells which way a text is read. Arabic, Hebrew and related scripts start on the right.</summary>
public static partial class ReadingDirection
{
    /// <summary>
    /// True when most letters belong to such a script. A sentence can begin with a foreign
    /// name, so the first letter is not enough.
    /// </summary>
    public static bool IsRightToLeft(string text) =>
        2 * text.Count(IsRightToLeft) > text.Count(char.IsLetter);

    /// <summary>
    /// Puts characters listed from left to right, as they are seen in a right-to-left line,
    /// into the order in which they are read.
    /// </summary>
    public static string FromVisual(string text)
    {
        var characters = Spaces().Replace(text, " ").ToCharArray();
        Array.Reverse(characters);
        for (var i = 0; i < characters.Length; i++) characters[i] = Mirror(characters[i]);

        // Numbers and foreign words go from left to right even there
        return ReversedForeign().Replace(new string(characters), match =>
        {
            var word = match.Value.ToCharArray();
            Array.Reverse(word);
            return new string(word);
        });
    }

    private static char Mirror(char character) => character switch
    {
        '(' => ')',
        ')' => '(',
        '[' => ']',
        ']' => '[',
        '<' => '>',
        '>' => '<',
        '«' => '»',
        '»' => '«',
        _ => character,
    };

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    // Several Latin words, the first of which is the last one here, or a number
    [GeneratedRegex(@"([A-Za-z0-9]+[ .,:/&'+-]+)*[A-Za-z0-9]*[A-Za-z]|\d+([.,:/]\d+)*")]
    private static partial Regex ReversedForeign();

    // Hebrew to Arabic, and the older codes for shapes of their letters
    private static bool IsRightToLeft(char letter) =>
        char.IsLetter(letter)
        && letter is >= '\u0590' and <= '\u08ff' or >= '\ufb1d' and <= '\ufdff' or >= '\ufe70' and <= '\ufefc';
}
