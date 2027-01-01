using Glossover.Core.Imaging;

namespace Glossover.Core.Text;

/// <summary>
/// Joins columns of Japanese or Chinese into speech bubbles. They are read from the top
/// to the bottom, starting with the one on the right.
/// </summary>
internal static class ColumnGrouper
{
    private const double MaxWidthRatio = 1.7;
    private const double MaxShift = 1.5;
    private const double MaxGap = 0.8;
    private const double MaxGapInColumn = 0.3;
    private const double MaxReadingWidth = 0.7;

    /// <summary>Returns the bubbles with their places, and separately the lines that do not belong to any.</summary>
    public static (List<(List<TextLine> Columns, PixelRect Bounds)> Bubbles, List<TextLine> Rows) Group(List<TextLine> lines)
    {
        if (!lines.Exists(line => line.IsVertical)) return ([], lines);

        var readings = lines.FindAll(line => lines.Exists(column => IsReadingOf(column, line)));
        lines = [.. lines.Except(readings)];
        var columns = lines.FindAll(line => line.IsVertical);

        // One letter does not look like a column, unless it continues or follows one
        var rows = lines.FindAll(line => !line.IsVertical);
        foreach (var letter in rows.FindAll(line => line.Text.Length == 1))
        {
            if (!columns.Exists(column => IsBelow(column.Bounds, letter.Bounds) || IsNext(column.Bounds, letter.Bounds))) continue;
            rows.Remove(letter);
            columns.Add(letter with { IsVertical = true });
        }

        var bubbles = new List<List<TextLine>>();
        foreach (var column in JoinParts(columns).OrderByDescending(column => column.Bounds.Right))
        {
            var bubble = bubbles
                .Where(bubble => IsNext(bubble[^1].Bounds, column.Bounds))
                .MinBy(bubble => bubble[^1].Bounds.X - column.Bounds.Right);
            if (bubble is null) bubbles.Add([column]);
            else bubble.Add(column);
        }

        // Readings are not translated, but they have to be covered
        return (InReadingOrder(bubbles.ConvertAll(bubble => (bubble, readings
            .Where(small => bubble.Exists(column => IsReadingOf(column, small)))
            .Concat(bubble)
            .Select(line => line.Bounds)
            .Aggregate((a, b) => a.Union(b))))), rows);
    }

    // Bubbles that begin at a similar height are read from the right, like the panels of a manga
    private static List<(List<TextLine> Columns, PixelRect Bounds)> InReadingOrder(
        List<(List<TextLine> Columns, PixelRect Bounds)> bubbles)
    {
        var result = new List<(List<TextLine> Columns, PixelRect Bounds)>();
        var waiting = bubbles.OrderBy(bubble => bubble.Bounds.Y).ToList();
        while (waiting.Count > 0)
        {
            var first = waiting[0].Bounds;
            var row = waiting.TakeWhile(bubble => bubble.Bounds.Y <= first.Y + (first.Height / 2)).ToList();
            result.AddRange(row.OrderByDescending(bubble => bubble.Bounds.Right));
            waiting.RemoveRange(0, row.Count);
        }

        return result;
    }

    // Small letters on the right of a column only tell how to pronounce it
    private static bool IsReadingOf(TextLine column, TextLine small)
    {
        PixelRect a = column.Bounds, b = small.Bounds;
        return column.IsVertical
            && b.Width <= MaxReadingWidth * a.Width
            && Math.Abs(b.X - a.Right) <= a.Width / 2
            && b.Y >= a.Y - a.Width && b.Bottom <= a.Bottom + a.Width
            && small.Text.All(c => IsKana(c) || char.IsPunctuation(c));
    }

    // Dots in the middle of a column can divide it
    private static List<TextLine> JoinParts(List<TextLine> columns)
    {
        var result = new List<TextLine>();
        foreach (var column in columns.OrderBy(column => column.Bounds.Y))
        {
            // When its neighbours start at the same height, it belongs to a text in the next row
            var startsRow = columns.Exists(other =>
                other != column && (IsNext(other.Bounds, column.Bounds) || IsNext(column.Bounds, other.Bounds)));
            var index = startsRow ? -1 : result.FindIndex(above => IsBelow(above.Bounds, column.Bounds));
            if (index < 0)
            {
                result.Add(column);
                continue;
            }

            var above = result[index];
            result[index] = above with
            {
                Text = above.Text + column.Text,
                Bounds = above.Bounds.Union(column.Bounds),
                Confidence = Math.Min(above.Confidence, column.Confidence),
            };
        }

        return result;
    }

    private static bool IsBelow(PixelRect above, PixelRect below)
    {
        var width = Math.Max(above.Width, below.Width);
        var gap = below.Y - above.Bottom;
        return AreSimilar(above, below)
            && Math.Abs(above.X + above.Right - below.X - below.Right) / 2 <= width / 4
            && gap >= -width / 2 && gap <= MaxGapInColumn * width;
    }

    private static bool IsNext(PixelRect right, PixelRect left)
    {
        var width = Math.Max(right.Width, left.Width);
        var gap = right.X - left.Right;
        return AreSimilar(right, left)
            && gap >= -width / 2 && gap <= MaxGap * width
            && Math.Abs(right.Y - left.Y) <= MaxShift * width;
    }

    private static bool AreSimilar(PixelRect a, PixelRect b) =>
        Math.Max(a.Width, b.Width) <= MaxWidthRatio * Math.Min(a.Width, b.Width);

    private static bool IsKana(char c) => c is >= '\u3040' and <= '\u30ff';
}
