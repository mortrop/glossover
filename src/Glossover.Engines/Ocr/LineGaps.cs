namespace Glossover.Engines.Ocr;

/// <summary>
/// Finds places in a line where something was probably skipped. The model for Arabic often
/// leaves out numbers and Latin letters in the middle of a sentence, but reads them well
/// when it sees nothing else.
/// </summary>
internal static class LineGaps
{
    // Letters are up to four steps apart, but next to a space much less is suspicious
    private const int MinSteps = 5;
    private const int MinStepsAtSpace = 3;

    /// <summary>Gaps from left to right, as positions in the list and ranges of steps.</summary>
    /// <param name="letters">What was read in the line.</param>
    /// <param name="steps">Length of the whole line.</param>
    public static IEnumerable<(int Index, int Start, int End)> Find(List<Letter> letters, int steps)
    {
        for (var i = 0; i <= letters.Count; i++)
        {
            int start = i == 0 ? 0 : letters[i - 1].End, end = i == letters.Count ? steps : letters[i].Start;
            var isAtSpace = (i > 0 && letters[i - 1].Text == " ") || (i < letters.Count && letters[i].Text == " ");
            if (end - start >= (isAtSpace ? MinStepsAtSpace : MinSteps)) yield return (i, start, end);
        }
    }
}
