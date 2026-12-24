namespace Glossover.Core.Text;

/// <summary>Tells which way a text is read. Arabic, Hebrew and related scripts start on the right.</summary>
public static class ReadingDirection
{
    /// <summary>
    /// True when most letters belong to such a script. A sentence can begin with a foreign
    /// name, so the first letter is not enough.
    /// </summary>
    public static bool IsRightToLeft(string text) =>
        2 * text.Count(IsRightToLeft) > text.Count(char.IsLetter);

    // Hebrew to Arabic, and the older codes for shapes of their letters
    private static bool IsRightToLeft(char letter) =>
        char.IsLetter(letter)
        && letter is >= '\u0590' and <= '\u08ff' or >= '\ufb1d' and <= '\ufdff' or >= '\ufe70' and <= '\ufefc';
}
