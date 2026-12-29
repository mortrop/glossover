using System.Text.RegularExpressions;
using Glossover.Core.Imaging;
using Glossover.Core.Text;

namespace Glossover.Core.Overlay;

/// <summary>Estimates how large the letters of a text are, in pixels per em.</summary>
public static partial class FontSizes
{
    // Typical proportions of a sans serif font, as parts of the font size
    private const double CapitalHeight = 0.71;
    private const double SmallHeight = 0.52;
    private const double Descent = 0.21;
    private const double CjkHeight = 0.88;

    private const double ArabicTallHeight = 0.75;
    private const double ArabicSmallHeight = 0.55;
    private const double ArabicDescent = 0.25;
    private const double ArabicDotDescent = 0.17;

    // Used when letters cannot be told apart from the background
    private const double AreaToFont = 0.72;

    private const double MaxDifference = 1.2;

    public static double Estimate(ImageFrame frame, TextBlock block, TextColors colors) =>
        Median(block.Lines.Select(line => Estimate(frame, line, colors)));

    /// <summary>Gives similar sizes one common value, so that a menu looks even.</summary>
    /// <param name="sizes">Sizes to change.</param>
    /// <param name="inUse">Sizes that are on the screen already, so they are better than a new value.</param>
    public static double[] Even(IReadOnlyList<double> sizes, IReadOnlyCollection<double>? inUse = null)
    {
        var result = new double[sizes.Count];
        var order = Enumerable.Range(0, sizes.Count).OrderBy(i => sizes[i]).ToArray();

        for (var start = 0; start < order.Length;)
        {
            var group = order[start..].TakeWhile(i => sizes[i] <= sizes[order[start]] * MaxDifference).ToArray();
            var median = Median(group.Select(i => sizes[i]));
            if (inUse is { Count: > 0 })
            {
                var closest = inUse.MinBy(size => Math.Abs(size - median));
                if (Math.Max(closest, median) <= Math.Min(closest, median) * MaxDifference) median = closest;
            }

            foreach (var i in group) result[i] = median;
            start += group.Length;
        }

        return result;
    }

    public static double Estimate(ImageFrame frame, TextLine line, TextColors colors)
    {
        var area = line.Bounds.Intersect(frame.Bounds);

        // Letters of a column are as wide as they would be high
        var length = line.IsVertical ? area.Width : area.Height;
        PixelRect Slice(int i) => line.IsVertical
            ? area with { X = area.X + i, Width = 1 }
            : area with { Y = area.Y + i, Height = 1 };

        int start = 0, end = length;
        while (start < end && !HasInk(frame, Slice(start), colors)) start++;
        while (end > start && !HasInk(frame, Slice(end - 1), colors)) end--;

        // Ink from edge to edge means a picture in the background
        var ink = end - start;
        return ink == 0 || ink >= length - 1
            ? length * AreaToFont
            : ink / InkHeight(line.Text);
    }

    private static bool HasInk(ImageFrame frame, PixelRect slice, TextColors colors)
    {
        var threshold = colors.Text.DistanceTo(colors.Background) / 2;
        for (var y = slice.Y; y < slice.Bottom; y++)
        {
            for (var x = slice.X; x < slice.Right; x++)
            {
                if (frame[x, y].DistanceTo(colors.Background) > threshold) return true;
            }
        }

        return false;
    }

    private static double InkHeight(string text)
    {
        if (ReadingDirection.IsRightToLeft(text)) return ArabicInkHeight(text);
        if (text.Any(c => c >= '\u2e80')) return CjkHeight;
        var hasTall = text.Any(c => char.IsUpper(c) || char.IsDigit(c) || "bdfhijklt!?()/".Contains(c));
        var hasDescent = text.Any("gjpqy()".Contains);
        return (hasTall ? CapitalHeight : SmallHeight) + (hasDescent ? Descent : 0);
    }

    private static double ArabicInkHeight(string text)
    {
        var hasTall = text.Any(c => char.IsDigit(c) || "اأإآلكکگطظ".Contains(c));
        var hasDots = text.Any("بپيیجچإ".Contains);
        return (hasTall ? ArabicTallHeight : ArabicSmallHeight)
            + (DeepArabicLetter().IsMatch(text) ? ArabicDescent : hasDots ? ArabicDotDescent : 0);
    }

    // Many letters have a tail only at the end of a word
    [GeneratedRegex(@"[رزژوؤ]|[جچحخعغيىینمقلسشصض]\b")]
    private static partial Regex DeepArabicLetter();

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return sorted[(sorted.Length - 1) / 2];
    }
}
