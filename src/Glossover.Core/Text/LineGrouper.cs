using System.Text;
using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>
/// Joins wrapped lines into paragraphs, so that whole sentences reach the
/// translator. Menu entries and other short labels stay separate.
/// </summary>
public static class LineGrouper
{
    private const double MaxHeightRatio = 1.4;
    private const double MaxGap = 0.9;
    private const double MaxGapInRow = 0.25;
    private const int MinCharsOfWrappedLine = 20;
    private const int MinCjkCharsOfWrappedLine = 6;
    private const int MinEntries = 3;

    public static IReadOnlyList<TextBlock> Group(IEnumerable<TextLine> lines)
    {
        var (bubbles, rows) = ColumnGrouper.Group([.. lines]);
        var groups = new List<List<TextLine>>();
        var ordered = JoinRows(rows).OrderBy(l => l.Bounds.Y).ThenBy(l => l.Bounds.X).ToList();
        var entries = FindEntries(ordered);

        foreach (var line in ordered)
        {
            var group = StartsRow(line, ordered) ? null : groups
                .Where(g => IsDirectlyBelow(g[^1], line)
                    && !(entries.Contains(g[^1]) && entries.Contains(line))
                    && Continues(g, line))
                .MinBy(g => line.Bounds.Y - g[^1].Bounds.Bottom);

            if (group is null) groups.Add([line]);
            else group.Add(line);
        }

        return [.. bubbles.Select(bubble => ToBlock(bubble.Columns) with { Bounds = bubble.Bounds }), .. groups.Select(ToBlock)];
    }

    /// <summary>
    /// Finds lists such as tasks in a game or lines of a chat. They look like a wrapped paragraph
    /// when all entries have a similar length, but there every line would not begin with a
    /// capital letter.
    /// </summary>
    private static HashSet<TextLine> FindEntries(List<TextLine> lines)
    {
        var entries = new HashSet<TextLine>(ReferenceEqualityComparer.Instance);
        var free = lines.Where(IsEntry).ToList();
        while (free.Count > 0)
        {
            var list = new List<TextLine> { free[0] };
            free.RemoveAt(0);
            while (free.Find(line => IsInNextRow(list[^1].Bounds, line.Bounds)) is { } next)
            {
                list.Add(next);
                free.Remove(next);
            }

            if (IsList(list)) entries.UnionWith(list);
        }

        return entries;
    }

