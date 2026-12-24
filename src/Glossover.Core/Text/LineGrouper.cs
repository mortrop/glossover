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

    public static IReadOnlyList<TextBlock> Group(IEnumerable<TextLine> lines)
    {
        var groups = new List<List<TextLine>>();

        foreach (var line in JoinRows(lines).OrderBy(l => l.Bounds.Y).ThenBy(l => l.Bounds.X))
        {
            var group = groups
                .Where(g => IsDirectlyBelow(g[^1], line) && Continues(g, line))
                .MinBy(g => line.Bounds.Y - g[^1].Bounds.Bottom);

            if (group is null) groups.Add([line]);
            else group.Add(line);
        }

        return groups.ConvertAll(ToBlock);
    }

    // Sometimes the words of one line are found separately
    private static List<TextLine> JoinRows(IEnumerable<TextLine> lines)
    {
        var result = new List<TextLine>();
        foreach (var line in lines.OrderBy(l => l.Bounds.X))
        {
            var index = result.FindIndex(left => IsNextInRow(left.Bounds, line.Bounds));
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

        // A heading next to ordinary text
        if (group[^1].IsBold is { } isBold && next.IsBold == !isBold) return false;

        // The line above was wrapped only if the next word did not fit in it.
        var blockWidth = Math.Max(group.Max(l => l.Bounds.Width), next.Bounds.Width);
        var charWidth = (double)next.Bounds.Width / below.Length;
        if (IsCjk(below[0]))
            return above.Length >= 6 && group[^1].Bounds.Width + 2 * charWidth > blockWidth;

        var firstWord = below.IndexOf(' ') is var space and > 0 ? space : below.Length;
        return above.Length >= MinCharsOfWrappedLine
            && group[^1].Bounds.Width + (firstWord + 1) * charWidth > blockWidth;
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
