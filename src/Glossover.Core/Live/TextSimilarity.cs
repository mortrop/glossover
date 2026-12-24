using Glossover.Core.Text;

namespace Glossover.Core.Live;

/// <summary>Recognises the same text in two readings, even if a letter was misread.</summary>
internal static class TextSimilarity
{
    public static bool AreSame(TextBlock a, TextBlock b)
    {
        var tolerance = Math.Max(a.LineHeight, b.LineHeight) / 2;
        return Math.Abs(a.Bounds.X - b.Bounds.X) <= tolerance
            && Math.Abs(a.Bounds.Y - b.Bounds.Y) <= tolerance
            && AreSame(a.Text, b.Text);
    }

    // In short texts and in numbers every character matters
    public static bool AreSame(string a, string b)
    {
        if (a == b) return true;

        // Spaces between small letters are the easiest to miss
        a = a.Replace(" ", "", StringComparison.Ordinal);
        b = b.Replace(" ", "", StringComparison.Ordinal);
        var allowed = Math.Min(a.Length, b.Length) / 10;
        return Math.Abs(a.Length - b.Length) <= allowed
            && a.Where(char.IsDigit).SequenceEqual(b.Where(char.IsDigit))
            && Distance(a, b) <= allowed;
    }

    // Levenshtein distance
    private static int Distance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var replaced = diagonal + (a[i - 1] == b[j - 1] ? 0 : 1);
                diagonal = row[j];
                row[j] = Math.Min(replaced, Math.Min(row[j], row[j - 1]) + 1);
            }
        }

        return row[^1];
    }
}