    // In German every second word can have a capital letter, so capitals alone are not enough
    private static bool IsList(List<TextLine> lines)
    {
        if (lines.Count < MinEntries) return false;

        var words = lines.ConvertAll(line => line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var others = words.SelectMany(line => line.Skip(1)).ToList();
        var capitals = others.Count(word => char.IsUpper(word[0]));
        if (capitals * 4 <= others.Count || words.Zip(words.Skip(1)).Any(pair => pair.First[0] == pair.Second[0])) return true;

        var width = lines.Max(line => line.Bounds.Width);
        return lines.Zip(lines.Skip(1)).Any(pair => !IsFull(pair.First, pair.Second, width));
    }

    // A number, a bullet or a bracket can come first
    private static bool IsEntry(TextLine line)
    {
        var text = line.Text.Trim();
        return text.FirstOrDefault(char.IsLetter) is var first && char.IsUpper(first) && !",;-–—".Contains(text[^1]);
    }

    // Unlike lines of a paragraph, entries can start at different places
    private static bool IsInNextRow(PixelRect above, PixelRect below)
    {
        double small = Math.Min(above.Height, below.Height), large = Math.Max(above.Height, below.Height);
        var gap = below.Y - above.Bottom;
        var shared = Math.Min(above.Right, below.Right) - Math.Max(above.X, below.X);
        return large <= small * MaxHeightRatio
            && gap >= -0.4 * small && gap <= MaxGap * large
            && shared * 2 >= Math.Min(above.Width, below.Width);
    }

    // Sometimes the words of one line are found separately
    private static List<TextLine> JoinRows(IEnumerable<TextLine> lines)
    {
        var result = new List<TextLine>();
        foreach (var line in lines.OrderBy(l => l.Bounds.X))
        {
            var index = result.FindIndex(left => IsNextInRow(left.Bounds, line.Bounds) && !AreCells(left, line));
            if (index < 0)
            {
                result.Add(line);
                continue;
            }

            var before = result[index];
            var isReversed = ReadingDirection.IsRightToLeft(before.Text) || ReadingDirection.IsRightToLeft(line.Text);
            var (first, second) = isReversed ? (line, before) : (before, line);
            var text = new StringBuilder(first.Text.Trim());
            Append(text, second.Text.Trim());
            result[index] = before with
            {
                Text = text.ToString(),
                Bounds = before.Bounds.Union(line.Bounds),
                Confidence = Math.Min(before.Confidence, line.Confidence),
            };
        }

        return result;
    }

    // A level before a title and a badge after it are not parts of the same sentence
    private static bool AreCells(TextLine left, TextLine right) =>
        !left.Text.Any(char.IsLetter)
        || (right.Bounds.X >= left.Bounds.Right && IsInCapitals(left.Text) != IsInCapitals(right.Text));

    private static bool IsInCapitals(string text) => text.Any(char.IsUpper) && !text.Any(char.IsLower);

    // Then a number does not belong to the line above either
    private static bool StartsRow(TextLine line, List<TextLine> lines) =>
        !line.Text.Any(char.IsLetter)
        && lines.Exists(other => other != line
            && Math.Abs(other.Bounds.X - line.Bounds.Right) <= line.Bounds.Height
            && Math.Abs(other.Bounds.Y - line.Bounds.Y) <= line.Bounds.Height / 2);

    private static bool IsNextInRow(PixelRect left, PixelRect right)
    {
        double small = Math.Min(left.Height, right.Height), large = Math.Max(left.Height, right.Height);
        var gap = right.X - left.Right;
        var shared = Math.Min(left.Bottom, right.Bottom) - Math.Max(left.Y, right.Y);
        return large <= small * MaxHeightRatio
            && shared >= 0.7 * small
            && gap >= -large // the areas have margins, so they can overlap
            && gap <= MaxGapInRow * large;
    }

    private static bool IsDirectlyBelow(TextLine above, TextLine below)
    {
        PixelRect a = above.Bounds, b = below.Bounds;
        double small = Math.Min(a.Height, b.Height), large = Math.Max(a.Height, b.Height);
        if (large > small * MaxHeightRatio) return false;

        var gap = b.Y - a.Bottom;
        if (gap < -0.4 * small || gap > MaxGap * large) return false;

        var sameStart = ReadingDirection.IsRightToLeft(below.Text)
            ? Math.Abs(a.Right - b.Right) <= large
            : Math.Abs(a.X - b.X) <= large;
        var sameCenter = Math.Abs(a.X + a.Right - b.X - b.Right) / 2 <= large;
        return sameStart || sameCenter;
    }

    private static bool Continues(List<TextLine> group, TextLine next)
    {
        string above = group[^1].Text.TrimEnd(), below = next.Text.TrimStart();
        if (above.Length == 0 || below.Length == 0) return false;
        if ("-–—•*".Contains(below[0])) return false;
        if (char.IsLower(below[0])) return true;

        // A number after a whole sentence belongs to something else
        if (!below.Any(char.IsLetter) && ".!?…".Contains(above[^1])) return false;

        // A heading next to ordinary text
        if (group[^1].IsBold is { } isBold && next.IsBold == !isBold) return false;

        // The line above was wrapped only if the next word did not fit in it.
        var blockWidth = Math.Max(group.Max(l => l.Bounds.Width), next.Bounds.Width);
        return above.Length >= (IsCjk(below[0]) ? MinCjkCharsOfWrappedLine : MinCharsOfWrappedLine)
            && IsFull(group[^1], next, blockWidth);
    }

    // Tells whether the first word of the next line would not fit at the end of this one
    private static bool IsFull(TextLine line, TextLine next, int blockWidth)
    {
        var text = next.Text.TrimStart();
        var charWidth = (double)next.Bounds.Width / text.Length;
        var firstWord = IsCjk(text[0]) ? 1 : text.IndexOf(' ') is var space and > 0 ? space : text.Length;
        return line.Bounds.Width + (firstWord + 1) * charWidth > blockWidth;
    }

    private static TextBlock ToBlock(List<TextLine> lines)
    {
        var text = new StringBuilder(lines[0].Text.Trim());
        var bounds = lines[0].Bounds;

        foreach (var line in lines.Skip(1))
        {
            Append(text, line.Text.Trim());
            bounds = bounds.Union(line.Bounds);
        }

        return new TextBlock(text.ToString(), bounds, lines);
    }

    private static void Append(StringBuilder text, string next)
    {
        if (text.Length == 0 || next.Length == 0)
        {
            text.Append(next);
            return;
        }

        var last = text[^1];
        if (last == '-' && text.Length > 1 && char.IsLetter(text[^2]) && char.IsLower(next[0]))
            text.Length--;
        else if (!IsCjk(last) || !IsCjk(next[0]))
            text.Append(' ');

        text.Append(next);
    }

    // Kana, CJK punctuation and ideographs, full-width forms. Korean uses spaces.
    private static bool IsCjk(char c) =>
        c is >= '\u3000' and <= '\u30ff' or >= '\u3400' and <= '\u9fff' or >= '\uff00' and <= '\uffef';
}
